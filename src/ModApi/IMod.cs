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
}

/// <summary>The services of one mod. Using one outside a call of the game throws.</summary>
public interface IModContext
{
    ITimeReader Time { get; }

    ICommandResults Results { get; }

    IModRandom Random { get; }
}
