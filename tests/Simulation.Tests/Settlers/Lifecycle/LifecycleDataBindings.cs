using TheGrass.Content;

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
}
