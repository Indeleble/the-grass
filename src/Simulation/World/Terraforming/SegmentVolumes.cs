using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>What a set of cells has to give and to take (terraforming, F1).</summary>
/// <param name="Soil">The earth to cut, by substrate and soil.</param>
/// <param name="Rock">The rock to cut.</param>
/// <param name="Fill">The earth to lay.</param>
public sealed record SegmentVolumes(ImmutableArray<MaterialVolume> Soil, Volume Rock, Volume Fill)
{
    /// <param name="substrates">The catalogue, in the order the substrate numbers of the grid point into.
    /// </param>
    /// <param name="cells">The cells, each once, with the level each one is to end at.</param>
    public static SegmentVolumes Of(
        ITerrainReader terrain, IReadOnlyList<Substrate> substrates, ReadOnlySpan<TargetCell> cells) =>
        throw new NotImplementedException();
}
