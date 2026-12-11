using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Resources;

/// <summary>Which of the invariants of resources does not hold.</summary>
public enum ConservationViolationKind
{
    /// <summary>Entries less exits is not what there is in the sites.</summary>
    Balance = 1,

    /// <summary>A storage or a load has set aside more than it holds.</summary>
    OverSetAside = 2,

    /// <summary>The totals of stock break 0 ≤ reservable ≤ free ≤ stored.</summary>
    StockRange = 3,
}

public readonly record struct ConservationViolation(
    ConservationViolationKind Kind, string Resource, LotVariant Variant);

/// <summary>Checks F4 and the ranges of F3 by resource and variant, at the end of a phase.</summary>
public sealed class ConservationAudit(TheGrass.Simulation.Content.IContentTable<ResourceDefinition> resources)
    : IResourceAudit
{
    public string NameOf(int resource) => resources.TextIdOf(resource);

    public void Entered(LotVariant variant, long quantity) => throw new NotImplementedException();

    public void Left(LotVariant variant, long quantity) => throw new NotImplementedException();

    public IReadOnlyList<ConservationViolation> Check(ResourceSites sites) => throw new NotImplementedException();
}
