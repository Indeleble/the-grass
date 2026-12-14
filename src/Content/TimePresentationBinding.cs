using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Content;

/// <summary>
/// The parameters of world time that only the presentation reads (partida/tiempo, «Parámetros»), each decimal exact
/// as written: their safe ranges are checked where they are used.
/// </summary>
public sealed record TimePresentation(
    Ratio DayRealSeconds,
    Ratio SlotMinRealSeconds,
    Ratio MaxStepRealSeconds,
    IReadOnlyList<Ratio> Speeds,
    bool AutoPauseByDefault,
    int AutoPauseCooldownDays,
    int ResumeGuardMs,
    Ratio GuardNoticeSeconds,
    Ratio RealSpeedWindowSeconds,
    Ratio RealSpeedShowFraction,
    Ratio RealSpeedHideFraction,
    Ratio BalanceToleranceFraction);

/// <summary>Everything the presentation needs to time the game, gathered from one load.</summary>
/// <param name="WorldStepSeconds">The world step of the simulation's parameters, which the bands must fall on.</param>
/// <param name="MaxStepsPerSecond">The most steps a real second may ask for, which the speeds must keep under.</param>
public sealed record TimeData(
    TimePresentation Presentation, IReadOnlyList<DayBand> Bands, int WorldStepSeconds, int MaxStepsPerSecond);

/// <summary>How the parameters of time of the presentation are loaded from data/.</summary>
public static class TimePresentationBinding
{
    /// <summary>The name of the table and of the list that holds its only entry.</summary>
    public const string Name = "time_presentation";

    /// <summary>The data file, relative to the content folder.</summary>
    public const string DataPath = "game/time/presentation.jsonc";

    /// <summary>The id of the only entry: a table, and not loose parameters, so that it stays out of the hash.</summary>
    public const string EntryId = "default";

    private const string Speeds = "speeds";

    /// <summary>Presentation data: it stays out of the content set and of its hash (ADR-0007, Decision 11).</summary>
    public static TableBinding Table =>
        TableBinding.Presentation(Name, DataPath, new SchemaMigrations(1), Typed);

    private static TimePresentation Typed(SourceEntry entry, ICollection<ContentError> errors)
    {
        Ratio Exact(string pointer)
        {
            if (!entry.Quantities.TryFactor($"{entry.EntryPointer}/{pointer}", out var value, out var error))
            {
                errors.Add(error);
            }

            return value;
        }

        var speedCount = entry.Value[Speeds]!.AsArray().Count;
        return new TimePresentation(
            Exact("day_real_s"),
            Exact("slot_min_real_s"),
            Exact("max_step_real_s"),
            [.. Enumerable.Range(0, speedCount).Select(index => Exact($"{Speeds}/{index}"))],
            entry.Value["auto_pause_by_default"]!.GetValue<bool>(),
            IntegerOf(entry.Value, "auto_pause_cooldown_days"),
            IntegerOf(entry.Value, "resume_guard_ms"),
            Exact("guard_notice_s"),
            Exact("real_speed_window_s"),
            Exact("real_speed_show_frac"),
            Exact("real_speed_hide_frac"),
            Exact("balance_tolerance_frac"));
    }

    // The schema has bounded it; an integer may still be written as '2.0', which only decimal reads.
    private static int IntegerOf(JsonObject values, string name) => (int)values[name]!.GetValue<decimal>();
}
