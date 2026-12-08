using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Settlers.Lifecycle;

public sealed class ConceptionRoll(KeyedRandom random, RollPurposeRegistry purposes)
{
    public const string PurposeId = "lifecycle.conception";

    public bool Conceives(SettlerId mother, long day, Ratio chance) =>
        throw new NotImplementedException($"{random} {purposes}");
}

public sealed class ConceptionStep(
    SettlerTable settlers,
    PregnancyTable pregnancies,
    Calendar calendar,
    LifecycleDefinition definition,
    ConceptionConditions conditions,
    ConceptionRoll roll)
{
    public void Run(long completedSteps, IReadOnlyList<SettlerId> drawnToDie) =>
        throw new NotImplementedException($"{settlers} {pregnancies} {calendar} {definition} {conditions} {roll}");
}
