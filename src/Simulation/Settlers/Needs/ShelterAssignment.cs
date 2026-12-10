using System;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>Who has a place in which dwelling (necesidades, rule 16).</summary>
public sealed class ShelterAssignment(IHousingPlaces housing) : IHashableState
{
    public static ProcessDescriptor Descriptor => throw new NotImplementedException();

    public string SystemId => "settlers.needs.shelter";

    public void Run(ReadOnlySpan<SettlerId> living) => throw new NotImplementedException(housing.ToString());

    public int DwellingOf(SettlerId settler) => throw new NotImplementedException();

    public bool HasPlace(SettlerId settler) => throw new NotImplementedException();

    public int CountShelterless(ReadOnlySpan<SettlerId> living) => throw new NotImplementedException();

    public void WriteState(ICanonicalWriter writer) => throw new NotImplementedException();
}
