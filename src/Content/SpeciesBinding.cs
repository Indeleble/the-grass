using System;

namespace TheGrass.Content;

/// <summary>How the provisional list of species is loaded from data/.</summary>
public static class SpeciesBinding
{
    /// <summary>The name of the table and of the list that holds its entries.</summary>
    public const string Name = "species";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "ecology/vegetation/species.jsonc";

    public static TableBinding Table => throw new NotImplementedException();
}
