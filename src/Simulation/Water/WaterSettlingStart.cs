using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>The ground the valley settles on: the bed of every cell and the cells meant for water.</summary>
/// <param name="Bed">The effective bed of every cell.</param>
/// <param name="Channel">The cells of the river channel.</param>
/// <param name="Pond">The cells of the start pond.</param>
/// <param name="Entries">The cells of the channel where the river comes in.</param>
/// <param name="Exits">The cells of the channel where it goes out of the map.</param>
internal sealed record SettlingValley(
    GridShape Shape,
    IReadOnlyList<Elevation> Bed,
    IReadOnlyList<CellIndex> Channel,
    IReadOnlyList<CellIndex> Pond,
    IReadOnlyList<CellIndex> Entries,
    IReadOnlyList<CellIndex> Exits);

/// <summary>The river the valley settles with (hydrology rule 16).</summary>
/// <param name="ManningN">Manning n of channel and floodplain while settling, in s/m^(1/3).</param>
/// <param name="VisibleMinDepthM">The least depth that is seen as water.</param>
internal sealed record SettlingRiver(Ratio InflowM3PerS, Ratio ManningN, double VisibleMinDepthM);

/// <summary>The water the settlement starts from, without running the solver (ADR-0001 D12).</summary>
internal static class WaterSettlingStart
{
    public static WaterState Build(SettlingValley valley, SettlingRiver river) => throw new NotImplementedException();
}
