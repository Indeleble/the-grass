using System.Collections.Generic;

namespace TheGrass.Simulation.Resources;

/// <summary>
/// The account of what enters and leaves the game (F4), part of every mounted world (ADR-0029 D3). It is not state:
/// nothing of it is hashed or saved, so after a load it starts again from what the sites hold.
/// </summary>
public interface IResourceAudit
{
    void Entered(LotVariant variant, long quantity);

    void Left(LotVariant variant, long quantity);

    /// <summary>Forgets the account and opens it with <paramref name="held"/>, the lots of every site.</summary>
    void Restart(IEnumerable<Lot> held);

    /// <summary>What does not hold now; it corrects nothing.</summary>
    IReadOnlyList<ConservationViolation> Check(ResourceSites sites);
}
