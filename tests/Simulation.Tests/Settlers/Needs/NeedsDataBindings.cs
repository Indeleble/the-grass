using TheGrass.Content;

namespace TheGrass.Simulation.Tests.Settlers.Needs;

/// <summary>The bindings of the needs data as the tests that load all of data/ register them.</summary>
internal static class NeedsDataBindings
{
    internal static ParameterBinding Needs => NeedsDefinitionValidator.Needs;

    internal static ParameterBinding Schedule => NeedsDefinitionValidator.Schedule;
}
