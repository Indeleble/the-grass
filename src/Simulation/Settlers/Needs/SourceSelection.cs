using System;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>How much a service takes from the world.</summary>
public sealed record ServiceAmounts(NeedService Service, FuelBurning Fuel, FlowScale Scale);

/// <summary>
/// The source each settler goes to for a need: the one with the cheapest path, then the lowest id (necesidades,
/// rule 12).
/// </summary>
public sealed class SourceSelection(
    NeedsDefinition needs, ServiceAmounts amounts, INeedSources sources, INeedReservations stock)
    : IReachableSources, IHashableState, IDeathEvents
{
    private readonly object[] _ports = [needs, amounts, sources, stock];

    public string SystemId => "settlers.needs.sources";

    public bool HasReachableSource(SettlerId settler, int needId) => throw new NotImplementedException();

    public bool Claim(in SourceClaim claim) => throw new NotImplementedException();

    public bool CanServe(SettlerId settler, int needId) => throw new NotImplementedException();

    public BurnSite SiteOf(SettlerId settler, int needId) => throw new NotImplementedException();

    public void Abandon(SettlerId settler) => throw new NotImplementedException();

    public PlacedSource? PlaceOf(SettlerId settler) => throw new NotImplementedException();

    /// <summary>Once per step, after every settler has decided.</summary>
    public void SendReservations() => throw new NotImplementedException();

    public void SettlerDied(SettlerId settler) => throw new NotImplementedException();

    public void WriteState(ICanonicalWriter writer) => throw new NotImplementedException();
}
