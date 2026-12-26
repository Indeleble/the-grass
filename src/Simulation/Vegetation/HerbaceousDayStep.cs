using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using ChunkCells = TheGrass.Simulation.World.Terrain.ChunkCells;

namespace TheGrass.Simulation.Vegetation;

/// <summary>What the grass of a map lives on.</summary>
/// <param name="FertilityBySubstrate">In load order, as the columns of the terrain number the substrates. That of a
/// rock is never read.</param>
public sealed record HerbaceousConditions(
    FreeCells FreeCells, IReadOnlyList<double> FertilityBySubstrate, HerbParameters Herb);

/// <summary>The grass of the whole map, day after day (vegetation, rules 15, 21 and 24; F8).</summary>
public sealed class HerbaceousDayStep
{
    private const int Moistures = HerbaceousLayer.FullMoisture + 1;

    private readonly HerbaceousLayer _layer;
    private readonly FreeSoilMap _soil;
    private readonly HerbParameters _herb;
    private readonly IOrganicMatterInput _organicMatter;

    // The cover a cell tends to by its substrate and the moisture it feels, both in units of the layer. The first row
    // is that of a cell which is not free.
    private readonly ushort[] _goals;

    // Scratch of one run, not state: what a cover moves in the day by what it lacks to its goal, from -FullCover on.
    private readonly short[] _moves = new short[(2 * HerbaceousLayer.FullCover) + 1];

    /// <remarks>The formulas are worked out here and once a day, and the cells look them up: with one formula per
    /// cell, a map of 4 km took three times its budget.</remarks>
    public HerbaceousDayStep(HerbaceousLayer layer, HerbaceousConditions conditions, IOrganicMatterInput organicMatter)
    {
        ArgumentNullException.ThrowIfNull(layer);
        ArgumentNullException.ThrowIfNull(conditions);
        ArgumentNullException.ThrowIfNull(organicMatter);

        _layer = layer;
        _soil = conditions.FreeCells.OfWholeMap();
        _herb = conditions.Herb;
        _organicMatter = organicMatter;
        _goals = GoalsOf(conditions);
    }

    /// <summary>Moves every cell towards the cover that its place allows today.</summary>
    /// <param name="elapsedNaturalDays">Of the step, which on the first day are fewer.</param>
    public void Run(double elapsedNaturalDays, ICellMoisture moisture, IPartitionRunner runner)
    {
        ArgumentNullException.ThrowIfNull(moisture);
        ArgumentNullException.ThrowIfNull(runner);

        FillMoves(HerbDecay.Over(elapsedNaturalDays, _herb));
        _soil.Refresh(runner);

        // One partition per row of chunks: the count comes from the map, never from the threads, and each one writes
        // only its own cells. What goes to the soil waits until all have ended, so that its order is always the same.
        var day = new Day(
            moisture,
            EffectiveMoisture.CatchUp(elapsedNaturalDays, _herb.MoistureMemoryDays),
            new PartitionBuffers<(CellIndex Cell, int Units)>(_layer.Shape.ChunksZ));
        runner.Run(_layer.Shape.ChunksZ, row =>
        {
            for (var chunk = row * _layer.Shape.ChunksX; chunk < (row + 1) * _layer.Shape.ChunksX; chunk++)
            {
                RunChunk(new TerrainChunk(chunk), row, day);
            }
        });

        foreach (var (cell, units) in day.Surplus.Combine())
        {
            _organicMatter.Add(cell, units);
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

    // Hot loop: one lookup per question, and nothing worked out that is the same for many cells.
    private void RunChunk(TerrainChunk chunk, int partition, in Day day)
    {
        var shape = _layer.Shape;
        var ground = _soil.GroundOf(chunk);
        var first = ChunkCells.FirstOf(shape, chunk);
        var at = 0;
        for (var row = 0; row < shape.ChunkSideCells; row++)
        {
            var start = first + (row * shape.WidthCells);
            for (var index = start; index < start + shape.ChunkSideCells; index++)
            {
                var cell = new CellIndex(index);
                var felt = _layer.FollowMoisture(cell, day.Moisture.PercentAt(cell), day.CatchUp);
                var units = MoveCover(cell, _goals[((_soil.SoilAt(cell, ground, at++) + 1) * Moistures) + felt]);
                if (units > 0)
                {
                    day.Surplus.Add(partition, (cell, units));
                }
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

    /// <param name="Surplus">What does not fit in the dry biomass of its cell.</param>
    private readonly record struct Day(
        ICellMoisture Moisture, double CatchUp, PartitionBuffers<(CellIndex Cell, int Units)> Surplus);
}
