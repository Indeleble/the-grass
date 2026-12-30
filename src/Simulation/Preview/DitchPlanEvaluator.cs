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
    /// <returns>The faces of a trace that can be built are taken for the later ones, as the command does.</returns>
    public DitchPlanPreview Evaluate(DitchPlan plan, WorldCapture capture)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(capture);
        var planned = new HashSet<FaceIndex>();
        var terrain = new CaptureTerrainReader(capture, planned);
        var faces = new DitchFaceUse(
            terrain, DirtRoadCells(capture).Contains, new CaptureWorkOrderSites(capture.Earthworks));
        var survey = new DitchSurvey(types, terrain, faces);
        var previews = ImmutableArray.CreateBuilder<DitchTracePreview>(plan.Traces.Length);
        foreach (var trace in plan.Traces)
        {
            var preview = PreviewOf(trace, survey);
            planned.UnionWith(preview.Order?.Faces ?? []);
            previews.Add(preview);
        }

        var traces = previews.MoveToImmutable();

        return new(traces, CommandOf(traces));
    }

    // Whole or nothing (rule 27): a plan with a trace that cannot be built sends none.
    private static BuildDitchCommand? CommandOf(ImmutableArray<DitchTracePreview> traces) =>
        traces.Length > 0 && traces.All(trace => trace.Order is not null)
            ? BuildDitches.CommandOf([.. traces.Select(trace => trace.Order!.Value)])
            : null;

    private DitchTracePreview PreviewOf(DitchTrace trace, DitchSurvey survey)
    {
        var (stroke, opened) = types.Contains(trace.TypeId)
            ? Opened(trace.Stroke, LimitsOf(trace.TypeId))
            : (trace.Stroke, []);
        var order = BuildDitches.TraceOf(stroke, trace.TypeId, trace.Profile, trace.Slope, trace.Pins, []);
        var result = survey.Examine(order, checksFaces: false);
        var isBuildable = result.Findings.Count == 0;
        var partClass = !isBuildable ? PlanPartClass.NotBuildable
            : opened.Count > 0 ? PlanPartClass.Adjusted : PlanPartClass.Buildable;

        return new(
            partClass,
            [.. result.Findings, .. opened],
            stroke,
            isBuildable ? order with { Faces = [.. result.Chain!.Faces.Select(face => face.Face)] } : null,
            [.. result.Levels]);
    }

    // The limits of a road with the radius of the ditch (rule 32): they are built only by the reader of the road
    // rules, whichever road type is asked for.
    private CurveLimits LimitsOf(int typeId) =>
        roadRules.StrokeLimitsOf(0).Curve with { MinRadiusMm = types.Get(typeId).MinCurveRadiusMm };

    // An arc under the radius keeps its turn and grows, as in the curve modes, and what follows it moves with its
    // end. One that no arc can replace is left as drawn, for the rules to refuse.
    private static (Stroke Stroke, List<DitchFinding> Opened) Opened(Stroke drawn, CurveLimits limits)
    {
        var points = new List<StrokePoint> { drawn.Points[0] };
        var primitives = new List<Primitive>();
        var opened = new List<DitchFinding>();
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

            opened.Add(new(DitchReasons.CurveTooTight, Segment: i));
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
}
