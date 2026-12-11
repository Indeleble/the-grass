using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Mods;

/// <summary>A mod that is already loaded, as the host receives it (ADR-0021 D2).</summary>
public readonly record struct LoadedMod(string Id, string Version, IMod Instance);

/// <summary>Where the host tells that a mod has failed; the game turns it into the <c>mod_failure</c> alert.</summary>
public interface IModFailureSink
{
    /// <param name="modId">The mod that threw.</param>
    /// <param name="day">The day of the game, counted from 1.</param>
    void ModFailed(string modId, long day);
}

/// <summary>A mod threw while it was being initialised, so the game cannot start.</summary>
public sealed class ModStartException(string modId, Exception inner)
    : InvalidOperationException($"Mod '{modId}' could not start: {inner?.Message}", inner)
{
    public string ModId { get; } = modId;
}

/// <summary>What the host takes from the game it belongs to.</summary>
/// <param name="Types">The registry of <paramref name="Commands"/>.</param>
/// <param name="PurposeIds">The roll purposes of the game, which those of the mods must not collide with.</param>
/// <param name="ReasonIds">Text ids of the rejection reasons of the commands that mods can send.</param>
/// <param name="Failures">Told of every call of a mod that fails.</param>
public sealed record ModHostGame(
    CommandQueue Commands,
    CommandTypeRegistry Types,
    KeyedRandom Random,
    IReadOnlyCollection<string> PurposeIds,
    WorldTimeParameters Time,
    IReadOnlyDictionary<ReasonCode, string> ReasonIds,
    IModFailureSink Failures);

/// <summary>
/// The mods of one game (ADR-0021 D2): initialises them and announces to them in phase 4, announcement by
/// announcement and, within each, in the ordinal order of their ids. One host per game. What a mod throws while
/// being announced to drops the commands of that call and is told to <see cref="IModFailureSink"/>; the game goes on
/// and the mod is called again (ADR-0021 D12). What it throws while being initialised stops the game from starting.
/// </summary>
public sealed class ModHost : IStepProcess
{
    private readonly CommandQueue _commands;
    private readonly CommandTypeRegistry _types;
    private readonly Calendar _calendar;
    private readonly ModClock _clock;
    private readonly IModFailureSink _failures;
    private readonly (IMod Instance, string Version, ModSetup Setup, ModContext Context)[] _mods;
    private bool _isStarted;
    private bool _isReady;

    /// <summary>
    /// Throws <see cref="InvalidOperationException"/> on a mod listed twice and
    /// <see cref="KeyNotFoundException"/> on one that is not an emitter of the queue.
    /// </summary>
    public ModHost(ModHostGame game, IEnumerable<LoadedMod> mods)
    {
        _commands = game.Commands;
        _types = game.Types;
        _failures = game.Failures;
        _calendar = new Calendar(game.Time.WorldStepSeconds, game.Time.DaysPerSeason, game.Time.StartSecondOfDay);
        _clock = new ModClock(game.Time);

        // A registry of its own, so that the purposes of the mods start from nothing in every game.
        var purposes = RollPurposeRegistry.Validate(game.PurposeIds);
        var ordered = mods.OrderBy(mod => mod.Id, StringComparer.Ordinal).ToArray();
        RejectRepeated(ordered);
        _mods = ordered.Select(mod => Prepare(mod, game, purposes)).ToArray();
    }

    public ProcessDescriptor Descriptor { get; } =
        new("mods.host", StepPhase.Subscribers, Cadence.EveryStep, [], []);

    /// <summary>Calls every mod, once. <paramref name="completedSteps"/> is the step counter of the game.</summary>
    public void Initialize(long completedSteps)
    {
        if (_isStarted)
        {
            throw new InvalidOperationException("The mods of a game are initialised once.");
        }

        _isStarted = true;
        _clock.Set(completedSteps, _calendar.DateAt(completedSteps));
        foreach (var mod in _mods)
        {
            Start(mod.Instance, mod.Setup, mod.Context);
        }

        _isReady = true;
    }

    /// <summary>Phase 4 of a step.</summary>
    public void Run(in StepContext context)
    {
        if (!_isReady)
        {
            throw new InvalidOperationException("The mods have to be initialised before the first step.");
        }

        _clock.Set(context.Step, context.Date);
        Announce(new AnnouncementInfo(Announcement.Step, context.Step, 0));
        if (context.Announcement is not { } day)
        {
            return;
        }

        foreach (var change in day.Changes)
        {
            Announce(InfoOf(change, in day, context.Step));
        }
    }

    /// <summary>
    /// The sections of the mods with state, which go with the systems of the world. Only once they are initialised.
    /// </summary>
    public IReadOnlyList<ISavableState> SaveSections => _isReady
        ? [.. _mods.Where(mod => mod.Setup.SaveHook is not null).Select(SectionOf)]
        : throw new InvalidOperationException("The mods have to be initialised before they have state.");

    /// <summary>Where the typed facades of the game send the commands of a mod.</summary>
    public ModCommandBridge BridgeOf(string modId) =>
        _mods.FirstOrDefault(mod => string.Equals(mod.Context.ModId, modId, StringComparison.Ordinal)).Context?.Bridge
            ?? throw new KeyNotFoundException($"Mod '{modId}' is not in this game.");

    private static void RejectRepeated(LoadedMod[] ordered)
    {
        for (var index = 1; index < ordered.Length; index++)
        {
            if (string.Equals(ordered[index - 1].Id, ordered[index].Id, StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"Mod '{ordered[index].Id}' is listed twice.");
            }
        }
    }

    private ModSaveSection SectionOf((IMod Instance, string Version, ModSetup Setup, ModContext Context) mod) => new(
        mod.Context.ModId,
        mod.Version,
        mod.Setup.SaveHook!,
        new ModSectionHost(
            () => Open(mod.Context), () => _failures.ModFailed(mod.Context.ModId, _clock.Day)));

    private (IMod Instance, string Version, ModSetup Setup, ModContext Context) Prepare(
        LoadedMod mod, ModHostGame game, RollPurposeRegistry purposes)
    {
        var context = new ModContext(
            mod.Id,
            (CommandSink)_commands.SinkForMod(mod.Id),
            _clock,
            new ModRandom(game.Random, purposes, mod.Id),
            new ModCommandBridge(_commands, mod.Id, game.ReasonIds));
        return (mod.Instance, mod.Version, new ModSetup(context), context);
    }

    private AnnouncementInfo InfoOf(CalendarChange change, in DayAnnouncement day, long step) => change switch
    {
        CalendarChange.Day => new(Announcement.DayClosed, step, _clock.DayNumber(day.ClosedDate)),
        CalendarChange.Season => new(Announcement.SeasonClosed, step, (long)day.SeasonChange!.Value.Outgoing),
        CalendarChange.Year => new(Announcement.YearClosed, step, day.YearChange!.Value.Outgoing),
        _ => throw new InvalidOperationException($"Calendar change {change} has no announcement."),
    };

    // Each handler is a call of its own: what one sends does not depend on how the next one ends.
    private void Announce(AnnouncementInfo info)
    {
        foreach (var mod in _mods)
        {
            var handlers = mod.Setup.HandlersOf(info.Kind);
            for (var index = 0; index < handlers.Count; index++)
            {
                Call(mod.Context, handlers[index], info);
            }
        }
    }

    private void Start(IMod instance, ModSetup setup, ModContext context)
    {
        using var call = Open(context);
        try
        {
            setup.Initialize(instance);
        }
#pragma warning disable CA1031 // Whatever a mod throws has to come out naming it.
        catch (Exception failure)
#pragma warning restore CA1031
        {
            throw new ModStartException(context.ModId, failure);
        }

        call.Commit();
    }

    // Not committing is what drops what the mod sent before it threw. The commit is outside the try: if the queue
    // refuses a command, that is a defect of the game and not of the mod.
    private void Call(ModContext context, Action<AnnouncementInfo> handler, AnnouncementInfo info)
    {
        using var call = Open(context);
        try
        {
            handler(info);
        }
#pragma warning disable CA1031 // A mod may throw anything and the game goes on (ADR-0021 D12).
        catch (Exception)
#pragma warning restore CA1031
        {
            _failures.ModFailed(context.ModId, _clock.Day);
            return;
        }

        call.Commit();
    }

    private ModCommandScope Open(ModContext context) => ModCommandScope.Open(_commands, _types, context.ModId);
}
