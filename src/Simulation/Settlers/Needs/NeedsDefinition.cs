using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>What a need is: a level that wears and is served, or a condition that is had or not.</summary>
public enum NeedKind
{
    Level,
    Condition,
}

/// <summary>Where a need with a level is served from.</summary>
public enum NeedSourceKind
{
    None,
    Water,
    ResourceTag,
    Activity,
}

/// <summary>What a slot of the schedule makes the settler do.</summary>
public enum SlotActivity
{
    Sleep,
    Service,
    Work,
    Free,
}

/// <param name="Kind">What serves the need.</param>
/// <param name="Name">The tag of the resource or the activity; empty for water and for a condition.</param>
public sealed record NeedSource(NeedSourceKind Kind, string Name);

/// <summary>One need, typed from <c>needs.jsonc</c>. A condition has no level, so only its identity is set.</summary>
public sealed record NeedDefinition(
    int Id,
    string TextId,
    NeedKind Kind,
    Ratio WearPerHour,
    Ratio ServiceThreshold,
    Ratio UrgentThreshold,
    Ratio ShortageThreshold,
    Ratio ShortageFactor,
    Ratio? LethalExhaustedHours,
    NeedSource Source,
    Ratio ServiceDurationHours);

/// <summary>The needs and the parameters of the schedule that are not slots, typed from <c>needs.jsonc</c>.</summary>
/// <remarks>It is only obtained from the content loader, which validates it. The needs keep their order of declaration.</remarks>
public sealed record NeedsDefinition(
    IReadOnlyList<NeedDefinition> Needs,
    Ratio InitialLevel,
    Ratio RestRecoveryPerHour,
    Ratio WorkdayMaxHours,
    int WorkdayDefaultStartSecond,
    int WorkdayDefaultEndSecond,
    Ratio MealFractionBeforeBreak) : IContentRecord
{
    public void WriteCanonical(ContentHashWriter writer) => throw new NotImplementedException();
}

/// <summary>A slot of the default schedule; the times are exact seconds of the world day.</summary>
public sealed record ScheduleSlot(
    string TextId, int StartSecond, int EndSecond, SlotActivity Activity, IReadOnlyList<string> Covers);

/// <summary>The default schedule of the colony, typed from <c>schedule.jsonc</c>.</summary>
public sealed record ScheduleDefinition(IReadOnlyList<ScheduleSlot> Slots) : IContentRecord
{
    public void WriteCanonical(ContentHashWriter writer) => throw new NotImplementedException();
}
