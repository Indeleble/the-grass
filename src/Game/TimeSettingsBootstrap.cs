using System;
using System.Linq;
using TheGrass.Content;
using TheGrass.Presentation.Time;

namespace TheGrass.Game;

/// <summary>
/// Gathers the time data of the presentation and validates it at start-up, as the content is (bucle-y-hash 015).
/// No engine types: tests compile this file.
/// </summary>
public static class TimeSettingsBootstrap
{
    /// <exception cref="ContentLoadException">
    /// The time data is out of its safe ranges: every fault at once, each with its file and its parameter.
    /// </exception>
    public static TimeSettings Settings(LoadedContent loaded)
    {
        var time = BaseGameContent.Time(loaded);
        var settings = Of(time);
        var errors = TimeSettingsValidator.Validate(settings, time.WorldStepSeconds, time.MaxStepsPerSecond);
        return errors.Count == 0
            ? settings
            : throw new ContentLoadException([.. errors.Select(AsContentError)]);
    }

    private static TimeSettings Of(TimeData time)
    {
        var values = time.Presentation;
        return new TimeSettings(
            values.DayRealSeconds,
            [.. time.Bands.Select(band => new DaySlot(band.StartSecondOfDay, band.EndSecondOfDay, band.Weight))],
            values.SlotMinRealSeconds,
            values.Speeds,
            values.MaxStepRealSeconds,
            values.AutoPauseByDefault,
            values.AutoPauseCooldownDays,
            values.ResumeGuardMs,
            values.GuardNoticeSeconds,
            values.RealSpeedWindowSeconds,
            values.RealSpeedShowFraction,
            values.RealSpeedHideFraction,
            values.BalanceToleranceFraction);
    }

    // The validator receives typed values, so it names no line; it does name the parameter, and so the file.
    private static ContentError AsContentError(TimeSettingsError error) => new(
        error.Parameter == DayBandsBinding.Name ? DayBandsBinding.DataPath : TimePresentationBinding.DataPath,
        null,
        error.Parameter,
        error.Message);
}
