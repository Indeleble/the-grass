using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>Whether a settler can reach a source of a need; which one it is, is not decided here.</summary>
public interface IReachableSources
{
    bool HasReachableSource(SettlerId settler, int needId);
}

/// <summary>What the decision reads and writes outside itself.</summary>
public sealed record ServiceDecisionPorts(NeedService Service, ISettlerMovement Movement, IReachableSources Sources);

/// <summary>What other systems say of the day of a settler.</summary>
/// <param name="Schedule">The default schedule, or the one derived from the workday of its post.</param>
/// <param name="HasPost">Whether it has a post.</param>
/// <param name="PostIsIdle">A generic in leisure: it keeps the post but there is nothing to do there.</param>
public readonly record struct SettlerDay(DaySchedule Schedule, bool HasPost, bool PostIsIdle = false);

/// <summary>
/// Which need a settler attends to and where its activity takes it, decided every step with the levels at
/// the start of the step (necesidades, rules 10, 11 and 28).
/// </summary>
public sealed class ServiceDecision : IHashableState, IDeathEvents
{
    public ServiceDecision(
        NeedsDefinition needs, ScheduleDefinition schedule, ServiceDecisionPorts ports, int worldStepSeconds)
    {
        ArgumentNullException.ThrowIfNull(needs);
        ArgumentNullException.ThrowIfNull(schedule);
        ArgumentNullException.ThrowIfNull(ports);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(worldStepSeconds);
    }

    public string SystemId => "settlers.needs.activity";

    /// <summary>One step of a living settler; once per settler and step, in any order of settlers.</summary>
    /// <param name="settler">The settler.</param>
    /// <param name="secondOfDay">The second of the day at the start of the step.</param>
    /// <param name="day">Its schedule and post.</param>
    /// <param name="levels">The level of each need at the start of the step, by need id.</param>
    public SettlerActivity Run(SettlerId settler, int secondOfDay, in SettlerDay day, ReadOnlySpan<Ratio> levels) =>
        throw new NotImplementedException();

    public void SettlerDied(SettlerId settler) => throw new NotImplementedException();

    public void WriteState(ICanonicalWriter writer) => throw new NotImplementedException();
}
