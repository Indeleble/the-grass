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
public sealed record DitchTrace(
    Stroke Stroke, int TypeId, DitchProfile Profile, Ratio Slope, ImmutableArray<PinnedBed> Pins);

/// <summary>The traces of a ditch plan, in drawing order.</summary>
public sealed record DitchPlan(ImmutableArray<DitchTrace> Traces);

/// <summary>What the preview says of a plan.</summary>
/// <param name="Traces">One per trace, in the order of the plan.</param>
/// <param name="Command">What confirming the plan sends; none if a trace of it cannot be built.</param>
public sealed record DitchPlanPreview(ImmutableArray<DitchTracePreview> Traces, BuildDitchCommand? Command);

/// <summary>What the preview says of one trace.</summary>
/// <param name="Stroke">The trace with its arcs opened to the minimum radius.</param>
/// <param name="Order">What it adds to the command of the plan; none if it cannot be built.</param>
/// <param name="Levels">From the start of the trace; empty if the beds cannot be told.</param>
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
        var holes = new Holes(HoleCandidates(capture), terrain, capture.Holds);
        var previews = ImmutableArray.CreateBuilder<DitchTracePreview>(plan.Traces.Length);
        for (var source = 0; source < plan.Traces.Length; source++)
        {
            foreach (var part in PartsOf(plan.Traces[source], holes))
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

    // The bed, the wadis, the pond and the dug trenches: what a road or a level area dug has no shape.
    private static HashSet<CellIndex> HoleCandidates(WorldCapture capture)
    {
        var candidates = new HashSet<CellIndex>(capture.Water);
        foreach (var excavation in capture.Earthworks.Excavations.Where(each => !each.Shapes.IsEmpty))
        {
            candidates.UnionWith(excavation.Cells);
        }

        return candidates;
    }

    // What is left of a drawn trace out of the holes, each part with the arcs of it that were opened.
    private List<Part> PartsOf(DitchTrace drawn, Holes holes)
    {
        var limits = types.Contains(drawn.TypeId) ? LimitsOf(drawn.TypeId) : (CurveLimits?)null;
        var (stroke, opened) = limits is { } curve ? Opened(drawn.Stroke, curve) : (drawn.Stroke, []);
        var trace = drawn with { Stroke = stroke };
        List<Part> whole = [new(trace, [.. opened.Select(arc => arc.Finding)])];
        if (holes.ChainOf(stroke) is not var (faces, cells))
        {
            return whole;
        }

        var inHoles = cells.Where(holes.MayBeHole).ToHashSet();
        if (faces.Count == 0)
        {
            return inHoles.Count > 0 ? [] : whole;
        }

        var stretches = DitchMouths.Split(cells, inHoles, cell => holes.Terrain.Surface(cell).Units);
        if (stretches is [{ OpensAtStart: false, OpensAtEnd: false }])
        {
            return whole;
        }

        inHoles.ExceptWith(stretches.SelectMany(stretch => LandOf(stretch, cells)));
        var land = cells.Except(inHoles).ToHashSet();
        var cuts = DitchMouths.Cut(
            stroke, faces, stretches, holes.Terrain.Shape, limits?.MinRadiusMm ?? 0,
            cell => !land.Contains(cell) && holes.MayBeHole(cell));

        return [.. cuts.Select((cut, i) => PartOf(trace, cut, faces, isFirst: i == 0, opened))];
    }

    // The cells of a stretch but for those of its mouths.
    private static IEnumerable<CellIndex> LandOf(DitchStretch stretch, List<CellIndex> cells) => cells
        .Skip(stretch.FirstFace + (stretch.OpensAtStart ? 1 : 0))
        .Take(stretch.FaceCount + 1 - (stretch.OpensAtStart ? 1 : 0) - (stretch.OpensAtEnd ? 1 : 0));

    // A stretch that no cut gives is refused, and with it the plan: it is never left out in silence.
    private static Part PartOf(
        DitchTrace drawn, DitchCut cut, IReadOnlyList<FaceIndex> faces, bool isFirst, List<OpenedArc> opened)
    {
        var trace = StretchOf(drawn, cut.Stretch, faces.Count, isFirst);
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

    // A cut end is a mouth; an end of the trace stays as asked. The chosen intake is that of the first ditch, the
    // others take theirs at their depth.
    private static DitchTrace StretchOf(DitchTrace drawn, DitchStretch stretch, int faceCount, bool isFirst)
    {
        var keepsStart = stretch.FirstFace == 0 && drawn.Profile.OpensAtStart;
        var keepsEnd = stretch.FirstFace + stretch.FaceCount == faceCount && drawn.Profile.OpensAtEnd;
        var profile = drawn.Profile with
        {
            OpensAtStart = stretch.OpensAtStart || keepsStart,
            OpensAtEnd = stretch.OpensAtEnd || keepsEnd,
        };

        return drawn with { Profile = profile, Pins = isFirst ? drawn.Pins : [] };
    }

    private static DitchTracePreview PreviewOf(Part part, DitchSurvey survey)
    {
        var (trace, opened) = part;
        if (part.Refusal is { } refusal)
        {
            return new(PlanPartClass.NotBuildable, [refusal], trace.Stroke, null, []);
        }

        var order = BuildDitches.TraceOf(trace.Stroke, trace.TypeId, trace.Profile, trace.Slope, trace.Pins, []);
        var result = survey.Examine(order, checksFaces: false);
        var isBuildable = result.Findings.Count == 0;
        var partClass = !isBuildable ? PlanPartClass.NotBuildable
            : opened.Length > 0 ? PlanPartClass.Adjusted : PlanPartClass.Buildable;

        return new(
            partClass,
            [.. result.Findings, .. opened],
            trace.Stroke,
            isBuildable ? order with { Faces = [.. result.Chain!.Faces.Select(face => face.Face)] } : null,
            [.. result.Levels]);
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

    private sealed record Part(DitchTrace Trace, DitchFinding[] Opened)
    {
        // Why it cannot even be cut from the drawn trace.
        public DitchFinding? Refusal { get; init; }
    }

    // Where the holes are and how a trace runs over them.
    private sealed record Holes(
        HashSet<CellIndex> Candidates, CaptureTerrainReader Terrain, Func<CellIndex, bool> IsCaptured)
    {
        /// <returns>Whether a cell is of water or of a trench and has not been filled back.</returns>
        public bool MayBeHole(CellIndex cell) =>
            Candidates.Contains(cell) && !DitchMouths.IsFilledBack(cell, Candidates, Terrain, IsCaptured);

        /// <returns>The faces of a stroke and the cells they join, from its start; null if the rules of the ditch
        /// have to refuse it whole.</returns>
        public (IReadOnlyList<FaceIndex> Faces, List<CellIndex> Cells)? ChainOf(Stroke stroke)
        {
            var (width, height) = (Terrain.Shape.WidthCells, Terrain.Shape.HeightCells);
            ChannelChain chain;
            try
            {
                chain = GridResolve.ResolveChannel(stroke, width, height, DitchMouths.FreeFaces.Instance);
            }
            catch (ArgumentException)
            {
                // An arc may bend past what a position can hold.
                return null;
            }

            if (chain.Fault != ChannelFault.None)
            {
                return null;
            }

            var faces = chain.Faces.Select(face => face.Face).ToArray();

            return (faces, DitchMouths.CellsOf(stroke, faces, Terrain.Shape));
        }
    }
}
