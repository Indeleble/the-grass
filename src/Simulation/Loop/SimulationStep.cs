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
    private readonly Dictionary<StepPhase, (ProcessDescriptor Descriptor, IStepProcess Process)[]> _phases;
    private readonly DailyScheduler _daily;

    private long _completedSteps;

    /// <summary>
    /// <paramref name="deferred"/> is needed if a process is deferred: without it this throws
    /// <see cref="ArgumentException"/>. It is state: <see cref="SimulationWorld"/> adds it to the hash by itself.
    /// </summary>
    public SimulationStep(
        WorldTimeParameters time,
        CommandQueue commands,
        IEnumerable<IStepProcess> processes,
        IStepPublisher? publisher = null,
        DeferredDayState? deferred = null)
    {
        _calendar = new Calendar(time.WorldStepSeconds, time.DaysPerSeason, time.StartSecondOfDay);
        _stepSeconds = time.WorldStepSeconds;
        Time = time;
        _commands = commands;
        _publisher = publisher;
        _phases = InOrder(processes);
        _daily = new DailyScheduler(_phases[StepPhase.Daily], deferred);
        Deferred = deferred;
    }

    // The state of the loop itself, for the world that hashes it.
    internal CommandQueue Commands => _commands;

    internal DeferredDayState? Deferred { get; }

    internal WorldTimeParameters Time { get; }

    internal WorldDate DateAt(long stepCount) => _calendar.DateAt(stepCount);

    /// <summary>Steps completed. Set it to resume a game; it adds a step when phase 2 ends.</summary>
    public long StepCount
    {
        get => _completedSteps;
        init => Resume(value);
    }

    // Between steps only: a load sets the count of the saved game.
    internal void Resume(long completedSteps)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(completedSteps);
        _completedSteps = completedSteps;
    }

    /// <summary>What climate does in phase 5; without it nothing but the clock changes there.</summary>
    public IClockAndClimatePhase? Climate { get; init; }

    /// <summary>Phase 7 again, between two steps: it changes no state. False with no publisher.</summary>
    internal bool PublishBetweenSteps() => _publisher?.PublishBetweenSteps() == true;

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
        _daily.Run(in context);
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
            if (scheduled.Descriptor.Cadence == Cadence.EveryStep || context.ClosesDay)
            {
                scheduled.Process.Run(in context);
            }
        }
    }

    private static Dictionary<StepPhase, (ProcessDescriptor Descriptor, IStepProcess Process)[]> InOrder(
        IEnumerable<IStepProcess> processes)
    {
        var declared = processes.Select(process => (process.Descriptor, Process: process)).ToList();
        var schedule = ProcessSchedule.Build(declared.Select(entry => entry.Descriptor));
        var byId = declared.ToDictionary(entry => entry.Descriptor.Id, entry => entry.Process, StringComparer.Ordinal);

        return Enum.GetValues<StepPhase>().ToDictionary(
            phase => phase,
            phase => schedule.InPhase(phase)
                .Select(descriptor => (descriptor, byId[descriptor.Id]))
                .ToArray());
    }
}
