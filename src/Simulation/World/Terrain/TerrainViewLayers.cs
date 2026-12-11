using TheGrass.Simulation.Publication;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>The replicated layers of the terrain, which the view needs to build its mirror (ADR-0017 D2).</summary>
public static class TerrainViewLayers
{
    /// <summary>The surface of each cell, an <see cref="int"/> in units of <see cref="Elevation"/>.</summary>
    public static LayerId Relief { get; } = new(1);

    /// <summary>The load-time integer of the substrate in sight on each cell, a <see cref="byte"/>.</summary>
    public static LayerId Substrate { get; } = new(2);
}
