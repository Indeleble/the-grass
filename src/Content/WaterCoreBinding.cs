using System;
using TheGrass.Simulation.Content;

namespace TheGrass.Content;

/// <summary>The parameters of the water core that the simulation reads.</summary>
/// <param name="ChunkSideCells">Side of the square chunk that the water and the terrain grid share.</param>
public sealed record WaterCoreParameters(int ChunkSideCells) : IContentRecord
{
    public void WriteCanonical(ContentHashWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteInteger(ChunkSideCells);
    }
}

/// <summary>How the parameters of the water core are loaded from data/.</summary>
public static class WaterCoreBinding
{
    /// <summary>The name of the parameters in the content set, and of their only entry.</summary>
    public const string Name = "water_core";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "water/core/core.jsonc";

    private const string ChunkSide = "chunk_side_cells";

    public static ParameterBinding Parameters =>
        ParameterBinding.Of(Name, DataPath, new SchemaMigrations(1), (root, _) => new WaterCoreParameters(
            // The schema has fixed it; an integer may still be written as '16.0', which only decimal reads.
            (int)root.Value[ChunkSide]!.GetValue<decimal>()));
}
