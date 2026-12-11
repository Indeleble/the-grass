using System;
using System.Collections.Generic;
using TheGrass.ModApi;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Mods;

/// <summary>The time of the call being made, shared by every mod of a host.</summary>
internal sealed class ModClock(WorldTimeParameters time)
{
    // The fixed shape of the calendar (partida/tiempo, rules 1 and 2).
    private const int SeasonsPerYear = 4;

    public WorldTimeParameters Time { get; } = time;

    public long Step { get; private set; }

    public long Day { get; private set; }

    public void Set(long step, WorldDate date)
    {
        Step = step;
        Day = DayNumber(date);
    }

    /// <returns>The days of the calendar up to <paramref name="date"/>, counted from 1.</returns>
    public long DayNumber(WorldDate date) =>
        ((((date.Year - 1) * SeasonsPerYear) + (int)date.Season) * Time.DaysPerSeason) + date.Day;
}

/// <summary>
/// The services of one mod (ADR-0021 D7). A call of the host is open while the commands of the mod are being held,
/// and only then do the services answer.
/// </summary>
internal sealed class ModContext(
    string modId, CommandSink sink, ModClock clock, ModRandom random, ModCommandBridge bridge)
    : IModContext, ITimeReader, IModRandom
{
    public string ModId => modId;

    public ModCommandBridge Bridge => bridge;

    public ITimeReader Time => this;

    public ICommandResults Results => bridge;

    public IModRandom Random => this;

    public long CurrentStep => InCall(clock).Step;

    public long Day => InCall(clock).Day;

    public int WorldStepSeconds => InCall(clock).Time.WorldStepSeconds;

    public int MaxStepsPerSecond => InCall(clock).Time.MaxStepsPerSecond;

    public ModRollPurpose RegisterRollPurpose(string name) => InCall(random).RegisterRollPurpose(name);

    public ulong Bits(ModRollPurpose purpose, ulong a = 0, ulong b = 0, ulong c = 0, uint index = 0) =>
        InCall(random).Bits(purpose, a, b, c, index);

    public ulong Below(ModRollPurpose purpose, ulong bound, ulong a = 0, ulong b = 0, ulong c = 0, uint index = 0) =>
        InCall(random).Below(purpose, bound, a, b, c, index);

    public bool Chance(
        ModRollPurpose purpose,
        ulong numerator,
        ulong denominator,
        ulong a = 0,
        ulong b = 0,
        ulong c = 0,
        uint index = 0) => InCall(random).Chance(purpose, numerator, denominator, a, b, c, index);

    private TService InCall<TService>(TService service) => sink.IsHolding
        ? service
        : throw new InvalidOperationException($"Mod '{modId}' used a service outside a call of the host.");
}

/// <summary>What one mod declares while it is initialised: its handlers and its roll purposes.</summary>
internal sealed class ModSetup(ModContext context) : IModSetup
{
    // Only looked up by announcement, never iterated.
    private readonly Dictionary<Announcement, List<Action<AnnouncementInfo>>> _handlers = [];
    private bool _isOpen;

    public string ModId => context.ModId;

    public IModContext Context => context;

    /// <summary>Calls <paramref name="mod"/>, which can only declare while this runs.</summary>
    public void Initialize(IMod mod)
    {
        _isOpen = true;
        try
        {
            mod.Initialize(this);
        }
        finally
        {
            _isOpen = false;
        }
    }

    /// <returns>The handlers of <paramref name="kind"/>, in the order they subscribed.</returns>
    public IReadOnlyList<Action<AnnouncementInfo>> HandlersOf(Announcement kind) =>
        _handlers.TryGetValue(kind, out var handlers) ? handlers : [];

    public void Subscribe(Announcement kind, Action<AnnouncementInfo> handler)
    {
        RequireInitialize();
        ArgumentNullException.ThrowIfNull(handler);
        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(nameof(kind), kind, $"Mod '{ModId}' subscribed to no announcement.");
        }

        if (!_handlers.TryGetValue(kind, out var handlers))
        {
            _handlers.Add(kind, handlers = []);
        }

        handlers.Add(handler);
    }

    public ModRollPurpose RegisterRollPurpose(string name)
    {
        RequireInitialize();
        return context.RegisterRollPurpose(name);
    }

    /// <summary>The hook this mod registered, or null when it has no state.</summary>
    public IModSaveHook? SaveHook { get; private set; }

    public void RegisterSaveHook(IModSaveHook hook)
    {
        RequireInitialize();
        ArgumentNullException.ThrowIfNull(hook);
        if (SaveHook is not null)
        {
            throw new InvalidOperationException($"Mod '{ModId}' registered two save hooks.");
        }

        SaveHook = hook;
    }

    private void RequireInitialize()
    {
        if (!_isOpen)
        {
            throw new InvalidOperationException($"Mod '{ModId}' can only declare during its Initialize.");
        }
    }
}
