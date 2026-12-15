using TheGrass.Simulation.Publication;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>The replicated layers of the terrain, which the view needs to build its mirror (ADR-0017 D2).</summary>
public static class TerrainViewLayers
{
    /// <summary>The surface of each cell, an <see cref="int"/> in units of <see cref="Elevation"/>.</summary>
    public static LayerId Relief { get; } = new(1);

    /// <summary>The load-time integer of the substrate in sight on each cell, a <see cref="byte"/>.</summary>
    public static LayerId Substrate { get; } = new(2);

    // Layers of the column of the chunks of the tool's region (TR-trazado-010): one per part of the column.
    private const int FirstColumnLayer = 16;
    private const int FirstFillLayer = 32;

    /// <summary>The substrate of the top layer of each cell, a <see cref="byte"/>.</summary>
    public static LayerId ColumnTopSubstrate { get; } = new(FirstColumnLayer);

    /// <summary>What is left of the top layer of each cell, an <see cref="int"/> in units of <see cref="Elevation"/>.</summary>
    public static LayerId ColumnTopThickness { get; } = new(FirstColumnLayer + 1);

    /// <summary>The substrate of the bottom layer of each cell, a <see cref="byte"/>.</summary>
    public static LayerId ColumnBottomSubstrate { get; } = new(FirstColumnLayer + 2);

    /// <summary>The top of the bottom layer of each cell, an <see cref="int"/> in units of <see cref="Elevation"/>.</summary>
    public static LayerId ColumnBottomTop { get; } = new(FirstColumnLayer + 3);

    /// <summary>The number of fills of the column of each cell, a <see cref="ushort"/>.</summary>
    public static LayerId ColumnFillCount { get; } = new(FirstColumnLayer + 4);

    /// <summary>The fill of each cell at a depth, where zero is the one on top, a <see cref="ColumnFill"/>.</summary>
    public static LayerId ColumnFillAt(int depth) => new(FirstFillLayer + depth);
}
