using System;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Session;

public sealed class GridNearestFreeCell(GridShape shape) : INearestFreeCell
{
    public bool TryFind(long xMm, long zMm, Func<CellIndex, bool> isFree, out CellIndex cell) =>
        throw new NotImplementedException(shape.ToString());
}

public sealed class PublishedStockpileWater(WaterPublication water) : IStockpileWater
{
    public int DepthMm(CellIndex cell) => throw new NotImplementedException(water.ToString());
}

public sealed class AutomaticStockpileGround(IRoadFootprintReader roads, Stockpiles stockpiles)
    : IAutomaticStockpileGround
{
    public bool IsRoadOrWetPile(CellIndex cell) => throw new NotImplementedException($"{roads}{stockpiles}");
}
