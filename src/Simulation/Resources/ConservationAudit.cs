using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Content;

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

/// <summary>
/// Checks F4 and the ranges of F3 by resource and variant, at the end of a phase. It has to watch the game from its
/// first step, as it counts entries and exits itself. It only reports: nothing is corrected to make it balance.
/// </summary>
public sealed class ConservationAudit(IContentTable<ResourceDefinition> resources) : IResourceAudit
{
    // Entries less exits; in variant order, so that violations come out the same every time.
    private readonly SortedDictionary<LotVariant, Int128> _net = [];

    public void Entered(LotVariant variant, long quantity) => Add(_net, variant, quantity);

    public void Left(LotVariant variant, long quantity) => Add(_net, variant, -(Int128)quantity);

    public IReadOnlyList<ConservationViolation> Check(ResourceSites sites)
    {
        ArgumentNullException.ThrowIfNull(sites);
        var contents = sites.Copy();
        return [.. Unbalanced(contents), .. OverSetAside(contents), .. OutOfRange(sites.Stock)];
    }

    private IEnumerable<ConservationViolation> Unbalanced(ImmutableArray<SiteContents> sites)
    {
        var there = new SortedDictionary<LotVariant, Int128>();
        foreach (var lot in sites.SelectMany(site => site.Lots))
        {
            Add(there, lot.Variant, lot.Quantity);
        }

        return _net.Keys.Union(there.Keys)
            .Order()
            .Where(variant => _net.GetValueOrDefault(variant) != there.GetValueOrDefault(variant))
            .Select(variant => Violation(ConservationViolationKind.Balance, variant));
    }

    private IEnumerable<ConservationViolation> OverSetAside(ImmutableArray<SiteContents> sites) =>
        sites.SelectMany(site => site.Holds
            .Where(hold => hold.Total > site.Lots.Where(lot => lot.Variant == hold.Variant).Sum(lot => lot.Quantity))
            .Select(hold => Violation(ConservationViolationKind.OverSetAside, hold.Variant)));

    private IEnumerable<ConservationViolation> OutOfRange(StockIndex stock) =>
        stock.Variants
            .Where(totals => !IsInRange(totals))
            .Select(totals => Violation(ConservationViolationKind.StockRange, totals.Variant));

    private static bool IsInRange(VariantStock totals)
    {
        var free = totals.Stored - totals.Reserved - totals.Committed;
        return totals.Reservable >= 0 && totals.Reservable <= free && free <= totals.Stored;
    }

    private ConservationViolation Violation(ConservationViolationKind kind, LotVariant variant) =>
        new(kind, resources.TextIdOf(variant.ResourceId), variant);

    private static void Add(SortedDictionary<LotVariant, Int128> totals, LotVariant variant, Int128 quantity) =>
        totals[variant] = totals.GetValueOrDefault(variant) + quantity;
}
