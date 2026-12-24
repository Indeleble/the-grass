using System.Collections.Generic;
using TheGrass.Simulation.Vegetation;

namespace TheGrass.Content;

/// <summary>How the parameters of vegetation are loaded from data/.</summary>
public static class VegetationBinding
{
    /// <summary>The name of the parameters in the content set, and of their only entry.</summary>
    public const string Name = "vegetation";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "ecology/vegetation/vegetation.jsonc";

    public static ParameterBinding Parameters =>
        ParameterBinding.Of(Name, DataPath, new SchemaMigrations(1), Typed);

    private static VegetationParameters Typed(SourceEntry file, ICollection<ContentError> errors) =>
        throw new System.NotImplementedException();
}
