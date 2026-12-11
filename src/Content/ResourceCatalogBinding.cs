using System;
using System.Collections.Generic;

namespace TheGrass.Content;

/// <summary>How the catalogue of resources is loaded from data/: its tags, its attributes and its resources.</summary>
public static class ResourceCatalogBinding
{
    /// <summary>The name of the table of resources, the one the state of resources is saved under.</summary>
    public const string Name = "resources";

    public const string TagsName = "resource_tags";

    public const string AttributesName = "resource_attributes";

    /// <summary>The data file of the three tables, relative to the content folder.</summary>
    public const string DataPath = "resources/resources.jsonc";

    public static IReadOnlyList<TableBinding> Tables => throw new NotImplementedException();
}
