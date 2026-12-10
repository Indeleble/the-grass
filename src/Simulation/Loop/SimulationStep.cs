using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Loop;

/// <summary>
/// Runs the world one step at a time, in the phases of ADR-0002 D2. It is not thread-safe. A process or publisher
/// that throws is a defect that leaves the step unusable.
/// </summary>
public sealed class SimulationStep
{
    private readonly Calendar _calendar;
    private readonly long _stepSeconds;
    private readonly CommandQueue _commands;
    private readonly IStepPublisher? _publisher;

    // Resolved once, so that a step neither orders nor allocates anything for its processes.
    private readonly Dictionary<StepPhase, ScheduledProcess[]> _phases;

    private long _completedSteps;

    public SimulationStep(
        WorldTimeParameters time,
        CommandQueue commands,
        IEnumerable<IStepProcess> processes,
        IStepPublisher? publisher = null,
        DeferredDayState? deferred = null)
    {
        _calendar = new Calendar(time.WorldStepSeconds, time.DaysPerSeason, time.StartSecondOfDay);
        _stepSeconds = time.WorldStepSeconds;
        _commands = commands;
        _publisher = publisher;
        _phases = InOrder(processes);
    }

    /// <summary>Steps completed. Set it to resume a game; it adds a step when phase 2 ends.</summary>
    public long StepCount
    {
        get => _completedSteps;
        init
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            _completedSteps = value;
        }
    }

    /// <summary>What climate does in phase 5; without it nothing but the clock changes there.</summary>
    public IClockAndClimatePhase? Climate { get; init; }

    /// <summary>Runs the next step.</summary>
    public void Run()
    {
        // Phase 0: the context of the step, fixed before anything changes.
        var step = checked(_completedSteps + 1);
        var end = _calendar.DateAt(step);
        var context = StartContext(step, closesDay: end.SecondOfDay == 0);

        _commands.ApplyPending(context.Step);
        RunPhase(StepPhase.Commands, in context);
        RunPhase(StepPhase.PerStep, in context);

        _completedSteps = context.Step;
        context = context with
        {
            CompletedSteps = _completedSteps,
            NaturalDays = NaturalDays.At(_calendar, _completedSteps),
            Announcement = context.ClosesDay ? Announce(context.StartDate, end) : null,
        };
        RunPhase(StepPhase.Daily, in context);
        RunPhase(StepPhase.Subscribers, in context);

        context = context with { Date = end };
        RunClockAndClimate(in context);
        RunPhase(StepPhase.Alerts, in context);
        _publisher?.Publish(in context);
    }

    private void RunClockAndClimate(in StepContext context)
    {
        if (context.ClosesDay)
        {
            Climate?.StartNewDay(in context);
        }

        RunPhase(StepPhase.ClockAndClimate, in context);
    }

    /// <param name="closed">Date of the day that the step being run closes.</param>
    /// <param name="opened">Date the step ends at, which is the first of the next day.</param>
    private DayAnnouncement Announce(WorldDate closed, WorldDate opened)
    {
        // The first day of a game is shorter: it only holds the steps since the start (partida/tiempo, rule 3).
        var stepsOfTheDay = Math.Min(_completedSteps, _calendar.StepsPerDay);

        return new DayAnnouncement(
            closed,
            NaturalDays.At(_calendar, stepsOfTheDay),
            opened.Season == closed.Season ? null : new SeasonChange(closed.Season, opened.Season),
            opened.Year == closed.Year ? null : new YearChange(closed.Year, opened.Year));
    }

    private StepContext StartContext(long step, bool closesDay)
    {
        var start = _calendar.DateAt(_completedSteps);
        return new StepContext(
            step,
            _stepSeconds,
            start,
            start,
            _completedSteps,
            NaturalDays.At(_calendar, _completedSteps),
            closesDay);
    }

    private void RunPhase(StepPhase phase, in StepContext context)
    {
        foreach (var scheduled in _phases[phase])
        {
            if (scheduled.Cadence == Cadence.EveryStep || context.ClosesDay)
            {
                scheduled.Process.Run(in context);
            }
        }
    }

    private static Dictionary<StepPhase, ScheduledProcess[]> InOrder(IEnumerable<IStepProcess> processes)
    {
        var declared = processes.Select(process => (process.Descriptor, Process: process)).ToList();
        RejectDeferred(declared.Select(entry => entry.Descriptor));
        var schedule = ProcessSchedule.Build(declared.Select(entry => entry.Descriptor));
        var byId = declared.ToDictionary(entry => entry.Descriptor.Id, entry => entry.Process, StringComparer.Ordinal);

        return Enum.GetValues<StepPhase>().ToDictionary(
            phase => phase,
            phase => schedule.InPhase(phase)
                .Select(descriptor => new ScheduledProcess(descriptor.Cadence, byId[descriptor.Id]))
                .ToArray());
    }

    // The deferred step is not run yet, and a process that never runs must not pass unnoticed.
    private static void RejectDeferred(IEnumerable<ProcessDescriptor> descriptors)
    {
        var deferred = descriptors.FirstOrDefault(process => process.Cadence == Cadence.DeferredDayClose);
        if (deferred is not null)
        {
            throw new NotSupportedException(
                $"Process '{deferred.Id}' declares {deferred.Cadence}, which the step does not run yet.");
        }
    }

    private readonly record struct ScheduledProcess(Cadence Cadence, IStepProcess Process);
}
