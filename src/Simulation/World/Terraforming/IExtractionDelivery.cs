using System.Collections.Immutable;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>Whoever takes the material an extraction brings out: mining, in place of a stockpile (ADR-0003 D8,
/// the narrow write interface of the other owner).</summary>
public interface IExtractionDelivery
{
    /// <summary>Whether the material of an extraction in this cell would be taken now.</summary>
    bool CanDeliver(CellIndex cell);

    /// <summary>Takes what <see cref="CanDeliver"/> has just accepted, by substrate and then by soil.</summary>
    void Deliver(CellIndex cell, ImmutableArray<MaterialVolume> volumes);
}
