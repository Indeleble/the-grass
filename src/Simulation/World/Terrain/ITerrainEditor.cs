using System.Collections.Immutable;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>Write access to the column and the surface of the terrain (ADR-0008 D7 and D8).</summary>
public interface ITerrainEditor : IOwnerWriteAccess
{
    /// <summary>Says whether the whole edit can be applied, without changing anything.</summary>
    bool CanApply(in TerrainEdit edit, out ReasonCode reason);

    /// <summary>Applies an edit that <see cref="CanApply"/> has just accepted.</summary>
    /// <returns>What was taken out or laid, by substrate and then by soil.</returns>
    ImmutableArray<MaterialVolume> Apply(in TerrainEdit edit);
}
