using System;
using System.Collections.Generic;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Content;

/// <summary>How the life cycle of settlers is loaded from data/: its parameters and its lists of names.</summary>
public static class LifecycleBinding
{
    /// <summary>The name of the parameters in the content set, and of their only entry.</summary>
    public const string Name = "lifecycle";

    /// <summary>The data file of the parameters, relative to the content folder.</summary>
    public const string DataPath = "settlers/lifecycle/lifecycle.jsonc";

    /// <summary>The name of the lists of names in the content set, and of their only entry.</summary>
    public const string NamesName = "lifecycle_names";

    /// <summary>The data file of the names, relative to the content folder.</summary>
    public const string NamesDataPath = "settlers/lifecycle/names.jsonc";

    /// <summary>The names of the three lists.</summary>
    public static ParameterBinding Names => throw new NotImplementedException();

    /// <param name="vegetationSpecies">
    /// The text ids of the tree species that exist. Vegetation has no catalogue in data/ yet (story 018 of the
    /// life cycle): without it, the funerary species are not checked.
    /// </param>
    /// <returns>The parameters, with the rules between their values that the schema cannot write.</returns>
    public static ParameterBinding Parameters(IReadOnlyCollection<string>? vegetationSpecies = null) =>
        throw new NotImplementedException();
}
