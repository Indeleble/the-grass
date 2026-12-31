using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Preview;

/// <summary>One trace of a ditch plan, as the player drew it and with what was chosen for it.</summary>
/// <param name="IntakeDepthUnits">The depth of the bed of the first face under the shore; null to dig it at the depth
/// of the ditch.</param>
public sealed record DitchTrace(
    Stroke Stroke, int TypeId, DitchProfile Profile, Ratio Slope, int? IntakeDepthUnits = null);

/// <summary>The traces of a ditch plan, in drawing order.</summary>
public sealed record DitchPlan(ImmutableArray<DitchTrace> Traces);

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
}

/// <summary>
/// The preview of a ditch plan over a capture, with the rules of the command handler. It keeps no state.
/// A plan is one <c>ditches.build</c> (rule 27 of the trace tools).
/// </summary>
public sealed class DitchPlanEvaluator(IContentTable<DitchType> types, IRoadRulesReader roadRules)
{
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
            terrain, DirtRoadCells(capture).Contains, new CaptureWorkOrderSites(capture.Earthworks));
        var survey = new DitchSurvey(types, terrain, faces);
        var holes = new DitchHoles(capture, terrain);
        var previews = ImmutableArray.CreateBuilder<DitchTracePreview>(plan.Traces.Length);
        for (var source = 0; source < plan.Traces.Length; source++)
        {
            foreach (var part in PartsOf(plan.Traces[source], holes, terrain))
            {
                var preview = PreviewOf(part, survey) with { Source = source };
                planned.UnionWith(preview.Order?.Faces ?? []);
                previews.Add(preview);
            }
        }

        var traces = previews.ToImmutable();

        return new(traces, CommandOf(traces));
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

        var high = HighEndOf(cuts, surfaces);

        return
        [
            .. cuts.Select((cut, i) => PartOf(StretchOf(trace, cut.Stretch, surfaces, i == high), cut, faces, opened)),
        ];
    }

    // The ditch with the higher end of the whole trace, told by the ground its end face runs on: the shore in a mouth.
    private static int HighEndOf(IReadOnlyList<DitchCut> cuts, int[] surfaces)
    {
        if (cuts.Count < 2)
        {
            return 0;
        }

        var (first, last) = (cuts[0].Stretch, cuts[^1].Stretch);
        var (from, to) = (first.FirstFace, last.FirstFace + last.FaceCount);
        var start = first.OpensAtStart ? surfaces[from + 1] : Math.Min(surfaces[from], surfaces[from + 1]);
        var end = last.OpensAtEnd ? surfaces[to - 1] : Math.Min(surfaces[to], surfaces[to - 1]);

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
    // trace stays as asked. The chosen intake is that of one ditch, the others take theirs at their depth.
    private static DitchTrace StretchOf(DitchTrace drawn, DitchStretch stretch, int[] surfaces, bool takesIntake)
    {
        var (first, last) = (stretch.FirstFace, stretch.FirstFace + stretch.FaceCount);
        var keepsStart = first == 0 && drawn.Profile.OpensAtStart;
        var keepsEnd = last == surfaces.Length - 1 && drawn.Profile.OpensAtEnd;
        var profile = drawn.Profile with
        {
            OpensAtStart = keepsStart || (stretch.OpensAtStart && surfaces[first] < surfaces[first + 1]),
            OpensAtEnd = keepsEnd || (stretch.OpensAtEnd && surfaces[last] < surfaces[last - 1]),
        };

        return drawn with { Profile = profile, IntakeDepthUnits = takesIntake ? drawn.IntakeDepthUnits : null };
    }

    private static DitchTracePreview PreviewOf(Part part, DitchSurvey survey)
    {
        var (trace, opened) = part;
        if (part.Refusal is { } refusal)
        {
            return new(PlanPartClass.NotBuildable, [refusal], trace.Stroke, null, []);
        }

        var (built, order, result) = Downhill(trace, survey);
        var isBuildable = result.Findings.Count == 0;
        var partClass = !isBuildable ? PlanPartClass.NotBuildable
            : opened.Length > 0 ? PlanPartClass.Adjusted : PlanPartClass.Buildable;

        return new(
            partClass,
            [.. result.Findings, .. opened],
            built.Stroke,
            isBuildable ? order with { Faces = [.. result.Chain!.Faces.Select(face => face.Face)] } : null,
            [.. result.Levels]);
    }

    // The bed only falls from the first face, so a ditch starts at its higher end; with both as high, at the one that
    // digs less, and then at the one in the cell of lower index.
    private static Run Downhill(DitchTrace trace, DitchSurvey survey)
    {
        var ahead = RunOf(trace, survey);
        var grounds = ahead.Result.RunGrounds;
        if (grounds.Count == 0 || grounds[0].Units > grounds[^1].Units)
        {
            return ahead;
        }

        var back = RunOf(DitchDirection.Reversed(trace), survey);

        return grounds[0].Units < grounds[^1].Units || CostOf(back).CompareTo(CostOf(ahead)) < 0 ? back : ahead;
    }

    // A way that cannot be built costs more than any that can.
    private static (bool IsRefused, long ExcavatedCm3, bool IsBackwards) CostOf(Run run) =>
        (run.Result.Findings.Count > 0, run.Result.Excavated.CubicCentimetres, DitchDirection.IsBackwards(run.Trace.Stroke));

    private static Run RunOf(DitchTrace trace, DitchSurvey survey)
    {
        var (order, result) = Surveyed(trace, survey);

        return new(trace, order, result);
    }

    // The command takes a bed, not a depth: a first survey tells the shore the intake is measured from.
    private static (DitchTraceOrder Order, DitchSurveyResult Result) Surveyed(DitchTrace trace, DitchSurvey survey)
    {
        var order = BuildDitches.TraceOf(trace.Stroke, trace.TypeId, trace.Profile, trace.Slope, [], []);
        var result = survey.Examine(order, checksFaces: false);
        if (trace.IntakeDepthUnits is not { } intake || result.RunGrounds is not [var shore, ..])
        {
            return (order, result);
        }

        order = order with { Pins = [new PinnedBed(0, new Elevation(shore.Units - intake))] };

        return (order, survey.Examine(order, checksFaces: false));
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
    // the cells of its order, ended or not, or its strip if it has none.
    private HashSet<CellIndex> DirtRoadCells(WorldCapture capture)
    {
        var cells = new HashSet<CellIndex>();
        var network = new CaptureRoadReader(capture);
        var far = new Mm2(
            capture.Shape.WidthCells * GridResolve.CellSizeMm, capture.Shape.HeightCells * GridResolve.CellSizeMm);
        foreach (var id in network.SectionsNear(new Mm2(0, 0), far))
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

        return cells;
    }

    private readonly record struct OpenedArc(DitchFinding Finding, int First, int Last);

    private readonly record struct Run(DitchTrace Trace, DitchTraceOrder Order, DitchSurveyResult Result);

    private sealed record Part(DitchTrace Trace, DitchFinding[] Opened)
    {
        // Why it cannot even be cut from the drawn trace.
        public DitchFinding? Refusal { get; init; }
    }
}
