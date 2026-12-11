using System;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>
/// The valley as the terrain grid takes it (ADR-0009 D11; ADR-0008 D3): from here on the grid is the only owner
/// of heights and strata.
/// </summary>
internal static class TerrainHandOff
{
    public static InitialTerrain Of(ValleyContent content) =>
        throw new NotImplementedException(content.ToString());
}
