using System.Collections.Generic;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>The settlers one settler may pair with (ciclo-de-vida, rule 13). It changes nothing.</summary>
public sealed class PartnerCandidates(SettlerTable settlers, PairRules rules)
{
    /// <summary>Diagnostic, not state: it lets the cost be checked without a clock.</summary>
    internal int SheetsWalkedByLastCollect { get; private set; }

    /// <summary>
    /// Replaces the content of <paramref name="candidates"/> with the candidates of <paramref name="seeker"/>,
    /// in id order. The seeker is taken to be available.
    /// </summary>
    /// <remarks>
    /// One pass over the living sheets, so it is meant for a draw that has come out and not for every
    /// settler.
    /// </remarks>
    public void CollectFor(SettlerId seeker, Ratio counter, List<SettlerId> candidates)
    {
        candidates.Clear();
        var seekerRecord = settlers.Get(seeker);
        SheetsWalkedByLastCollect = 0;

        foreach (var id in settlers.LivingIds)
        {
            var other = settlers.Get(id);
            SheetsWalkedByLastCollect++;
            if (other.Id != seeker && IsAvailable(other, counter) && CanPair(seekerRecord, other))
            {
                candidates.Add(other.Id);
            }
        }
    }

    private bool IsAvailable(in SettlerRecord settler, Ratio counter) =>
        settler.State == LifecycleState.Alive
        && SettlerAge.YearsAt(counter, settler.BirthCounter) >= rules.MinAgeYears
        && IsFreeToPair(settler.Partner, counter);

    // The link to a deceased partner stays on the sheet: the mourning is counted from that death (rule 14).
    private bool IsFreeToPair(SettlerId partner, Ratio counter)
    {
        if (partner == default)
        {
            return true;
        }

        var record = settlers.Get(partner);
        return record.State == LifecycleState.Deceased
            && SettlerAge.YearsAt(counter, record.Death.Counter) >= rules.WidowhoodWaitYears;
    }

    private bool CanPair(in SettlerRecord seeker, in SettlerRecord other) =>
        OrientationCompatibility.AreCompatible(seeker.Sex, seeker.Orientation, other.Sex, other.Orientation)
        && IsWithinAgeGap(seeker.BirthCounter, other.BirthCounter)
        && !KinshipCheck.ForbidsPairing(settlers, seeker, other);

    // The age gap is the time between the two births, so it does not move with the counter.
    private bool IsWithinAgeGap(Ratio first, Ratio second)
    {
        var gap = first < second ? SettlerAge.YearsAt(second, first) : SettlerAge.YearsAt(first, second);
        return gap <= rules.MaxAgeGapYears;
    }
}
