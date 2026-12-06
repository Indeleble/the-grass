using System;
using TheGrass.Simulation.Randomness;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>The three traits fixed when a sheet is created.</summary>
public readonly record struct SettlerTraits(Sex Sex, Orientation Orientation, NameRef Name);

/// <summary>Rolls sex, orientation and name of a new settler by key (ciclo-de-vida, rules 12 and 12b).</summary>
public sealed class SettlerTraitsRoller
{
    public SettlerTraitsRoller(
        KeyedRandom random, LifecycleRollPurposes purposes, LifecycleDefinition definition, SettlerNames names) =>
        throw new NotImplementedException();

    public SettlerTraits Roll(SettlerId id) => throw new NotImplementedException();
}
