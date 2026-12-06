using System;
using System.Collections.Generic;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>The sheets of all settlers, living and dead.</summary>
public sealed class SettlerTable : IHashableState
{
    public string SystemId => throw new NotImplementedException();

    public int Count => throw new NotImplementedException();

    public int AliveCount => throw new NotImplementedException();

    public SettlerId Add(NewSettler settler) => throw new NotImplementedException();

    public bool TryGet(SettlerId id, out SettlerRecord record) => throw new NotImplementedException();

    public SettlerRecord Get(SettlerId id) => throw new NotImplementedException();

    public bool IsAlive(SettlerId id) => throw new NotImplementedException();

    public void SetPartner(SettlerId id, SettlerId partner) => throw new NotImplementedException();

    public void MarkDeceased(SettlerId id, Death death) => throw new NotImplementedException();

    public IReadOnlyList<SettlerId> ChildrenOf(SettlerId parent) => throw new NotImplementedException();

    public void WriteState(ICanonicalWriter writer) => throw new NotImplementedException();
}
