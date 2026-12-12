using System;
using System.Collections.Generic;

namespace TheGrass.Content;

/// <summary>How the terraforming parameters are loaded from data/.</summary>
public static class TerraformingBinding
{
    /// <summary>The name of the parameters in the content set, and of their only entry.</summary>
    public const string Name = "terraforming";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "world/terraforming/terraforming.jsonc";

    public static ParameterBinding Parameters => throw new NotImplementedException();
}

/// <summary>The restrictions of the terraforming parameters that their schema cannot write (CA-35).</summary>
public sealed class TerraformingRules : ICrossValidator
{
    public string Id => "terraforming.restrictions";

    public IReadOnlyList<string> Reads => [TerraformingBinding.Name, SubstrateBinding.Name];

    public IReadOnlyList<string> RunsAfter => [];

    public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables) =>
        throw new NotImplementedException();
}
