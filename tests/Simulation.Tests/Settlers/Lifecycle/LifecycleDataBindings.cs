using System.IO;
using TheGrass.Content;
using TheGrass.Simulation.Tests.Content;

namespace TheGrass.Simulation.Tests.Settlers.Lifecycle;

/// <summary>The bindings of the life cycle data as the tests that load all of data/ register them.</summary>
internal static class LifecycleDataBindings
{
    internal const string Name = LifecycleBinding.Name;

    internal const string DataPath = LifecycleBinding.DataPath;

    internal const string NamesName = LifecycleBinding.NamesName;

    internal const string NamesDataPath = LifecycleBinding.NamesDataPath;

    internal static ParameterBinding Lifecycle => LifecycleBinding.Parameters();

    internal static ParameterBinding Names => LifecycleBinding.Names;

    /// <summary>The tables the parameters cite with «x-ref».</summary>
    internal static TableBinding[] CitedTables => [SubstrateBinding.Table, SpeciesBinding.Table];

    internal static void CopyCitedTables(string folder)
    {
        foreach (var path in new[] { SubstrateBinding.DataPath, SpeciesBinding.DataPath })
        {
            foreach (var relative in new[] { path, Path.ChangeExtension(path, ".schema.json") })
            {
                var target = Path.Combine(folder, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(Path.Combine(DataFolderTests.Find(), relative), target, overwrite: true);
            }
        }
    }
}
