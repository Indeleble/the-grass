using System;
using TheGrass.Content;

namespace TheGrass.Simulation.Tests.Settlers.Lifecycle;

/// <summary>
/// Stand-in bindings for the data files of the life cycle: they load them and have them validated against
/// their schemas, nothing more. Story 003 types them.
/// </summary>
internal static class LifecycleDataBindings
{
    internal const string Name = "lifecycle";

    internal const string DataPath = "settlers/lifecycle/lifecycle.jsonc";

    internal static ParameterBinding Lifecycle => throw new NotImplementedException();
}
