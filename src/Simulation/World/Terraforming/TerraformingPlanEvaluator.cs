using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>
/// The rules of a terraforming plan, the same for the preview and for the confirmation (ADR-0016 D8). For now the
/// trench, an excavation along a stroke with a width and a level bottom, the fill of an area, a polygon with one
/// target level (interface rules 18 and 19), and the free wall with a flat crown along its strokes (rule 23). One
/// part per stroke, in its order; the whole plan is one work order.
/// </summary>
public sealed class TerraformingPlanEvaluator : IPlanEvaluator<TerraformingPlan>
{
    /// <summary>The work of the order, in milliseconds.</summary>
    public const string WorkCost = "terraforming_work";

    /// <summary>Followed by the id of a substrate that is not rock: the earth cut of it, in cm³.</summary>
    public const string CutCostPrefix = "terraforming_cut:";

    /// <summary>The rock cut, which comes out as stone, in cm³.</summary>
    public const string StoneCost = "terraforming_stone";

    /// <summary>The earth an area to fill needs, in cm³, whatever substrate it turns out to be.</summary>
    public const string FillCost = "terraforming_fill";

    /// <summary>Followed by the id of the resource a wall is built of: how much of it the walls take, in cm³.</summary>
    public const string WallCostPrefix = "terraforming_wall:";

    /// <summary>A warning: part of the band is already at the bottom or below, and is left as it is. Its parameter
    /// is that surface in m².</summary>
    public const string SegmentNotExcavated = "segment_not_excavated";

    /// <summary>The plan changes no cell.</summary>
    public const string PlanChangesNothing = "plan_changes_nothing";

    // A unit of measure: the square millimetres of a square metre.
    private const long SquareMmPerSquareMetre = 1_000_000;
    private const long CellAreaM2 = (long)GridResolve.CellSizeMm * GridResolve.CellSizeMm / SquareMmPerSquareMetre;

    private readonly ISubstrateCatalogueReader _catalogue;

    /// <param name="catalogue">The substrates the cut is priced by (ADR-0016 D8: an evaluator only reads).</param>
    public TerraformingPlanEvaluator(ISubstrateCatalogueReader catalogue)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        _catalogue = catalogue;
    }

    public void Evaluate(in TerraformingPlan plan, IWorldReaders world, PlanEvaluation result)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(result);
        var resolved = ResolvedPlan.Of(plan, world.Terrain);
        if (resolved.Strokes.Count == 0)
        {
            result.AddPart(PlanPartClass.NotBuildable, new PlanReason(PlanChangesNothing));
            return;
        }

        var order = resolved.Area.IsEmpty && resolved.Walls.IsEmpty
            ? null
            : world.Terraforming.Evaluate(resolved.Area.AsSpan(), resolved.Walls);
        if (order is not null)
        {
            // Here and not when confirming: this runs on the thread of the query (ADR-0016 D9).
            result.OrderFingerprint = WorkOrderFingerprint.Of([order], world.Terrain, _catalogue.Substrates);
        }

        foreach (var stroke in resolved.Strokes)
        {
            AddPart(stroke, order, result);
        }

        if (order is { IsBuildable: true })
        {
            AddCosts(plan.Action, order, world.Terrain, result);
        }
    }

    /// <summary>The command that orders the plan, with the cells, levels and walls <see cref="Evaluate"/> read. It only
    /// resolves cells, so that the view can arm it without pricing the order again.</summary>
    /// <param name="seen">The <see cref="PlanEvaluation.OrderFingerprint"/> of the evaluation being confirmed.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "CA1822:Mark members as static",
        Justification = "The view arms the command with the same evaluator it evaluated with (ADR-0016 D8).")]
    public ConfirmWorkOrderCommand CommandOf(in TerraformingPlan plan, IWorldReaders world, PlanFingerprint seen)
    {
        ArgumentNullException.ThrowIfNull(world);
        var resolved = ResolvedPlan.Of(plan, world.Terrain);
        return new(resolved.Area, resolved.Walls, Fingerprint: seen) { Shapes = resolved.Shapes };
    }

    // The order is one for the whole plan: what turns it down turns down every stroke that changes something.
    private static void AddPart(ResolvedStroke stroke, WorkOrderEvaluation? order, PlanEvaluation result)
    {
        if (stroke.Fault is { } fault)
        {
            result.AddPart(PlanPartClass.NotBuildable, new PlanReason(fault));
        }
        else if (order is { IsBuildable: false })
        {
            var id = WorkOrderRejections.IdOf(order.Reason)
                ?? throw new InvalidOperationException($"The validation gave reason {order.Reason.Id}, which has no id.");
            result.AddPart(PlanPartClass.NotBuildable, new PlanReason(id));
        }
        else if (stroke.UndugCells > 0)
        {
            var surfaceM2 = checked((int)(stroke.UndugCells * CellAreaM2));
            result.AddPart(PlanPartClass.Buildable, new PlanReason(SegmentNotExcavated, surfaceM2));
        }
        else
        {
            result.AddPart(PlanPartClass.Buildable);
        }
    }

    // What a fill needs is one figure: which earth will come is not known yet (terraforming, rule 8).
    private void AddCosts(
        TerraformingAction action, WorkOrderEvaluation order, ITerrainReader terrain, PlanEvaluation result)
    {
        result.AddCost(WorkCost, order.Work.Milliseconds);
        foreach (var material in order.WallMaterials)
        {
            result.AddCost(WallCostPrefix + material.ResourceId, material.Volume.CubicCentimetres);
        }

        // The level of a wall segment is its crown, not ground to move.
        TargetCell[] cells =
        [
            .. order.Segments.Where(segment => segment.Task != SegmentTask.Wall)
                .SelectMany(segment => segment.Cells.IsDefault ? [] : segment.Cells),
        ];
        var volumes = SegmentVolumes.Of(terrain, _catalogue.Substrates, cells);
        foreach (var material in volumes.Soil)
        {
            result.AddCost(CutCostPrefix + _catalogue.Ids[material.Substrate], material.Volume.CubicCentimetres);
        }

        result.AddCost(StoneCost, volumes.Rock.CubicCentimetres);

        if (action == TerraformingAction.Fill)
        {
            result.AddCost(FillCost, volumes.Fill.CubicCentimetres);
        }
    }
}

/// <summary>The substrates of the map as a terraforming plan prices its cut, in the order the substrate numbers of
/// the terrain point into.</summary>
public interface ISubstrateCatalogueReader
{
    IReadOnlyList<Substrate> Substrates { get; }

    /// <summary>Their text ids, in the same order.</summary>
    IReadOnlyList<string> Ids { get; }
}

/// <summary>The substrates of a map and their ids, already loaded.</summary>
public sealed record SubstrateCatalogue : ISubstrateCatalogueReader
{
    public SubstrateCatalogue(IReadOnlyList<Substrate> substrates, IReadOnlyList<string> ids)
    {
        ArgumentNullException.ThrowIfNull(substrates);
        ArgumentNullException.ThrowIfNull(ids);
        if (substrates.Count != ids.Count)
        {
            throw new ArgumentException("Every substrate needs its text id, in the same order.", nameof(ids));
        }

        (Substrates, Ids) = (substrates, ids);
    }

    public IReadOnlyList<Substrate> Substrates { get; }

    public IReadOnlyList<string> Ids { get; }
}

/// <summary>What one stroke of a plan does: a fault that keeps it from changing anything, or the cells of a trench band it
/// leaves as they are and, if it digs any, the shape it digs.</summary>
internal readonly record struct ResolvedStroke(string? Fault, int UndugCells, ExcavationShape? Shape = null);

/// <summary>A plan resolved to cells. In a trench each stroke has its own width and depth, from its own first point, and the
/// lowest bottom holds where two meet; in a fill the highest level does. A free wall has one crown for all its strokes.
/// </summary>
internal sealed class ResolvedPlan
{
    private ResolvedPlan(
        IReadOnlyList<ResolvedStroke> strokes, ImmutableArray<TargetCell> area, ImmutableArray<WallLine> walls) =>
        (Strokes, Area, Walls) = (strokes, area, walls);

    public IReadOnlyList<ResolvedStroke> Strokes { get; }

    /// <summary>The cells to change, in ascending order, each once.</summary>
    public ImmutableArray<TargetCell> Area { get; }

    /// <summary>The walls to raise, stroke by stroke.</summary>
    public ImmutableArray<WallLine> Walls { get; }

    /// <summary>The shapes of the strokes that dig something, stroke by stroke.</summary>
    public ImmutableArray<ExcavationShape> Shapes =>
        [.. Strokes.Where(stroke => stroke.Shape is not null).Select(stroke => stroke.Shape!.Value)];

    public static ResolvedPlan Of(TerraformingPlan plan, ITerrainReader terrain)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(terrain);

        var strokes = plan.Strokes.IsDefault ? [] : plan.Strokes;
        if (plan is { Action: TerraformingAction.FreeWall, Form: TerraformingForm.Line })
        {
            return OfFreeWall(plan, strokes, terrain);
        }

        var levels = new SortedDictionary<int, int>();
        Func<TerraformingStroke, ResolvedStroke> resolve = (plan.Action, plan.Form) switch
        {
            (TerraformingAction.Excavate, TerraformingForm.Line) => stroke => Dig(stroke, terrain, levels),
            (TerraformingAction.Fill, TerraformingForm.Area) => stroke => Raise(stroke, terrain, levels),

            // [PREGUNTA: aplicada la recomendada — the other actions and forms come with their own
            // stories; until then they are not evaluated]
            _ => throw new NotSupportedException($"{plan.Action} by {plan.Form} is not evaluated yet."),
        };
        var resolved = strokes.Select(resolve).ToList();
        ImmutableArray<TargetCell> area =
            [.. levels.Select(cell => new TargetCell(new CellIndex(cell.Key), new Elevation(cell.Value)))];

        return new(resolved, area, []);
    }

    private static ResolvedPlan OfFreeWall(
        TerraformingPlan plan, ImmutableArray<TerraformingStroke> strokes, ITerrainReader terrain)
    {
        var walls = ImmutableArray.CreateBuilder<WallLine>();
        var taken = new HashSet<CellIndex>();
        var fault = FaultOfFreeWall(plan, strokes, terrain, out var crown);
        var resolved = strokes.Select(stroke => new ResolvedStroke(fault ?? Wall(stroke), 0)).ToList();

        return new(resolved, [], walls.ToImmutable());

        // A stretch over the crown all along has nothing to raise, so it is no wall of the order.
        string? Wall(TerraformingStroke stroke)
        {
            if (!stroke.Points.IsDefault && stroke.Points.Any(point => !IsOnTheMap(point, terrain.Shape)))
            {
                return WorkOrderRejections.IdOf(WorkOrderRejections.NotOnMap);
            }

            var before = walls.Count;
            walls.AddRange(FreeWallLines.Of(stroke.Points, terrain.Shape, (byte)plan.WallMaterial, crown, taken)
                .Where(line => line.Cells.Any(cell => terrain.Surface(cell).Units < crown.Units)));

            return walls.Count == before ? TerraformingPlanEvaluator.PlanChangesNothing : null;
        }
    }

    // What keeps the whole wall from being planned. The crown is the ground of the cell of the first point drawn plus
    // the height, the same for every stroke (terraforming, rule 9a).
    private static string? FaultOfFreeWall(
        TerraformingPlan plan, ImmutableArray<TerraformingStroke> strokes, ITerrainReader terrain, out Elevation crown)
    {
        crown = default;
        if (plan.WallHeight <= 0)
        {
            return WorkOrderRejections.IdOf(WorkOrderRejections.WallTooLow);
        }

        // One that is no byte is of no wall line; the validation knows how many there are.
        if (plan.WallMaterial is < byte.MinValue or > byte.MaxValue)
        {
            return WorkOrderRejections.IdOf(WorkOrderRejections.UnknownWallMaterial);
        }

        var drawn = strokes.FirstOrDefault(stroke => !stroke.Points.IsDefaultOrEmpty).Points;
        if (drawn.IsDefault)
        {
            return TerraformingPlanEvaluator.PlanChangesNothing;
        }

        if (!IsOnTheMap(drawn[0], terrain.Shape))
        {
            return WorkOrderRejections.IdOf(WorkOrderRejections.NotOnMap);
        }

        // A height past the last level is still too high for any material.
        var ground = terrain.Surface(terrain.Shape.CellContaining(drawn[0])).Units;
        crown = new Elevation((int)Math.Min(int.MaxValue, (long)ground + plan.WallHeight));
        return null;
    }

    // The level of an area is absolute: a cell already there or above is left as it is (only up, interface rule
    // 19). Where two areas share a cell, the highest level holds.
    private static ResolvedStroke Raise(
        TerraformingStroke stroke, ITerrainReader terrain, SortedDictionary<int, int> highest)
    {
        var shape = terrain.Shape;
        var outline = stroke.Points.AsSpan();
        var runs = outline.Length < 3 ? [] : GridResolve.ShapeCells(outline, shape.WidthCells, shape.HeightCells);
        var raised = 0;
        foreach (var run in runs)
        {
            for (var x = run.FirstX; x <= run.LastX; x++)
            {
                var cell = new CellIndex((run.Row * shape.WidthCells) + x);
                if (terrain.Surface(cell).Units >= stroke.Level)
                {
                    continue;
                }

                raised++;
                highest[cell.Value] = highest.TryGetValue(cell.Value, out var other)
                    ? Math.Max(other, stroke.Level)
                    : stroke.Level;
            }
        }

        return raised == 0 ? new(TerraformingPlanEvaluator.PlanChangesNothing, 0) : new(null, 0);
    }

    // The bottom is the ground of the cell of the first point less the depth, the same along the whole stroke;
    // a cell of the band already there or below is not dug (only down, interface rule 19).
    private static ResolvedStroke Dig(TerraformingStroke stroke, ITerrainReader terrain, SortedDictionary<int, int> lowest)
    {
        var axis = stroke.Points;
        var shape = terrain.Shape;
        if (stroke.WidthMm <= 0 || axis.IsDefaultOrEmpty)
        {
            return new(TerraformingPlanEvaluator.PlanChangesNothing, 0);
        }

        if (!IsOnTheMap(axis[0], shape))
        {
            return new(WorkOrderRejections.IdOf(WorkOrderRejections.NotOnMap), 0);
        }

        var bottom = checked(terrain.Surface(shape.CellContaining(axis[0])).Units - stroke.Level);
        var (dug, undug) = (0, 0);
        foreach (var cell in StrokeBand.Cells(axis.AsMemory(), stroke.WidthMm, shape))
        {
            if (terrain.Surface(cell).Units <= bottom)
            {
                undug++;
                continue;
            }

            dug++;
            lowest[cell.Value] = lowest.TryGetValue(cell.Value, out var other) ? Math.Min(other, bottom) : bottom;
        }

        return dug == 0
            ? new(TerraformingPlanEvaluator.PlanChangesNothing, 0)
            : new(null, undug, new ExcavationShape(axis, stroke.WidthMm, new Elevation(bottom)));
    }

    private static bool IsOnTheMap(Mm2 point, GridShape shape) =>
        point.X >= 0 && point.Z >= 0
        && point.X < (long)shape.WidthCells * GridResolve.CellSizeMm
        && point.Z < (long)shape.HeightCells * GridResolve.CellSizeMm;
}
