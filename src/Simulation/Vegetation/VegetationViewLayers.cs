using TheGrass.Simulation.Publication;

namespace TheGrass.Simulation.Vegetation;

/// <summary>The replicated layers of the grass. Those of the terrain are in <c>TerrainViewLayers</c>.</summary>
public static class VegetationViewLayers
{
    // The terrain takes 1, 2 and everything from 16 on, as the fills of its columns have no end.

    /// <summary>The green cover of each cell, a <see cref="byte"/> from 0 (bare) to 255 (whole).</summary>
    public static LayerId GrassGreen { get; } = new(8);

    /// <summary>The dry grass of each cell, a <see cref="byte"/>: 255 is as much as a whole cover, or more.</summary>
    public static LayerId GrassDry { get; } = new(9);
}
