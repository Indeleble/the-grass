using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace TheGrass.Simulation.Preview;

public enum PlanPartClass : byte
{
    Buildable = 0,
    Adjusted = 1,
    NotBuildable = 2,
}

public sealed class PlanReason
{
    public PlanReason(string code, params int[] parameters) => throw new NotImplementedException();

    public string Code => throw new NotImplementedException();

    public ImmutableArray<int> Parameters => throw new NotImplementedException();
}

public sealed class PlanPart
{
    internal PlanPart()
    {
    }

    public PlanPartClass Class => throw new NotImplementedException();

    public ImmutableArray<PlanReason> Reasons => throw new NotImplementedException();
}

public readonly record struct PlanCost(string ItemId, long Amount);

public sealed class PlanEvaluation
{
    public IReadOnlyList<PlanPart> Parts => throw new NotImplementedException();

    public IReadOnlyList<PlanReason> Notes => throw new NotImplementedException();

    public IReadOnlyList<PlanCost> Costs => throw new NotImplementedException();

    public void AddPart(PlanPartClass partClass, params PlanReason[] reasons) => throw new NotImplementedException();

    public void AddNote(PlanReason note) => throw new NotImplementedException();

    public void AddCost(string itemId, long amount) => throw new NotImplementedException();

    public PlanFingerprint Fingerprint() => throw new NotImplementedException();
}
