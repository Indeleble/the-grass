using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>
/// Wear of the levels of needs per step (necesidades, F1): the level never goes below 0 and never rises.
/// Warmth wears with the cold of the day (story 003) and what a service gives back is story 006: here the
/// fixed wear of each need is all there is.
/// </summary>
/// <param name="needs">The needs, whose wear per hour is data.</param>
/// <param name="stages">Names the stage of an age; the end of childhood belongs to the life cycle.</param>
/// <param name="ages">Where the age of a settler is read.</param>
/// <param name="stepHours">The hours of a step of the world (dt_h), exact.</param>
public sealed class NeedsWear(
    NeedsDefinition needs, LifeStageResolver stages, ISettlerAgeSource ages, Ratio stepHours)
{
    private static readonly Ratio Zero = new(0, 1);

    /// <returns>The level after one step. A condition has no level, so it is returned as it came.</returns>
    public Ratio Worn(int needId, Ratio level, SettlerId settler, bool asleep)
    {
        var need = needs.Needs[needId];
        if (need.Kind != NeedKind.Level || (IsRecoveredBySleeping(need) && asleep))
        {
            return level;
        }

        var wearThisStep = RatioMath.Multiply(WearPerHour(need, settler), stepHours);
        var worn = RatioMath.Subtract(level, wearThisStep);
        return worn < Zero ? Zero : worn;
    }

    private static bool IsRecoveredBySleeping(NeedDefinition need) => need.Source.Kind == NeedSourceKind.Activity;

    private Ratio WearPerHour(NeedDefinition need, SettlerId settler) =>
        need.ScalesWithAge && IsChild(settler)
            ? RatioMath.Multiply(need.WearPerHour, needs.ChildConsumptionFactor)
            : need.WearPerHour;

    private bool IsChild(SettlerId settler) => stages.StageAt(ages.AgeYearsOf(settler)) == LifeStageId.Childhood;
}
