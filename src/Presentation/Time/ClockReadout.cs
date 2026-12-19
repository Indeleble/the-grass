using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Presentation.Text;
using TheGrass.Simulation.Time;
using WorldDate = TheGrass.Presentation.Text.WorldDate;

namespace TheGrass.Presentation.Time;

/// <summary>
/// What the clock on screen shows (partida/tiempo, rules 1, 2 and 7). Two readouts with the same minute, state and
/// speed are equal, so a view only composes its texts again when the readout changes.
/// </summary>
/// <param name="Date">The date at the last step published.</param>
/// <param name="IsPaused">Whether time is asked not to run, even if the step in progress has not ended.</param>
/// <param name="Speed">The speed asked for.</param>
public readonly record struct ClockReadout(WorldDate Date, bool IsPaused, Ratio Speed)
{
    private static readonly TextKey PausedKey = new("ui.time.paused.label");
    private static readonly TextKey SpeedKey = new("ui.time.speed.label");

    // Built once: reading the clock every frame must not allocate. In the order of the values of 'Season'.
    private static readonly SeasonId[] Seasons = [new("spring"), new("summer"), new("autumn"), new("winter")];

    public string DateText(WorldDateFormatter formatter)
    {
        ArgumentNullException.ThrowIfNull(formatter);
        return formatter.DateWithTime(Date);
    }

    public string StateText(ITextCatalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        return IsPaused
            ? catalogue.Text(PausedKey)
            : catalogue.Format(SpeedKey, TextArguments.Of(("speed", (decimal)Speed.Numerator / Speed.Denominator)));
    }

    internal static ClockReadout Of(Simulation.Time.WorldDate date, StepPlanner planner)
    {
        var asked = planner.Requested;
        var shown = new WorldDate(checked((int)date.Year), Seasons[(int)date.Season], date.Day, date.Hour, date.Minute);
        return new(shown, asked.Run != TimeRunState.Running, planner.Speeds[asked.ChosenSpeed]);
    }
}
