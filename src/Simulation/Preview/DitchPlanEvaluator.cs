using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Runtime.CompilerServices;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Preview;

/// <summary>One trace of a ditch plan, as the player drew it and with what was chosen for it.</summary>
/// <param name="IntakeDepthUnits">The depth of the bed under the shore at the high side of the trace; null to dig it at
/// the depth of the ditch, or at what meets the bed of one it carries on from.</param>
/// <param name="AtLevel">Whether the player wants its whole bed at one height, its depth under the lowest ground it
/// runs on, with neither intake nor slope; null to leave it to its ends.</param>
public sealed record DitchTrace(
    Stroke Stroke, int TypeId, DitchProfile Profile, Ratio Slope, int? IntakeDepthUnits = null, bool? AtLevel = null)
{
    /// <summary>The cut it was born from: a change of width or depth halfway along a trace (trace tools rule 32).</summary>
    public DitchCutPoint? CutFrom { get; init; }

    /// <summary>The bed it must not be above where it touches the one it was cut from, once that one is worked out.
    /// </summary>
    internal DitchBedLimit? Limit { get; init; }
}

/// <summary>The trace that was cut, by its place in the plan, and the point both share.</summary>
public sealed record DitchCutPoint(int Trace, Mm2 At);

/// <summary>The highest bed a ditch may have where it goes by a point, in units of elevation.</summary>
internal readonly record struct DitchBedLimit(Mm2 At, int BedUnits);

/// <summary>The traces of a ditch plan, in drawing order.</summary>
public sealed record DitchPlan(ImmutableArray<DitchTrace> Traces)
{
    /// <summary>The faces and beds of the ditches confirmed and not applied yet. They hold for the traces as those of
    /// earlier ones, and are neither told nor sent (rule 3).</summary>
    public ImmutableArray<DitchBedLevel> Queued { get; init; } = [];
}

/// <summary>What the preview says of a plan.</summary>
/// <param name="Traces">One per trace, in the order of the plan.</param>
/// <param name="Command">What confirming the plan sends; none if a trace of it cannot be built.</param>
public sealed record DitchPlanPreview(ImmutableArray<DitchTracePreview> Traces, BuildDitchCommand? Command);

/// <summary>What the preview says of one trace. A ditch is told from its high side, not from where it was drawn:
/// its stroke, its levels and the places of its findings count from there. Only the segment of an opened arc counts
/// the primitives of the drawn trace from its end in the cell of lower index.</summary>
/// <param name="Stroke">The trace with its arcs opened to the minimum radius, from its high side.</param>
/// <param name="Order">What it adds to the command of the plan; none if it cannot be built.</param>
/// <param name="Levels">From the high side; empty if the beds cannot be told.</param>
public sealed record DitchTracePreview(
    PlanPartClass Class, ImmutableArray<DitchFinding> Findings, Stroke Stroke, DitchTraceOrder? Order,
    ImmutableArray<DitchBedLevel> Levels)
{
    /// <summary>The place in the plan of the trace it comes from.</summary>
    public int Source { get; init; }

    /// <summary>The intake that meets the ditch it carries on from, which it has while the player chooses none; also
    /// told when one is chosen. Null if there is none to meet, and in a ditch no chosen intake goes to.</summary>
    public int? JointIntakeUnits { get; init; }

    /// <summary>Whether its bed was taken at one height, chosen or not (rule 32).</summary>
    public bool IsLevel { get; init; }
}

/// <summary>
/// The preview of a ditch plan over a capture, with the rules of the command handler. It keeps only the
/// platforms of each published network, the same it would work out again.
/// A plan is one <c>ditches.build</c> (rule 27 of the trace tools).
/// </summary>
public sealed class DitchPlanEvaluator(IContentTable<DitchType> types, IRoadRulesReader roadRules)
{
    // Every move of the cursor asks again over the same network, whose pieces are dear to work out; each goes when its
    // network does. Only looked up, never walked.
    private readonly ConditionalWeakTable<PublishedRoadNetwork, HashSet<CellIndex>> _platforms = new();

    /// <returns>One trace per ditch: a drawn one stops at the shore of the holes it ends in, gives one more for each
    /// it crosses and none if it is wholly in one. The faces of a ditch that can be built are taken for the later
    /// ones, as the command does.</returns>
    public DitchPlanPreview Evaluate(DitchPlan plan, WorldCapture capture)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(capture);
        var planned = new HashSet<FaceIndex>();
        var terrain = new CaptureTerrainReader(capture, planned);
        var faces = new DitchFaceUse(
            terrain, DirtRoadCells(capture).Contains, new CaptureWorkOrderSites(capture.Earthworks),
            capture.Earthworks.Stockpiles.SelectMany(stockpile => stockpile.Cells).ToHashSet().Contains);
        var survey = new DitchSurvey(types, terrain, faces);
        var holes = new DitchHoles(capture, terrain);
        var joints = new DitchJoints(types, capture, holes);
        planned.UnionWith(plan.Queued.Select(level => level.Face));
        joints.Plan(plan.Queued);
        var previews = new List<DitchTracePreview>[plan.Traces.Length];
        foreach (var source in CutOnesFirst(plan.Traces))
        {
            previews[source] = [];
            var parts = PartsOf(plan.Traces[source], holes, terrain);
            Limit(parts, plan.Traces[source].CutFrom, previews, joints);
            foreach (var part in parts)
            {
                var preview = PreviewOf(part, survey, joints) with { Source = source };
                planned.UnionWith(preview.Order?.Faces ?? []);
                joints.Plan(preview.Order is null ? [] : preview.Levels);
                previews[source].Add(preview);
            }
        }

        ImmutableArray<DitchTracePreview> traces = [.. previews.SelectMany(parts => parts)];

        return new(traces, CommandOf(traces));
    }

    // Drawing order, but a trace after the one it was cut from: reopening that one leaves it later in the plan.
    private static List<int> CutOnesFirst(ImmutableArray<DitchTrace> traces)
    {
        var order = new List<int>(traces.Length);
        var taken = new bool[traces.Length];
        void Take(int source)
        {
            if (taken[source])
            {
                return;
            }

            taken[source] = true;
            if (traces[source].CutFrom is { } cut)
            {
                Take(cut.Trace);
            }

            order.Add(source);
        }

        for (var source = 0; source < traces.Length; source++)
        {
            Take(source);
        }

        return order;
    }

    // Only one ditch of the trace is limited: the one that goes by the shared point, or else the one that gets nearest.
    private static void Limit(
        List<Part> parts, DitchCutPoint? from, List<DitchTracePreview>[] previews, DitchJoints joints)
    {
        if (from is null || parts.Count == 0 || joints.LimitAt(from.At, previews[from.Trace]) is not { } limit)
        {
            return;
        }

        var limited = Enumerable.Range(0, parts.Count).MinBy(place => (
            joints.GoesBy(parts[place].Trace.Stroke, from.At) ? 0 : 1,
            DitchJoints.SquaredDistanceToTips(parts[place].Trace.Stroke, from.At)));
        parts[limited] = parts[limited] with { Trace = parts[limited].Trace with { Limit = limit } };
    }

    // Whole or nothing (rule 27): a plan with a trace that cannot be built sends none.
    private static BuildDitchCommand? CommandOf(ImmutableArray<DitchTracePreview> traces) =>
        traces.Length > 0 && traces.All(trace => trace.Order is not null)
            ? BuildDitches.CommandOf([.. traces.Select(trace => trace.Order!.Value)])
            : null;

    // What is left of a drawn trace out of the holes, each part with the arcs of it that were opened. Arcs are opened
    // and ends cut from the start of the trace, so it is first turned a way that does not depend on the drawing.
    private List<Part> PartsOf(DitchTrace asked, DitchHoles holes, CaptureTerrainReader terrain)
    {
        var drawn = DitchDirection.IsBackwards(asked.Stroke) ? DitchDirection.Reversed(asked) : asked;
        var limits = types.Contains(drawn.TypeId) ? LimitsOf(drawn.TypeId) : (CurveLimits?)null;
        var (stroke, opened) = limits is { } curve ? Opened(drawn.Stroke, curve) : (drawn.Stroke, []);
        var trace = drawn with { Stroke = stroke };
        List<Part> whole = [new(trace, [.. opened.Select(arc => arc.Finding)])];
        if (holes.ChainOf(stroke) is not var (faces, cells))
        {
            return whole;
        }

        if (faces.Count == 0)
        {
            return holes.Contains(cells[0]) ? [] : whole;
        }

        var stretches = DitchMouths.Split(cells, holes.Contains);
        if (stretches is [{ OpensAtStart: false, OpensAtEnd: false }])
        {
            return whole;
        }

        var cuts = DitchMouths.Cut(
            stroke, faces, stretches, terrain.Shape, limits?.MinRadiusMm ?? 0, holes.Contains);
        int[] surfaces = [.. cells.Select(cell => terrain.Surface(cell).Units)];

        var ditches = DitchesOf(trace, cuts, surfaces);

        return [.. cuts.Select((cut, i) =>
            PartOf(ditches[i].Trace, cut, faces, opened) with { TakesIntake = ditches[i].TakesIntake })];
    }

    // One per cut, with its mouths. The chosen intake is that of one ditch, the others take theirs at their depth; but
    // having chosen one leaves none of them to its ends.
    private static (DitchTrace Trace, bool TakesIntake)[] DitchesOf(
        DitchTrace drawn, IReadOnlyList<DitchCut> cuts, int[] surfaces)
    {
        DitchTrace[] ditches = [.. cuts.Select(cut => StretchOf(drawn, cut.Stretch, surfaces))];
        var high = HighEndOf(cuts, ditches, surfaces);

        return [.. ditches.Select((ditch, i) => i == high ? (ditch, true) : (WithoutIntake(ditch), false))];
    }

    private static DitchTrace WithoutIntake(DitchTrace ditch) => ditch with
    {
        IntakeDepthUnits = null,
        AtLevel = ditch.AtLevel ?? (ditch.IntakeDepthUnits is null ? null : false),
    };

    // The ditch with the higher end of the whole trace, told by the ground its end face runs on: the shore in a mouth.
    private static int HighEndOf(IReadOnlyList<DitchCut> cuts, DitchTrace[] ditches, int[] surfaces)
    {
        if (cuts.Count < 2)
        {
            return 0;
        }

        var (first, last) = (cuts[0].Stretch, cuts[^1].Stretch);
        var (from, to) = (first.FirstFace, last.FirstFace + last.FaceCount);
        var start = ditches[0].Profile.OpensAtStart ? surfaces[from + 1] : Math.Min(surfaces[from], surfaces[from + 1]);
        var end = ditches[^1].Profile.OpensAtEnd ? surfaces[to - 1] : Math.Min(surfaces[to], surfaces[to - 1]);

        // [PREGUNTA: aplicada la recomendada] With both ends as high, the end of lower index: what each way would dig
        // cannot be told of a trace that is not one ditch.
        return end > start ? cuts.Count - 1 : 0;
    }

    // A stretch that no cut gives is refused, and with it the plan: it is never left out in silence.
    private static Part PartOf(DitchTrace trace, DitchCut cut, IReadOnlyList<FaceIndex> faces, List<OpenedArc> opened)
    {
        if (cut.Piece is not { } piece)
        {
            return new(trace, [])
            {
                Refusal = new(DitchReasons.FacesMismatch, faces[cut.Stretch.FirstFace], cut.Stretch.FirstFace),
            };
        }

        return new(trace with { Stroke = piece.Stroke }, [.. opened
            .Where(arc => arc.First <= piece.LastPrimitive && arc.Last >= piece.FirstPrimitive)
            .Select(arc => arc.Finding)]);
    }

    // A cut end is a mouth if the ground goes down into the hole, as the rules of the ditch ask of one; an end of the
    // trace stays as asked.
    private static DitchTrace StretchOf(DitchTrace drawn, DitchStretch stretch, int[] surfaces)
    {
        var (first, last) = (stretch.FirstFace, stretch.FirstFace + stretch.FaceCount);
        var keepsStart = first == 0 && drawn.Profile.OpensAtStart;
        var keepsEnd = last == surfaces.Length - 1 && drawn.Profile.OpensAtEnd;
        var profile = drawn.Profile with
        {
            OpensAtStart = keepsStart || (stretch.OpensAtStart && surfaces[first] < surfaces[first + 1]),
            OpensAtEnd = keepsEnd || (stretch.OpensAtEnd && surfaces[last] < surfaces[last - 1]),
        };

        return drawn with { Profile = profile };
    }

    private static DitchTracePreview PreviewOf(Part part, DitchSurvey survey, DitchJoints joints)
    {
        var (trace, opened) = part;
        if (part.Refusal is { } refusal)
        {
            return new(PlanPartClass.NotBuildable, [refusal], trace.Stroke, null, []);
        }

        var run = DitchDirection.Downhill(trace, survey, joints);
        var (built, order, result, isLevel) = run;
        var isBuildable = result.Findings.Count == 0;
        var partClass = !isBuildable ? PlanPartClass.NotBuildable
            : opened.Length > 0 ? PlanPartClass.Adjusted : PlanPartClass.Buildable;

        return new(
            partClass,
            [.. result.Findings, .. opened],
            built.Stroke,
            isBuildable ? order with { Faces = [.. result.Chain!.Faces.Select(face => face.Face)] } : null,
            [.. result.Levels])
        {
            IsLevel = isLevel,
            JointIntakeUnits = part.TakesIntake ? DitchDirection.JointIntakeOf(trace, run, survey, joints) : null,
        };
    }

    // The limits of a road with the radius of the ditch (rule 32): they are built only by the reader of the road
    // rules, whichever road type is asked for.
    private CurveLimits LimitsOf(int typeId) =>
        roadRules.StrokeLimitsOf(0).Curve with { MinRadiusMm = types.Get(typeId).MinCurveRadiusMm };

    // An arc under the radius keeps its turn and grows, as in the curve modes, and what follows it moves with its
    // end. One that no arc can replace is left as drawn, for the rules to refuse.
    // With each opened arc, the first and last primitives of the result that replace it.
    private static (Stroke Stroke, List<OpenedArc> Opened) Opened(Stroke drawn, CurveLimits limits)
    {
        var points = new List<StrokePoint> { drawn.Points[0] };
        var primitives = new List<Primitive>();
        var opened = new List<OpenedArc>();
        var (movedX, movedZ) = (0, 0);
        for (var i = 0; i < drawn.Primitives.Length; i++)
        {
            var (from, sagitta) = (points[^1].Position, drawn.Primitives[i].SagittaMm);
            var asked = drawn.Points[i + 1];
            var end = new Mm2(asked.Position.X + movedX, asked.Position.Z + movedZ);
            var fit = ArcRadius.IsAtLeast(from, end, sagitta, limits.MinRadiusMm)
                ? CurveFit.NoSolution
                : CurveModes.FromTangent(
                    from, Biarc.Reversed(Tangent.AtEndOf(end, from, -sagitta)), end, limits);
            if (fit.Count == 0)
            {
                points.Add(asked with { Position = end });
                primitives.Add(drawn.Primitives[i]);
                continue;
            }

            for (var part = 0; part < fit.Count; part++)
            {
                points.Add(part == fit.Count - 1 ? asked with { Position = fit[part].End } : new(fit[part].End));
                primitives.Add(fit[part].Primitive);
            }

            opened.Add(new(
                new(DitchReasons.CurveTooTight, Segment: i), primitives.Count - fit.Count, primitives.Count - 1));
            (movedX, movedZ) = (points[^1].Position.X - asked.Position.X, points[^1].Position.Z - asked.Position.Z);
        }

        return opened.Count == 0 ? (drawn, opened) : (new Stroke(points.ToArray(), primitives.ToArray()), opened);
    }

    // What the state asks its footprints, told with what is published: of every live section that is not a footbridge,
    // the cells of its order, ended or not, or its strip if it has none; and the platforms of the junctions.
    private HashSet<CellIndex> DirtRoadCells(WorldCapture capture)
    {
        var cells = new HashSet<CellIndex>();
        var network = new CaptureRoadReader(capture);
        var far = new Mm2(
            capture.Shape.WidthCells * GridResolve.CellSizeMm, capture.Shape.HeightCells * GridResolve.CellSizeMm);
        var ids = network.SectionsNear(new Mm2(0, 0), far);
        foreach (var id in ids)
        {
            var section = capture.Roads.Section(id.Value);
            if (section.TypeId == roadRules.Footbridge?.TypeId)
            {
                continue;
            }

            cells.UnionWith(section.WorkOrder is { } order && capture.Earthworks.OrderOf(order) is { } works
                ? works.Footprint.Select(cell => new CellIndex(cell))
                : RoadPlanSurface.StripCells(capture.Shape, network.Axis(id), section.WidthMm));
        }

        cells.UnionWith(_platforms.GetValue(capture.Roads, _ => PlatformCells(capture.Shape, network, ids)));

        return cells;
    }

    // [PREGUNTA: aplicada la recomendada — a capture does not publish the pieces of the network yet (roads 052b), so
    // they are worked out here from its sections, with what the network works its own out with]
    private HashSet<CellIndex> PlatformCells(
        GridShape shape, CaptureRoadReader network, IReadOnlyList<RoadSectionId> ids)
    {
        RoadSectionId[] live = [.. ids.Where(id => !RoadSectionTransitions.IsFinal(network.Section(id).Condition.State))];

        return live.Length == 0
            ? []
            : [.. RoadFootprints.JunctionCells(shape, RoadPlanPieces.OfNetwork(network, live, roadRules))];
    }

    private readonly record struct OpenedArc(DitchFinding Finding, int First, int Last);

    private sealed record Part(DitchTrace Trace, DitchFinding[] Opened)
    {
        // Why it cannot even be cut from the drawn trace.
        public DitchFinding? Refusal { get; init; }

        // Whether the intake chosen for the drawn trace is that of this ditch.
        public bool TakesIntake { get; init; } = true;
    }
}
