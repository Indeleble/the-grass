using System.Collections.Generic;
using TheGrass.Content;

namespace TheGrass.Simulation.Tests.Settlers.Needs;

/// <summary>The bindings of the needs data as the tests that load all of data/ register them.</summary>
internal static class NeedsDataBindings
{
    // The limits of the proposed day bands of world time: 06:00, 07:30, 12:00, 13:30, 17:00 and 22:00.
    internal static readonly IReadOnlyList<int> ProposedBandLimits = [21600, 27000, 43200, 48600, 61200, 79200];

    internal static ParameterBinding Needs => NeedsDefinitionValidator.Needs;

    internal static ParameterBinding Schedule => NeedsDefinitionValidator.Schedule(ProposedBandLimits);
}
