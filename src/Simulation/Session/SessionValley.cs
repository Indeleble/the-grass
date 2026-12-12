using System;
using System.Threading;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Session;

/// <param name="Content">The content of the base game and of the data mods.</param>
/// <param name="SeedText">The normalised seed.</param>
/// <param name="Purposes">The registry of the game, as the root validates it.</param>
public sealed record ValleyRequest(ContentSet Content, string SeedText, int MapSizeM, RollPurposeRegistry Purposes);

/// <summary>The valley of a seed, as the root takes it (ADR-0029 D15).</summary>
public sealed record SessionValley(InitialTerrain Terrain, GeneratedMap Map)
{
    public static SessionValley Generate(
        ValleyRequest request, IProgress<MapGenerationProgress>? progress, CancellationToken cancellation) =>
        throw new NotImplementedException();
}
