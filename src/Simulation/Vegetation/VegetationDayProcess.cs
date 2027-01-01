using System;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Water;

namespace TheGrass.Simulation.Vegetation;

/// <summary>
/// <c>vegetation.daily</c>: the day of the grass, once per game day in the step that closes it (vegetation, rule 24).
/// The states of the cells it reads are those of the day before: those of today are evaluated some steps later
/// (ADR-0002 D5).
/// </summary>
/// <param name="moistureToday">Asked once a day, before the grass moves.</param>
public sealed class VegetationDayProcess(
    HerbaceousDayStep grass, Func<IPartitionRunner, ICellMoisture> moistureToday, IPartitionRunner runner)
    : IStepProcess
{
    public ProcessDescriptor Descriptor { get; } =
        new("vegetation.daily", StepPhase.Daily, Cadence.DayClose, [], []);

    public void Run(in StepContext context)
    {
        var closed = context.Announcement
            ?? throw new InvalidOperationException($"Step {context.Step} closes no day for the grass.");
        var naturalDays = (double)closed.NaturalDays.Numerator / closed.NaturalDays.Denominator;

        grass.Run(naturalDays, moistureToday(runner), runner);
    }
}
