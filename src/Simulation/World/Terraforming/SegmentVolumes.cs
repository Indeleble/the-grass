using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>What a set of cells has to give and to take (terraforming, F1).</summary>
/// <param name="Soil">The earth to cut, by substrate and then soil.</param>
/// <param name="Rock">The rock to cut.</param>
/// <param name="Fill">The earth to lay.</param>
public sealed record SegmentVolumes(ImmutableArray<MaterialVolume> Soil, Volume Rock, Volume Fill)
{
    /// <param name="substrates">The catalogue, in the order the substrate numbers of the grid point into.
    /// </param>
    /// <param name="cells">The cells, each once, with the level each one is to end at.</param>
    public static SegmentVolumes Of(
        ITerrainReader terrain, IReadOnlyList<Substrate> substrates, ReadOnlySpan<TargetCell> cells)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        ArgumentNullException.ThrowIfNull(substrates);

        var cut = new MaterialTally();
        long fillUnits = 0;
        foreach (var (cell, target) in cells)
        {
            var rise = (long)target.Units - terrain.Surface(cell).Units;
            if (rise < 0)
            {
                Cut(terrain.Column(cell), terrain.Surface(cell).Units, target.Units, cut);
            }
            else
            {
                fillUnits += rise;
            }
        }

        var volumes = cut.ToVolumes();
        var rock = volumes.Where(material => substrates[material.Substrate].IsRock)
            .Aggregate(default(Volume), (sum, material) => sum + material.Volume);

        return new SegmentVolumes(
            [.. volumes.Where(material => !substrates[material.Substrate].IsRock)],
            rock,
            new Volume(checked(fillUnits * WorkOrderValidation.Cm3PerElevationUnit)));
    }

    // The strata of the column from the top down, in the order the editor digs them (F1).
    private static void Cut(StrataColumnView column, int surface, int target, MaterialTally tally)
    {
        var left = checked(surface - target);
        for (var depth = 0; depth < column.FillCount && left > 0; depth++)
        {
            var fill = column.FillFromTop(depth);
            var taken = Math.Min(left, fill.Thickness);
            tally.Add(fill.Substrate, fill.HasSoil, taken);
            left -= taken;
        }

        var fromTopLayer = Math.Min(left, column.TopLayerThickness);
        tally.Add(column.TopLayerSubstrate, hasSoil: true, fromTopLayer);
        tally.Add(column.BottomSubstrate, hasSoil: false, left - fromTopLayer);
    }
}
