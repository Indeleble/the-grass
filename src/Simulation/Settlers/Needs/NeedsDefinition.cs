using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Settlers.Lifecycle;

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
    Ratio ServiceDurationHours,
    bool ScalesWithAge = false,
    Ratio PointsPerUnit = default,
    Ratio MaxUnitsPerService = default)
{
    internal void WriteCanonical(ContentHashWriter writer)
    {
        writer.WriteText(TextId);
        writer.WriteInteger((int)Kind);
        writer.WriteRatios(WearPerHour, ServiceThreshold, UrgentThreshold, ShortageThreshold, ShortageFactor, ServiceDurationHours);
        writer.WriteRatios(PointsPerUnit, MaxUnitsPerService);
        writer.WriteInteger(LethalExhaustedHours.HasValue ? 1 : 0);
        writer.WriteRatio(LethalExhaustedHours ?? default);
        writer.WriteInteger(ScalesWithAge ? 1 : 0);
        writer.WriteInteger((int)Source.Kind);
        writer.WriteText(Source.Name);
    }
}

/// <summary>A resource that covers warmth when burnt (necesidades, rule 15).</summary>
public sealed record FuelDefinition(string ResourceId, Ratio WarmthPointsPerUnit);

/// <summary>How fuel is burnt and what it leaves (necesidades, F2 and F5). Amounts are natural, in m³.</summary>
public sealed record FuelRules(
    Ratio MaxFuelPerBurn, Ratio AshPerFuelVolume, string AshResourceId, IReadOnlyList<FuelDefinition> Fuels)
{
    /// <summary>For a definition built without fuels, which burns nothing.</summary>
    public static FuelRules None { get; } = new(default, default, string.Empty, []);

    internal void WriteCanonical(ContentHashWriter writer)
    {
        writer.WriteRatios(MaxFuelPerBurn, AshPerFuelVolume);
        writer.WriteText(AshResourceId);
        writer.WriteInteger(Fuels.Count);
        foreach (var fuel in Fuels)
        {
            writer.WriteText(fuel.ResourceId);
            writer.WriteRatio(fuel.WarmthPointsPerUnit);
        }
    }
}

/// <summary>Whether an alert pauses the game or only informs.</summary>
public enum NeedAlertSeverity
{
    Informative,
    Critical,
}

public sealed record NeedAlertType(string TextId, NeedAlertSeverity Severity);

/// <summary>The alert types this system publishes (necesidades, rule 24).</summary>
public sealed record NeedAlertTypes(NeedAlertType Shortage, NeedAlertType OutOfStock)
{
    /// <summary>For a definition built without alert types.</summary>
    public static NeedAlertTypes None { get; } = new(
        new NeedAlertType(string.Empty, default), new NeedAlertType(string.Empty, default));

    internal void WriteCanonical(ContentHashWriter writer)
    {
        writer.WriteText(Shortage.TextId);
        writer.WriteInteger((int)Shortage.Severity);
        writer.WriteText(OutOfStock.TextId);
        writer.WriteInteger((int)OutOfStock.Severity);
    }
}

/// <summary>The needs and the parameters of the schedule that are not slots, typed from <c>needs.jsonc</c>.</summary>
/// <remarks>It is only obtained from the content loader, which validates it. The needs keep their order of declaration.</remarks>
public sealed record NeedsDefinition(
    IReadOnlyList<NeedDefinition> Needs,
    Ratio InitialLevel,
    Ratio RestRecoveryPerHour,
    Ratio WorkdayMaxHours,
    int WorkdayDefaultStartSecond,
    int WorkdayDefaultEndSecond,
    Ratio MealFractionBeforeBreak,
    Ratio ChildConsumptionFactor = default,
    Ratio ComfortTemperatureCelsius = default,
    Ratio WarmthWearPerDegreeHour = default,
    Ratio ShelterlessWarmthFactor = default,
    Ratio ShelterlessRestFactor = default) : IContentRecord
{
    public FuelRules Burning { get; init; } = FuelRules.None;

    public NeedAlertTypes AlertTypes { get; init; } = NeedAlertTypes.None;

    public void WriteCanonical(ContentHashWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteInteger(Needs.Count);
        foreach (var need in Needs)
        {
            need.WriteCanonical(writer);
        }

        writer.WriteRatios(
            InitialLevel, RestRecoveryPerHour, WorkdayMaxHours, MealFractionBeforeBreak, ChildConsumptionFactor,
            ComfortTemperatureCelsius, WarmthWearPerDegreeHour, ShelterlessWarmthFactor, ShelterlessRestFactor);
        writer.WriteInteger(WorkdayDefaultStartSecond);
        writer.WriteInteger(WorkdayDefaultEndSecond);
        Burning.WriteCanonical(writer);
        AlertTypes.WriteCanonical(writer);
    }
}

/// <summary>A slot of the default schedule; the times are exact seconds of the world day.</summary>
public sealed record ScheduleSlot(
    string TextId, int StartSecond, int EndSecond, SlotActivity Activity, IReadOnlyList<string> Covers);

/// <summary>The default schedule of the colony, typed from <c>schedule.jsonc</c>.</summary>
public sealed record ScheduleDefinition(IReadOnlyList<ScheduleSlot> Slots) : IContentRecord
{
    public void WriteCanonical(ContentHashWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteInteger(Slots.Count);
        foreach (var slot in Slots)
        {
            writer.WriteText(slot.TextId);
            writer.WriteInteger(slot.StartSecond);
            writer.WriteInteger(slot.EndSecond);
            writer.WriteInteger((int)slot.Activity);
            writer.WriteTexts(slot.Covers);
        }
    }
}
