using System.Collections.Generic;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Resources;

namespace TheGrass.Simulation.Tests.Resources;

/// <summary>Keeps no account and never finds anything wrong.</summary>
internal sealed class NoAudit : IResourceAudit
{
    public void Entered(LotVariant variant, long quantity)
    {
    }

    public void Left(LotVariant variant, long quantity)
    {
    }

    public void Restart(IEnumerable<Lot> held)
    {
    }

    public IReadOnlyList<ConservationViolation> Check(ResourceSites sites) => [];
}

/// <summary>A real account that is not told of one unit of the first entry, as if the game had lost it.</summary>
internal sealed class LosingAudit(IContentTable<ResourceDefinition> resources) : IResourceAudit
{
    private readonly ConservationAudit _account = new(resources);
    private bool _lost;

    /// <summary>The variant whose entry it was not told in full.</summary>
    public LotVariant? Lost { get; private set; }

    public void Entered(LotVariant variant, long quantity)
    {
        if (!_lost)
        {
            _lost = true;
            Lost = variant;
            quantity--;
        }

        _account.Entered(variant, quantity);
    }

    public void Left(LotVariant variant, long quantity) => _account.Left(variant, quantity);

    public void Restart(IEnumerable<Lot> held) => _account.Restart(held);

    public IReadOnlyList<ConservationViolation> Check(ResourceSites sites) => _account.Check(sites);
}
