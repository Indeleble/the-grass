using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>The water stockpiles ask about: the depth of the step, in millimetres.</summary>
public interface IStockpileWater
{
    int DepthMm(CellIndex cell);
}

/// <summary>What a stockpile cannot be placed on and terraforming does not own (rule 5).</summary>
public enum StockpileObstacle
{
    None,
    Building,

    /// <summary>A storage of logistics, which is not a stockpile.</summary>
    Storage,

    /// <summary>The deck of a footbridge passes over the cell.</summary>
    Footbridge,
}

/// <summary>Where the buildings, storages and footbridges are.</summary>
/// <remarks>The grass asks it cell by cell from several threads at once: its answers must not change anything in it,
/// not even a cache filled at the first question.</remarks>
public interface IStockpileObstacles
{
    StockpileObstacle At(CellIndex cell);
}

/// <summary>An amount to be carried from the site of a stockpile to another stockpile.</summary>
public readonly record struct StockpileHaul(SiteId From, StockpileId To, LotVariant Variant, long Quantity);

/// <summary>Whoever carries: it delivers with <see cref="StockpileReceiveCommand"/>.</summary>
public interface IStockpileHaulage
{
    void Haul(in StockpileHaul haul);
}
