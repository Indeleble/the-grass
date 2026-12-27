using System;
using System.Collections.Generic;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using ChunkCells = TheGrass.Simulation.World.Terrain.ChunkCells;

namespace TheGrass.Simulation.Vegetation;

/// <summary>What the grass of a map lives on.</summary>
/// <param name="FertilityBySubstrate">One per substrate, in load order, as the columns of the terrain number them.
/// That of a rock is never read.</param>
public sealed record HerbaceousConditions(
    FreeCells FreeCells, IReadOnlyList<double> FertilityBySubstrate, HerbParameters Herb);

/// <summary>The grass of the whole map, day after day (vegetation, rules 15, 21 and 24; F8).</summary>
public sealed class HerbaceousDayStep
{
    private const int Moistures = HerbaceousLayer.FullMoisture + 1;

    // Technical: the rows of chunks that run before the soil is given what they have for it. All at once, a map of
    // 4 km whose dry grass is full would need 33 MB for it, and these need 4.
    private const int RowsPerRound = 16;

    private readonly HerbaceousLayer _layer;
    private readonly FreeSoilMap _soil;
    private readonly HerbParameters _herb;
    private readonly IOrganicMatterInput _organicMatter;

    // The cover a cell tends to by its substrate and the moisture it feels, both in units of the layer. The first row
    // is that of a cell which is not free.
    private readonly ushort[] _goals;

    // Scratch of one run, not state: what a cover moves in the day by what it lacks to its goal, from -FullCover on.
    private readonly short[] _moves = new short[(2 * HerbaceousLayer.FullCover) + 1];

    // Scratch too: what does not fit in the dry biomass of its cell, by row of chunks of a round. Kept so as not to
    // ask for the memory again every day.
    private readonly (CellIndex Cell, int Units)[][] _surplus;
    private readonly int[] _surplusCount;

    /// <remarks>The formulas are worked out here and once a day, and the cells look them up: with one formula per
    /// cell, a map of 4 km took three times its budget.</remarks>
    /// <exception cref="ArgumentException">The layer is not of the shape of the ground, or there is not one fertility
    /// per substrate.</exception>
    public HerbaceousDayStep(HerbaceousLayer layer, HerbaceousConditions conditions, IOrganicMatterInput organicMatter)
    {
        ArgumentNullException.ThrowIfNull(layer);
        ArgumentNullException.ThrowIfNull(conditions);
        ArgumentNullException.ThrowIfNull(organicMatter);

        _layer = layer;
        _soil = conditions.FreeCells.OfWholeMap();
        ThrowIfNotOfTheGround(layer, conditions, _soil);

        _surplusCount = new int[Math.Min(RowsPerRound, layer.Shape.ChunksZ)];
        _surplus = new (CellIndex, int)[_surplusCount.Length][];
        Array.Fill(_surplus, []);
        _herb = conditions.Herb;
        _organicMatter = organicMatter;
        _goals = GoalsOf(conditions);
    }

    /// <summary>Leaves every cell as if its ground had always been as it is now: the moisture it feels is that of the
    /// ground, its cover is its target and it has no dry grass (rule 27).</summary>
    /// <param name="moisture">Asked as in <see cref="Run"/>.</param>
    public void Start(ICellMoisture moisture, IPartitionRunner runner)
    {
        ArgumentNullException.ThrowIfNull(moisture);
        ArgumentNullException.ThrowIfNull(runner);

        _soil.Refresh(runner);
        runner.Run(_layer.Shape.ChunksZ, row =>
        {
            var across = _layer.Shape.ChunksX;
            for (var chunk = row * across; chunk < (row + 1) * across; chunk++)
            {
                StartChunk(new TerrainChunk(chunk), moisture);
            }
        });
    }

    /// <summary>Moves every cell towards the cover that its place allows today.</summary>
    /// <param name="elapsedNaturalDays">Of the step, which on the first day are fewer, but never none.</param>
    /// <param name="moisture">Asked from several threads at once: its answers must not change anything in it, not even
    /// a cache filled at the first question.</param>
    public void Run(double elapsedNaturalDays, ICellMoisture moisture, IPartitionRunner runner)
    {
        ArgumentNullException.ThrowIfNull(moisture);
        ArgumentNullException.ThrowIfNull(runner);
        if (!(elapsedNaturalDays > 0 && double.IsFinite(elapsedNaturalDays)))
        {
            throw new ArgumentOutOfRangeException(
                nameof(elapsedNaturalDays), elapsedNaturalDays, "A step takes some time.");
        }

        FillMoves(HerbDecay.Over(elapsedNaturalDays, _herb));
        _soil.Refresh(runner);

        // One partition per row of chunks: the count comes from the map, never from the threads, and each one writes
        // only its own cells. What goes to the soil waits until its round has ended, so that it always goes by cell.
        var day = new Day(moisture, EffectiveMoisture.CatchUp(elapsedNaturalDays, _herb.MoistureMemoryDays));
        for (var first = 0; first < _layer.Shape.ChunksZ; first += RowsPerRound)
        {
            var firstRow = first;
            var rows = Math.Min(RowsPerRound, _layer.Shape.ChunksZ - firstRow);
            runner.Run(rows, row => _surplusCount[row] = RunRowOfChunks(firstRow + row, ref _surplus[row], day));
            GiveSurplus(rows);
        }
    }

    /// <summary>Takes away at once the grass, green and dry, of the cells that a work has changed.</summary>
    /// <remarks>Its cost is that of the cells it is given, not that of the map.</remarks>
    public void Clear(IEnumerable<CellIndex> cells)
    {
        ArgumentNullException.ThrowIfNull(cells);

        foreach (var cell in cells)
        {
            var units = _layer.Clear(cell);
            if (units > 0)
            {
                _organicMatter.Add(cell, units);
            }
        }
    }

    private static void ThrowIfNotOfTheGround(
        HerbaceousLayer layer, HerbaceousConditions conditions, FreeSoilMap soil)
    {
        if (layer.Shape != soil.Shape)
        {
            throw new ArgumentException($"The grass is of {layer.Shape} and the ground of {soil.Shape}.", nameof(layer));
        }

        var fertilities = conditions.FertilityBySubstrate.Count;
        if (fertilities != soil.SubstrateCount)
        {
            throw new ArgumentException(
                $"There are {fertilities} fertilities for {soil.SubstrateCount} substrates.", nameof(conditions));
        }
    }

    // No canopies nor footbridges yet, so nothing shades the grass.
    private static ushort[] GoalsOf(HerbaceousConditions conditions)
    {
        var goals = new ushort[(conditions.FertilityBySubstrate.Count + 1) * Moistures];
        for (var at = Moistures; at < goals.Length; at++)
        {
            var site = new HerbSite(
                IsFree: true,
                HerbaceousLayer.MoisturePct(at % Moistures),
                conditions.FertilityBySubstrate[(at / Moistures) - 1],
                CanopyCover: 0,
                DeckShade: 0);
            goals[at] = (ushort)Math.Round(
                HerbaceousGrowth.Target(site, conditions.Herb) * HerbaceousLayer.FullCover);
        }

        return goals;
    }

    // Hot loop too, as that of a day.
    private void StartChunk(TerrainChunk chunk, ICellMoisture moisture)
    {
        // The whole way to the moisture of the ground at once.
        const double WholeWay = 1;
        var side = _layer.Shape.ChunkSideCells;
        var ground = _soil.GroundOf(chunk);
        var first = ChunkCells.FirstOf(_layer.Shape, chunk);
        for (var row = 0; row < side; row++)
        {
            var start = first + (row * _layer.Shape.WidthCells);
            for (var column = 0; column < side; column++)
            {
                var cell = new CellIndex(start + column);
                var felt = _layer.FollowMoisture(cell, moisture.PercentAt(cell), WholeWay);
                var soil = _soil.SoilAt(cell, ground, (row * side) + column);
                _layer.Clear(cell);
                _layer.Grow(cell, GoalOf(soil, felt));
            }
        }
    }

    private int GoalOf(int soil, int felt) => _goals[((soil + 1) * Moistures) + felt];

    // What a cover moves only depends on how far its goal is, so going up starts at 0 and going down ends there.
    private void FillMoves(in HerbDecay decay)
    {
        const int Full = HerbaceousLayer.FullCover;
        for (var lacking = -Full; lacking <= Full; lacking++)
        {
            var (from, goal) = (Math.Max(0, -lacking), Math.Max(0, lacking));
            var next = HerbaceousGrowth.Next((double)from / Full, (double)goal / Full, decay, _herb).Cover * Full;
            _moves[lacking + Full] = (short)(HerbaceousLayer.Rounded(from, next, goal) - from);
        }
    }

    private void GiveSurplus(int rows)
    {
        for (var row = 0; row < rows; row++)
        {
            foreach (var (cell, units) in _surplus[row].AsSpan(0, _surplusCount[row]))
            {
                _organicMatter.Add(cell, units);
            }
        }
    }

    // By rows of cells and not chunk by chunk, so that the surplus comes out by growing cell (ADR-0008).
    // The count is a local one: with one list per row, the threads wrote side by side in memory and eight took as long
    // as one.
    /// <returns>How many cells have a surplus.</returns>
    private int RunRowOfChunks(int chunkRow, ref (CellIndex Cell, int Units)[] surplus, in Day day)
    {
        var count = 0;
        var shape = _layer.Shape;
        var firstChunk = chunkRow * shape.ChunksX;
        for (var row = 0; row < shape.ChunkSideCells; row++)
        {
            for (var chunk = firstChunk; chunk < firstChunk + shape.ChunksX; chunk++)
            {
                RunRowOfCells(new TerrainChunk(chunk), row, ref surplus, ref count, day);
            }
        }

        return count;
    }

    // Hot loop: one lookup per question, and nothing worked out that is the same for many cells.
    private void RunRowOfCells(
        TerrainChunk chunk, int row, ref (CellIndex Cell, int Units)[] surplus, ref int count, in Day day)
    {
        var side = _layer.Shape.ChunkSideCells;
        var ground = _soil.GroundOf(chunk);
        var start = ChunkCells.FirstOf(_layer.Shape, chunk) + (row * _layer.Shape.WidthCells);
        for (var column = 0; column < side; column++)
        {
            var cell = new CellIndex(start + column);
            var felt = _layer.FollowMoisture(cell, day.Moisture.PercentAt(cell), day.CatchUp);
            var soil = _soil.SoilAt(cell, ground, (row * side) + column);
            var units = MoveCover(cell, GoalOf(soil, felt));
            if (units > 0)
            {
                if (count == surplus.Length)
                {
                    Array.Resize(ref surplus, Math.Max(side * side, 2 * count));
                }

                surplus[count++] = (cell, units);
            }
        }
    }

    /// <returns>The units that no longer fit in the dry biomass of the cell.</returns>
    private int MoveCover(CellIndex cell, int goal)
    {
        var move = _moves[goal - _layer.CoverAt(cell) + HerbaceousLayer.FullCover];
        if (move < 0)
        {
            return _layer.Wither(cell, -move);
        }

        _layer.Grow(cell, move);

        return 0;
    }

    private readonly record struct Day(ICellMoisture Moisture, double CatchUp);
}
