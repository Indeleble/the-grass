using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>The banks without a wall that leave the area: each edge cell spreads its own over the cells around
/// it, ring by ring, for as long as they have not met the ground.</summary>
internal sealed class Batters(
    ITerrainReader terrain,
    ColumnGround ground,
    double maxWidthM,
    IReadOnlyDictionary<CellIndex, PlannedCell> area)
{
    private const double CellM = GridResolve.CellSizeMm / 1000.0;

    private readonly Dictionary<CellIndex, int> _cuts = [];
    private readonly Dictionary<CellIndex, int> _fills = [];
    private readonly List<CellIndex> _unlanded = [];

    /// <summary>Where a cut and a fill meet on a cell, the cut stays.</summary>
    public IEnumerable<PlannedCell> Cells => _cuts
        .Concat(_fills.Where(fill => !_cuts.ContainsKey(fill.Key)))
        .Select(batter => new PlannedCell(batter.Key, terrain.Surface(batter.Key), new Elevation(batter.Value)));

    /// <summary>In the order the edge cells were grown from.</summary>
    public IReadOnlyList<CellIndex> Unlanded => _unlanded;

    public void GrowFrom(PlannedCell edge)
    {
        if (edge.Target == edge.Current)
        {
            return;
        }

        var isCut = edge.Target.Units < edge.Current.Units;
        if (Reach(edge, isCut) is { } reached)
        {
            Keep(reached, isCut);
        }
        else
        {
            _unlanded.Add(edge.Cell);
        }
    }

    /// <returns>The cells the bank of an edge cell changes, or null if it does not land within the maximum
    /// width.</returns>
    private List<(CellIndex Cell, int Level)>? Reach(PlannedCell edge, bool isCut)
    {
        var from = terrain.Shape.CellAt(edge.Cell);
        var reached = new List<(CellIndex Cell, int Level)>();
        var seen = new HashSet<CellIndex>();
        var open = new Queue<GridCell>([from]);
        while (open.TryDequeue(out var at))
        {
            foreach (var next in Neighbours(at))
            {
                var cell = terrain.Shape.IndexOf(next);
                if (area.ContainsKey(cell) || !seen.Add(cell)
                    || LevelAt(from, next, edge.Target.Units, isCut) is not { } level)
                {
                    continue;
                }

                if (DistanceM(from, next) - (StepM(from, next) / 2) > maxWidthM)
                {
                    return null;
                }

                reached.Add((cell, level));
                open.Enqueue(next);
            }
        }

        return reached;
    }

    private void Keep(List<(CellIndex Cell, int Level)> reached, bool isCut)
    {
        var levels = isCut ? _cuts : _fills;
        foreach (var (cell, level) in reached)
        {
            levels[cell] = !levels.TryGetValue(cell, out var other)
                ? level
                : isCut ? Math.Min(level, other) : Math.Max(level, other);
        }
    }

    private IEnumerable<GridCell> Neighbours(GridCell at)
    {
        for (var z = Math.Max(0, at.Z - 1); z <= Math.Min(terrain.Shape.HeightCells - 1, at.Z + 1); z++)
        {
            for (var x = Math.Max(0, at.X - 1); x <= Math.Min(terrain.Shape.WidthCells - 1, at.X + 1); x++)
            {
                yield return new GridCell(x, z);
            }
        }
    }

    // The bank goes straight from the edge cell to the target, a sample per cell; once it meets the ground it
    // goes no further. The edge cell is ground of the area up to its border (F1 counts its whole square), so the
    // run of the first sample is only the half from there to its centre.
    private int? LevelAt(GridCell from, GridCell to, int edgeLevel, bool isCut)
    {
        var samples = Samples(from, to);
        var stepM = StepM(from, to);
        double bank = edgeLevel;
        var level = edgeLevel;
        for (var sample = 1; sample <= samples; sample++)
        {
            var cell = terrain.Shape.IndexOf(new GridCell(
                Between(from.X, to.X, sample, samples), Between(from.Z, to.Z, sample, samples)));
            // A cut takes the strata of each column it crosses; a fill has one angle all the way.
            bank = isCut
                ? ground.Climb(cell, bank, sample == 1 ? stepM / 2 : stepM)
                : edgeLevel - (ground.FillRisePerM * stepM * (sample - 0.5));
            level = isCut ? (int)Math.Floor(bank) : edgeLevel - (int)Math.Floor(edgeLevel - bank);

            var surface = terrain.Surface(cell).Units;
            if (isCut ? level >= surface : level <= surface)
            {
                return null;
            }
        }

        return level;
    }

    private static int Samples(GridCell from, GridCell to) =>
        Math.Max(Math.Abs(to.X - from.X), Math.Abs(to.Z - from.Z));

    private static double StepM(GridCell from, GridCell to) => DistanceM(from, to) / Samples(from, to);

    private static double DistanceM(GridCell from, GridCell to)
    {
        double x = to.X - from.X;
        double z = to.Z - from.Z;

        return Math.Sqrt((x * x) + (z * z)) * CellM;
    }

    // The nearest whole cell to a fraction of the way, in integers.
    private static int Between(int from, int to, int part, int parts) =>
        from + (int)Math.Floor(((2.0 * (to - from) * part) + parts) / (2 * parts));
}
