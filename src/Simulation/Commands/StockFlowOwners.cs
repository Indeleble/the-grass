using System;

namespace TheGrass.Simulation.Commands;

/// <summary>What the registry answers about one change of stock.</summary>
public enum StockFlowVerdict : byte
{
    MissingType = 0,
    Undeclared = 1,
    NotOwner = 2,
    Accepted = 3,
}

/// <summary>Which system owns each type of entry or exit of each resource.</summary>
public sealed class StockFlowOwners
{
    public StockFlowOwners(EmitterTable emitters, Func<string, int> resourceIdOf) =>
        throw new NotImplementedException();

    public void DeclareForEveryResource(StockFlowId flow, string systemId) => throw new NotImplementedException();

    public void Declare(StockFlowId flow, string resourceTextId, string systemId) =>
        throw new NotImplementedException();

    public void Close() => throw new NotImplementedException();

    public StockFlowVerdict Check(StockFlowId flow, int resourceId, CommandOrigin origin, EmitterId emitter) =>
        throw new NotImplementedException();
}
