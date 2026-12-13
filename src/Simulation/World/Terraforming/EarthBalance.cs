using System;
using System.Collections.Immutable;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>The earth and stone of an order or a batch (terraforming, F2).</summary>
/// <param name="SoilCut">The earth cut, by substrate and soil.</param>
/// <param name="Stone">The rock cut: it comes out as stone, which fills nothing.</param>
/// <param name="Fill">The earth to lay.</param>
public sealed record EarthBalance(ImmutableArray<MaterialVolume> SoilCut, Volume Stone, Volume Fill)
{
    /// <summary>The earth left over, which goes to a stockpile.</summary>
    public Volume Surplus => throw new NotImplementedException();

    /// <summary>The earth that has to be brought.</summary>
    public Volume Shortfall => throw new NotImplementedException();

    public static EarthBalance Of(ReadOnlySpan<SegmentVolumes> segments) => throw new NotImplementedException();
}
