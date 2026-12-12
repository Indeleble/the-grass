using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>A cell of the drawn area and the level the order asks for.</summary>
public readonly record struct TargetCell(CellIndex Cell, Elevation Target);

/// <summary>The levels an order leaves, over its area and its batters.</summary>
/// <param name="Cells">The area and the batter cells, in ascending order of cell.</param>
public sealed record TargetSurface(IReadOnlyList<PlannedCell> Cells, Footprint Footprint)
{
    /// <param name="substrates">The catalogue, in the order the substrate numbers of the grid point into.
    /// </param>
    /// <param name="area">The cells of the drawn area, each once, in any order.</param>
    public static TargetSurface Of(
        ITerrainReader terrain,
        IReadOnlyList<Substrate> substrates,
        double maxBatterWidthM,
        ReadOnlySpan<TargetCell> area)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        ArgumentNullException.ThrowIfNull(substrates);

        var planned = new Dictionary<CellIndex, PlannedCell>(area.Length);
        foreach (var (cell, target) in area)
        {
            planned.Add(cell, new PlannedCell(cell, terrain.Surface(cell), target));
        }

        var ground = new ColumnGround(terrain, substrates);
        var batters = new Batters(terrain, ground, maxBatterWidthM, planned);
        foreach (var edge in planned.Values.OrderBy(cell => cell.Cell.Value))
        {
            batters.GrowFrom(edge);
        }

        PlannedCell[] cells = [.. planned.Values.Concat(batters.Cells).OrderBy(cell => cell.Cell.Value)];
        var footprint = new Footprint(
            [.. cells.Select(cell => cell.Cell)],
            batters.Unlanded,
            SlopeCheck.TooSteep(terrain.Shape, ground, planned));

        return new TargetSurface(cells, footprint);
    }

    // The banks without a wall that leave the area: each edge cell spreads its own over the cells around it,
    // ring by ring, for as long as they have not met the ground.
    private sealed class Batters(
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
            .Select(batter => new PlannedCell(
                batter.Key, terrain.Surface(batter.Key), new Elevation(batter.Value)));

        /// <summary>In the order the edge cells were grown from.</summary>
        public IReadOnlyList<CellIndex> Unlanded => _unlanded;

        public void GrowFrom(PlannedCell edge)
        {
            if (edge.Target == edge.Current)
            {
                return;
            }

            var from = terrain.Shape.CellAt(edge.Cell);
            var reached = new List<(CellIndex Cell, int Level)>();
            var seen = new HashSet<CellIndex>();
            var open = new Queue<GridCell>([from]);
            var isCut = edge.Target.Units < edge.Current.Units;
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

                    if (DistanceM(from, next) > maxWidthM)
                    {
                        _unlanded.Add(edge.Cell);
                        return;
                    }

                    reached.Add((cell, level));
                    open.Enqueue(next);
                }
            }

            Keep(reached, isCut);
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

        private static double DistanceM(GridCell from, GridCell to)
        {
            double x = to.X - from.X;
            double z = to.Z - from.Z;

            return Math.Sqrt((x * x) + (z * z)) * CellM;
        }

        // The bank goes straight from the edge cell to the target, a sample per cell, taking the strata of
        // each column it crosses; once it meets the ground it goes no further.
        private int? LevelAt(GridCell from, GridCell to, int edgeLevel, bool isCut)
        {
            var samples = Math.Max(Math.Abs(to.X - from.X), Math.Abs(to.Z - from.Z));
            var distanceM = DistanceM(from, to);
            double climbed = edgeLevel;
            var level = edgeLevel;
            for (var sample = 1; sample <= samples; sample++)
            {
                var cell = terrain.Shape.IndexOf(new GridCell(
                    Between(from.X, to.X, sample, samples), Between(from.Z, to.Z, sample, samples)));
                if (isCut)
                {
                    climbed = ground.Climb(cell, climbed, distanceM / samples);
                    level = (int)Math.Floor(climbed);
                }
                else
                {
                    var drop = ColumnGround.Tangent(ground.FillAngleDeg) * distanceM * sample / samples;
                    level = edgeLevel - (int)Math.Floor(drop * Elevation.UnitsPerMetre);
                }

                var surface = terrain.Surface(cell).Units;
                if (isCut ? level >= surface : level <= surface)
                {
                    return null;
                }
            }

            return level;
        }

        // The nearest whole cell to a fraction of the way, in integers.
        private static int Between(int from, int to, int part, int parts) =>
            from + (int)Math.Floor(((2.0 * (to - from) * part) + parts) / (2 * parts));
    }
}
