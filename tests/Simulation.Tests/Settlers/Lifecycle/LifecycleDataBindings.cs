using TheGrass.Content;
using TheGrass.Simulation.Content;

namespace TheGrass.Simulation.Tests.Settlers.Lifecycle;

/// <summary>
/// Stand-in bindings for the data files of the life cycle: they load them and have them validated against
/// their schemas, nothing more. Story 003 types them.
/// </summary>
internal static class LifecycleDataBindings
{
    internal const string Name = "lifecycle";

    internal const string DataPath = "settlers/lifecycle/lifecycle.jsonc";

    internal static ParameterBinding Lifecycle =>
        ParameterBinding.Of(Name, DataPath, new SchemaMigrations(1), (root, _) => new ValidatedFile(root.Value.ToJsonString()));

    internal const string NamesName = "lifecycle_names";

    internal const string NamesDataPath = "settlers/lifecycle/names.jsonc";

    internal static ParameterBinding Names =>
        ParameterBinding.Of(NamesName, NamesDataPath, new SchemaMigrations(1), (root, _) => new ValidatedFile(root.Value.ToJsonString()));

    /// <summary>The file as it was validated; its text is what the content hash sees.</summary>
    private sealed record ValidatedFile(string Json) : IContentRecord
    {
        public void WriteCanonical(ContentHashWriter writer) => writer.WriteText(Json);
    }
}
