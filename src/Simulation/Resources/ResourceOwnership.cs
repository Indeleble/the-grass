using System;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.Resources;

/// <summary>The kinds of entry and exit of rule 6: the first four bring in, the rest take out.</summary>
public enum ResourceChangeKind : byte
{
    Extraction = 1,
    Production = 2,
    Initial = 3,
    Recovery = 4,
    Consumption = 5,
    Return = 6,
    Transformation = 7,
}

/// <summary>Which system owns each type of entry or exit, and of which kind that type is.</summary>
public sealed class ResourceOwnership
{
    public ResourceOwnership(StockFlowOwners owners) => ArgumentNullException.ThrowIfNull(owners);

    public void Declare(StockFlowId flow, ResourceChangeKind kind, string systemId, string? resourceTextId = null) =>
        throw new NotImplementedException();
}
