using System;

namespace TheGrass.Simulation.Preview;

public readonly record struct PlanFingerprint
{
    public PlanFingerprint(ulong value) => throw new NotImplementedException();

    public ulong Value => throw new NotImplementedException();

    public bool IsValid => throw new NotImplementedException();

    public bool Matches(PlanFingerprint other) => throw new NotImplementedException();
}
