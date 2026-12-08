using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>A pregnancy under way: who the father is and the counter of natural days at which it ends.</summary>
public readonly record struct Pregnancy(SettlerId Father, Ratio DueCounter);

public sealed class PregnancyTable : IHashableState
{
    public string SystemId => throw new NotImplementedException();

    public bool IsPregnant(SettlerId mother) => throw new NotImplementedException();

    public bool TryGet(SettlerId mother, out Pregnancy pregnancy) => throw new NotImplementedException();

    public void Start(SettlerId mother, Pregnancy pregnancy) => throw new NotImplementedException();

    public bool TryGetLastBirth(SettlerId mother, out Ratio counter) => throw new NotImplementedException();

    public void RecordBirth(SettlerId mother, Ratio counter) => throw new NotImplementedException();

    public void WriteState(ICanonicalWriter writer) => throw new NotImplementedException();
}
