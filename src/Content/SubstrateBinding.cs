using System;

namespace TheGrass.Content;

/// <summary>How the catalogue of substrates is loaded from data/.</summary>
public static class SubstrateBinding
{
    /// <summary>The name of the table and of the list that holds its entries.</summary>
    public const string Name = "substrates";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "world/substrates/substrates.jsonc";

    public static TableBinding Table => throw new NotImplementedException();
}
