using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>The earth and stone of an order or a batch (terraforming, F2).</summary>
/// <param name="SoilCut">The earth cut, by substrate and then soil.</param>
/// <param name="Stone">The rock cut: it comes out as stone, which fills nothing.</param>
/// <param name="Fill">The earth to lay.</param>
public sealed record EarthBalance(ImmutableArray<MaterialVolume> SoilCut, Volume Stone, Volume Fill)
{
    /// <summary>The earth left over, which goes to a stockpile.</summary>
    public Volume Surplus => Difference(TotalCut, Fill);

    /// <summary>The earth that has to be brought.</summary>
    public Volume Shortfall => Difference(Fill, TotalCut);

    private Volume TotalCut => Sum(SoilCut.Select(material => material.Volume));

    public static EarthBalance Of(ReadOnlySpan<SegmentVolumes> segments)
    {
        var soil = new SortedDictionary<(byte Substrate, bool HasSoil), Volume>();
        var stone = default(Volume);
        var fill = default(Volume);
        foreach (var segment in segments)
        {
            foreach (var (substrate, hasSoil, volume) in segment.Soil)
            {
                soil[(substrate, hasSoil)] = soil.GetValueOrDefault((substrate, hasSoil)) + volume;
            }

            stone += segment.Rock;
            fill += segment.Fill;
        }

        return new EarthBalance(
            [.. soil.Select(entry => new MaterialVolume(entry.Key.Substrate, entry.Key.HasSoil, entry.Value))],
            stone,
            fill);
    }

    private static Volume Sum(IEnumerable<Volume> volumes) =>
        volumes.Aggregate(default(Volume), (sum, volume) => sum + volume);

    private static Volume Difference(Volume from, Volume taken) => from > taken ? from - taken : default;
}
