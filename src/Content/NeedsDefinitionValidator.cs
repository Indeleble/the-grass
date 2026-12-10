using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Settlers.Needs;
using static TheGrass.Content.NeedsJson;

namespace TheGrass.Content;

/// <summary>How the needs and the default schedule are loaded from data/, and the rules between their values.</summary>
public static class NeedsDefinitionValidator
{
    /// <summary>The name of the needs in the content set, and of their only entry.</summary>
    public const string NeedsName = "needs";

    /// <summary>The data file of the needs, relative to the content folder.</summary>
    public const string NeedsDataPath = "settlers/needs/needs.jsonc";

    /// <summary>The name of the schedule in the content set, and of its only entry.</summary>
    public const string ScheduleName = "needs_schedule";

    /// <summary>The data file of the schedule, relative to the content folder.</summary>
    public const string ScheduleDataPath = "settlers/needs/schedule.jsonc";

    /// <summary>The needs and the parameters of the schedule that are not slots.</summary>
    public static ParameterBinding Needs =>
        ParameterBinding.Of(NeedsName, NeedsDataPath, new SchemaMigrations(1), NeedsTyping.Needs)
            .CheckedBy(new NeedsRules());

    /// <param name="timeBandLimitsSeconds">The limits of the day bands of world time, in seconds of the day.</param>
    /// <returns>The default schedule, checked against the needs and against those limits.</returns>
    public static ParameterBinding Schedule(IReadOnlyList<int> timeBandLimitsSeconds)
    {
        ArgumentNullException.ThrowIfNull(timeBandLimitsSeconds);
        return ParameterBinding.Of(ScheduleName, ScheduleDataPath, new SchemaMigrations(1), NeedsTyping.Schedule)
            .CheckedBy(new NeedsScheduleRules(timeBandLimitsSeconds));
    }

    /// <returns>The error of a configured workday of this many hours of work; null if it is accepted.</returns>
    public static ContentError? CheckWorkdayHours(NeedsDefinition needs, Ratio hours)
    {
        ArgumentNullException.ThrowIfNull(needs);
        return hours > Ratio.ParseDecimal("0") && hours <= needs.WorkdayMaxHours
            ? null
            : new ContentError(
                NeedsDataPath,
                null,
                WorkdayMax,
                $"a workday of {hours.Numerator / (decimal)hours.Denominator} h of work must be above 0 and at most '{WorkdayMax}'");
    }
}
