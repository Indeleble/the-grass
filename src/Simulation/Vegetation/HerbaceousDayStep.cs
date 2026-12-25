using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Vegetation;

/// <summary>What the grass of a map lives on.</summary>
/// <param name="FertilityBySubstrate">In load order, as the columns of the terrain number the substrates. That of a
/// rock is never read.</param>
public sealed record HerbaceousConditions(
    FreeCells FreeCells, IReadOnlyList<double> FertilityBySubstrate, HerbParameters Herb);

/// <summary>The grass of the whole map, day after day (vegetation, rules 15, 21 and 24; F8).</summary>
public sealed class HerbaceousDayStep
{
    // Technical: enough bands for the threads to share evenly.
    private const int BandRows = 32;

    private readonly HerbaceousLayer _layer;
    private readonly FreeCells _freeCells;
    private readonly HerbParameters _herb;
    private readonly double[] _fertility;
    private readonly IOrganicMatterInput _organicMatter;

    // Scratch of one run, not state.
    private readonly BitArray _taken;

    public HerbaceousDayStep(HerbaceousLayer layer, HerbaceousConditions conditions, IOrganicMatterInput organicMatter)
    {
        ArgumentNullException.ThrowIfNull(layer);
        ArgumentNullException.ThrowIfNull(conditions);
        ArgumentNullException.ThrowIfNull(organicMatter);

        _layer = layer;
        _freeCells = conditions.FreeCells;
        _herb = conditions.Herb;
        _fertility = conditions.FertilityBySubstrate.ToArray();
        _organicMatter = organicMatter;
        _taken = new BitArray(layer.Shape.CellCount);
    }

    /// <summary>Moves every cell towards the cover that its place allows today.</summary>
    /// <param name="elapsedNaturalDays">Of the step, which on the first day are fewer.</param>
    public void Run(double elapsedNaturalDays, ICellMoisture moisture, IPartitionRunner runner)
    {
        ArgumentNullException.ThrowIfNull(moisture);
        ArgumentNullException.ThrowIfNull(runner);

        var day = new Day(
            moisture,
            EffectiveMoisture.CatchUp(elapsedNaturalDays, _herb.MoistureMemoryDays),
            HerbDecay.Over(elapsedNaturalDays, _herb));
        _freeCells.MarkStoresAndWorks(_taken);

        // The bands come from the map, never from the threads, and each one writes only its own cells. What goes to
        // the soil waits until all have ended, so that it is given in the order of the cells.
        var bandCells = BandRows * _layer.Shape.WidthCells;
        var bands = (_layer.Shape.CellCount + bandCells - 1) / bandCells;
        var surplus = new PartitionBuffers<(CellIndex Cell, int Units)>(bands);
        runner.Run(bands, band =>
        {
            var end = Math.Min((band + 1) * bandCells, _layer.Shape.CellCount);
            for (var index = band * bandCells; index < end; index++)
            {
                var cell = new CellIndex(index);
                var units = Move(cell, day);
                if (units > 0)
                {
                    surplus.Add(band, (cell, units));
                }
            }
        });

        foreach (var (cell, units) in surplus.Combine())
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

    /// <returns>The units that no longer fit in the dry biomass of the cell.</returns>
    private int Move(CellIndex cell, in Day day)
    {
        var ground = day.Moisture.PercentAt(cell);
        var felt = EffectiveMoisture.Next(_layer.EffectiveMoisturePctAt(cell), ground, day.CatchUp);
        _layer.MoveEffectiveMoisturePct(cell, felt, ground);

        var isFree = _freeCells.IsOpen(cell, out var substrate) && !_taken[cell.Value];
        // No canopies nor footbridges yet, so nothing shades the grass.
        var site = new HerbSite(
            isFree, _layer.EffectiveMoisturePctAt(cell), _fertility[substrate], CanopyCover: 0, DeckShade: 0);
        var goal = HerbaceousGrowth.Target(site, _herb);
        var cover = (double)_layer.CoverAt(cell) / HerbaceousLayer.FullCover;

        return _layer.MoveCover(cell, HerbaceousGrowth.Next(cover, goal, day.Decay, _herb).Cover, goal);
    }

    private readonly record struct Day(ICellMoisture Moisture, double CatchUp, HerbDecay Decay);
}
