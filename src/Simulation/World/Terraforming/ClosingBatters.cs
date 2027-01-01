using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>What the closing of a cancelled order finds around it, which the order does not own.</summary>
internal interface IClosingSurroundings
{
    bool IsRoad(CellIndex cell);

    /// <summary>A building, a road, the footprint of another order or a column a ditch locks, which a batter may not
    /// tread.</summary>
    bool IsOccupied(CellIndex cell);

    /// <summary>Water at the level of entry of rule 14: a cut may not be done there.</summary>
    bool IsUnderWater(CellIndex cell);

    bool HasWetStockpile(CellIndex cell);

    /// <summary>Whether what the stockpiles with any of these cells hold fits in the other stockpiles: a closing
    /// empties what it treads on (rule 5) and has to end.</summary>
    bool CanEmptyUnder(IReadOnlySet<CellIndex> cells);
}

/// <param name="Kept">The cells of the order whose ground stays: those of its finished segments.</param>
/// <param name="Unfinished">The cells of the order that were not done.</param>
/// <param name="EarthCm3">The earth the stores hold, once what the order had reserved is back.</param>
internal sealed record ClosingRequest(
    IReadOnlySet<CellIndex> Kept, IReadOnlySet<CellIndex> Unfinished, StandingWalls Walls, long EarthCm3);

/// <param name="TakesCm3">The earth a fill reserves whole.</param>
/// <param name="GivesCm3">The earth a cut brings to the stockpile.</param>
internal sealed record ClosingBatter(
    ClosingEdgeId Edge, IReadOnlyList<PlannedCell> Cells, long TakesCm3, long GivesCm3);

/// <param name="Batters">Cuts first, then fills, each by edge.</param>
internal sealed record ClosingPlan(IReadOnlyList<ClosingBatter> Batters, IReadOnlyList<OpenStep> OpenSteps);

/// <summary>The batters that close the borders a cancelled order leaves between what is done and what is not
/// (terraforming, rule 12). A border is each kept cell with cells of the order beside it that stand over it or
/// under it by more than the steepest earth holds; its batter grows from the kept cell. A cell that an earlier
/// border has taken is not taken again.</summary>
internal sealed class ClosingBatters(
    ITerrainReader terrain,
    IReadOnlyList<Substrate> substrates,
    TerraformingParameters parameters,
    IClosingSurroundings around)
{
    private const double CellM = GridResolve.CellSizeMm / 1000.0;

    public ITerrainReader Terrain => terrain;

    public ClosingPlan Plan(ClosingRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var ground = new ColumnGround(terrain, substrates);
        var grown = EdgesOf(request, ground)
            .Select(edge => (edge.Key, Beside: edge.Value, Batters: GrowBatters(request, ground, edge.Key, edge.Value)))
            .ToArray();
        var rejected = new Dictionary<ClosingEdgeId, OpenStepCause>();
        while (true)
        {
            var run = new Run(request.EarthCm3);
            var before = rejected.Count;
            PlanOnce(request, run, grown, rejected);
            if (rejected.Count == before)
            {
                return new ClosingPlan(run.Batters, run.OpenSteps);
            }
        }
    }

    // The cells that borders share go only to the borders that are not rejected, so that a rejected border takes
    // none from the others; a border found rejected now makes the pass run again without it.
    private void PlanOnce(
        ClosingRequest request,
        Run run,
        (ClosingEdgeId Key, List<CellIndex> Beside, Batters Batters)[] grown,
        Dictionary<ClosingEdgeId, OpenStepCause> rejected)
    {
        var owners = OwnersOf(grown.Where(one => !rejected.ContainsKey(one.Key)).Select(one => (one.Key, one.Batters)));
        var rejectedBefore = rejected.Keys.ToHashSet();
        foreach (var (edge, beside, batters) in grown)
        {
            var border = new Border(edge, beside, batters.Unlanded.Contains(edge.Cell));
            if (rejectedBefore.Contains(edge))
            {
                run.OpenSteps.Add(OpenStepOf(border, rejected[edge]));
                continue;
            }

            PlannedCell[] cells =
            [
                .. batters.Cells.Where(cell => owners[cell.Cell] == edge).OrderBy(cell => cell.Cell.Value),
            ];
            // A border short of earth keeps its cells: freeing them would ask the others for more earth than the
            // stores hold, and each one that fell short would free more.
            if (Close(request, run, border, cells) is { } cause && cause != OpenStepCause.NoEarth)
            {
                rejected[edge] = cause;
            }
        }
    }

    private static OpenStep OpenStepOf(Border border, OpenStepCause cause) =>
        new(border.Edge, cause, [.. border.Beside.OrderBy(cell => cell.Value)]);

    // Where banks overlap, the cell goes to the one that cuts deepest or fills highest, and a cut keeps it from
    // a fill; a tie goes to the border that comes first.
    private static Dictionary<CellIndex, ClosingEdgeId> OwnersOf(
        IEnumerable<(ClosingEdgeId Edge, Batters Batters)> grown)
    {
        var owners = new Dictionary<CellIndex, (ClosingEdgeId Edge, int Level)>();
        foreach (var (edge, batters) in grown)
        {
            foreach (var cell in batters.Cells)
            {
                var level = cell.Target.Units;
                if (!owners.TryGetValue(cell.Cell, out var held) || Beats(edge.Kind, level, held))
                {
                    owners[cell.Cell] = (edge, level);
                }
            }
        }

        return owners.ToDictionary(owner => owner.Key, owner => owner.Value.Edge);
    }

    private static bool Beats(SegmentKind kind, int level, (ClosingEdgeId Edge, int Level) held) =>
        kind != held.Edge.Kind
            ? kind == SegmentKind.Cut
            : kind == SegmentKind.Cut ? level < held.Level : level > held.Level;

    // Nothing to do where the face is all rock: the batter finds no cell to change.
    // Returns the cause when the border is left as an open step.
    private OpenStepCause? Close(ClosingRequest request, Run run, Border border, PlannedCell[] cells)
    {
        var edge = border.Edge;
        if (cells.Length == 0 && !border.IsUnlanded)
        {
            return null;
        }

        var volumes = SegmentVolumes.Of(
            terrain, substrates, [.. cells.Select(cell => new TargetCell(cell.Cell, cell.Target))]);
        var batter = new ClosingBatter(
            edge,
            cells,
            edge.Kind == SegmentKind.Fill ? volumes.Fill.CubicCentimetres : 0,
            edge.Kind == SegmentKind.Cut ? volumes.Soil.Sum(material => material.Volume.CubicCentimetres) : 0);
        if (CauseOf(request, run, batter, border) is { } cause)
        {
            run.OpenSteps.Add(OpenStepOf(border, cause));
            return cause;
        }

        run.Accept(batter);

        return null;
    }

    private OpenStepCause? CauseOf(ClosingRequest request, Run run, ClosingBatter batter, Border border)
    {
        if (around.IsRoad(batter.Edge.Cell) && border.Beside.Any(around.IsRoad))
        {
            return OpenStepCause.BetweenRoads;
        }

        if (border.IsUnlanded)
        {
            return OpenStepCause.NotLanding;
        }

        var cells = batter.Cells.Select(cell => cell.Cell).ToArray();
        if (Treads(run, cells))
        {
            return OpenStepCause.Treads;
        }

        if (request.Walls.LosesSupport(batter.Cells, _ => true))
        {
            return OpenStepCause.LosesSupport;
        }

        var isDug = batter.Edge.Kind == SegmentKind.Cut && cells.Any(around.IsUnderWater);
        if (isDug || cells.Any(around.HasWetStockpile))
        {
            return OpenStepCause.UnderWater;
        }

        return batter.TakesCm3 > run.EarthCm3 ? OpenStepCause.NoEarth : null;
    }

    // With the cells already taken: the stockpiles under all the batters are emptied by the same closing.
    private bool Treads(Run run, CellIndex[] cells) =>
        cells.Any(around.IsOccupied) || !around.CanEmptyUnder(run.CellsWith(cells));

    private SortedDictionary<ClosingEdgeId, List<CellIndex>> EdgesOf(ClosingRequest request, ColumnGround ground)
    {
        var edges = new SortedDictionary<ClosingEdgeId, List<CellIndex>>();
        foreach (var kept in request.Kept)
        {
            if (request.Walls.TryGetCrown(kept, out _))
            {
                continue;
            }

            var from = terrain.Shape.CellAt(kept);
            foreach (var next in Neighbours(from))
            {
                var cell = terrain.Shape.IndexOf(next);
                var rise = terrain.Surface(cell).Units - terrain.Surface(kept).Units;
                if (request.Unfinished.Contains(cell) && IsVertical(from, next, rise, ground))
                {
                    var edge = new ClosingEdgeId(kept, rise > 0 ? SegmentKind.Cut : SegmentKind.Fill);
                    edges.TryAdd(edge, []);
                    edges[edge].Add(cell);
                }
            }
        }

        return edges;
    }

    private static bool IsVertical(GridCell from, GridCell to, int rise, ColumnGround ground)
    {
        var (x, z) = (to.X - from.X, to.Z - from.Z);
        var runM = Math.Sqrt((x * x) + (z * z)) * CellM;

        return OpenSteps.HasVerticalDrop(Math.Abs(rise), runM, ground.FillAngleDeg);
    }

    private IEnumerable<GridCell> Neighbours(GridCell at)
    {
        for (var z = Math.Max(0, at.Z - 1); z <= Math.Min(terrain.Shape.HeightCells - 1, at.Z + 1); z++)
        {
            for (var x = Math.Max(0, at.X - 1); x <= Math.Min(terrain.Shape.WidthCells - 1, at.X + 1); x++)
            {
                if (x != at.X || z != at.Z)
                {
                    yield return new GridCell(x, z);
                }
            }
        }
    }

    // The bank grows from the kept cell, which stays at its level, over the cells the order did not do.
    private Batters GrowBatters(
        ClosingRequest request, ColumnGround ground, ClosingEdgeId edge, List<CellIndex> beside)
    {
        var area = request.Kept.ToDictionary(
            cell => cell, cell => new PlannedCell(cell, terrain.Surface(cell), terrain.Surface(cell)));
        var batters = new Batters(terrain, ground, parameters.MaxBatterWidthM, area, request.Walls);
        var levels = beside.Select(cell => terrain.Surface(cell).Units).ToArray();
        var far = edge.Kind == SegmentKind.Cut ? levels.Max() : levels.Min();
        batters.GrowFrom(new PlannedCell(edge.Cell, new Elevation(far), terrain.Surface(edge.Cell)));

        return batters;
    }

    // A border to close: its edge, the cells of the step beside it and whether its batter finds no ground to land on.
    private sealed record Border(ClosingEdgeId Edge, List<CellIndex> Beside, bool IsUnlanded);

    // What has been worked out so far: the earth left and the cells already taken.
    private sealed class Run(long earthCm3)
    {
        public long EarthCm3 { get; private set; } = earthCm3;

        public List<ClosingBatter> Batters { get; } = [];

        public List<OpenStep> OpenSteps { get; } = [];

        public HashSet<CellIndex> CellsWith(IEnumerable<CellIndex> more) =>
            [.. Batters.SelectMany(batter => batter.Cells.Select(cell => cell.Cell)), .. more];

        // What a cut gives is added without passing the largest amount, which stands for "all there is".
        public void Accept(ClosingBatter batter)
        {
            Batters.Add(batter);
            EarthCm3 = EarthCm3 > long.MaxValue - batter.GivesCm3
                ? long.MaxValue
                : EarthCm3 + batter.GivesCm3 - batter.TakesCm3;
        }
    }
}
