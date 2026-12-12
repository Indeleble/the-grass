using System;

namespace TheGrass.Content;

/// <summary>How the parameters of hydrology are loaded from data/.</summary>
public static class HydrologyBinding
{
    /// <summary>The name of the parameters in the content set, and of their only entry.</summary>
    public const string Name = "hydrology";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "water/hydrology/hydrology.jsonc";

    public static ParameterBinding Parameters => throw new NotImplementedException();
}
