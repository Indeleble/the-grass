using System;

namespace TheGrass.Content;

/// <summary>How the generation parameters of the map are loaded from data/.</summary>
public static class MapGenerationBinding
{
    /// <summary>The name of the parameters in the content set, and of their only entry.</summary>
    public const string Name = "map_generation";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "world/map_generation/map_generation.jsonc";

    public static ParameterBinding Parameters => throw new NotImplementedException();
}
