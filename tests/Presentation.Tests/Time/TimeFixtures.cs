using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Presentation.Time;

namespace TheGrass.Presentation.Tests.Time;

/// <summary>The values the specification proposes (partida/tiempo, parameters), for the tests of this folder.</summary>
internal static class TimeFixtures
{
    public const int StepSeconds = 60;

    public const string ProposedSlots =
        "22:00-6:00:0.06 6:00-7:30:1 7:30-12:00:0.6 12:00-13:30:1 13:30-17:00:0.6 17:00-22:00:1";

    public static TimeSettings Proposed() => new(
        DayRealSeconds: Number("600"),
        Slots: Slots(ProposedSlots),
        SlotMinRealSeconds: Number("1"),
        Speeds: Numbers("0.1 0.25 1 5 50"),
        MaxStepRealSeconds: Number("1"),
        AutoPauseByDefault: true,
        AutoPauseCooldownDays: 2,
        ResumeGuardMs: 500,
        GuardNoticeSeconds: Number("2"),
        RealSpeedWindowSeconds: Number("3"),
        RealSpeedShowFraction: Number("0.9"),
        RealSpeedHideFraction: Number("0.95"),
        BalanceToleranceFraction: Number("0.02"));

    public static Ratio Number(string text) => Ratio.ParseDecimal(text);

    public static IReadOnlyList<Ratio> Numbers(string list) => [.. list.Split(' ').Select(Number)];

    /// <summary>Slots written as 'start-end:weight' separated by spaces.</summary>
    public static IReadOnlyList<DaySlot> Slots(string list) =>
        [.. list.Split(' ').Select(slot =>
        {
            var dash = slot.IndexOf('-', StringComparison.Ordinal);
            var colon = slot.LastIndexOf(':');
            return new DaySlot(SecondOfDay(slot[..dash]), SecondOfDay(slot[(dash + 1)..colon]), Number(slot[(colon + 1)..]));
        })];

    // 24:00 is the 00:00 of the next day.
    public static int SecondOfDay(string time)
    {
        var parts = time.Split(':');
        var minutes = (int.Parse(parts[0], CultureInfo.InvariantCulture) * 60) + int.Parse(parts[1], CultureInfo.InvariantCulture);
        return minutes * 60 % 86_400;
    }
}
