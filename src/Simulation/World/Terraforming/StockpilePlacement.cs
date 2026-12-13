using System;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>Where a stockpile may be, and which one is nearest.</summary>
public sealed class StockpilePlacement(
    ITerrainReader terrain, IStockpileObstacles obstacles, WorkOrders orders, Stockpiles stockpiles)
{
    public override string ToString() =>
        throw new NotImplementedException($"{terrain}{obstacles}{orders}{stockpiles}");
}
