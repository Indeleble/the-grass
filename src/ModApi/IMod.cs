using System;

namespace TheGrass.ModApi;

/// <summary>
/// The entry point of a code mod (ADR-0021 D7). It is frozen within a major version: what is new comes in a new,
/// optional interface.
/// </summary>
public interface IMod
{
    /// <summary>
    /// Called once per game, mods in the ordinal order of their ids. Subscribe and register here; the services of
    /// the context only work while the game is calling the mod.
    /// </summary>
    void Initialize(IModSetup setup);
}

/// <summary>What a mod declares about itself. Only usable during <see cref="IMod.Initialize"/>.</summary>
public interface IModSetup
{
    string ModId { get; }

    /// <summary>The services of this mod. Keep it; it only works inside calls of the game.</summary>
    IModContext Context { get; }

    /// <summary>Handlers of one announcement run in the order they subscribed.</summary>
    void Subscribe(Announcement kind, Action<AnnouncementInfo> handler);

    /// <summary>Registers <c>mod:&lt;id&gt;/&lt;name&gt;</c> as a purpose of this mod.</summary>
    ModRollPurpose RegisterRollPurpose(string name);

    /// <summary>Declares that this mod has state, which then enters the hash and the save. Only one per mod.</summary>
    void RegisterSaveHook(IModSaveHook hook);
}

/// <summary>
/// The state of a mod, as opaque bytes in the section <c>mod:&lt;id&gt;</c> of the save (ADR-0021 D9). Commands sent
/// during either call are dropped.
/// </summary>
public interface IModSaveHook
{
    /// <summary>The version of what <see cref="Save"/> writes now.</summary>
    int StateVersion { get; }

    /// <summary>
    /// Pure and canonical: the same state gives the same bytes. Called at a step boundary, also to hash the state.
    /// </summary>
    byte[] Save();

    /// <summary>
    /// Called once every mod has been initialised. Migrate older versions and throw on a later one: the load is then
    /// refused.
    /// </summary>
    void Load(int stateVersion, ReadOnlySpan<byte> data);
}

/// <summary>The services of one mod. Using one outside a call of the game throws.</summary>
public interface IModContext
{
    ITimeReader Time { get; }

    ICommandResults Results { get; }

    IModRandom Random { get; }
}
