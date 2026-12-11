using System;
using System.Collections.Generic;
using TheGrass.Simulation.Content;

namespace TheGrass.Simulation.Saving;

/// <summary>A mod found in the folder of the player, as the host gives it.</summary>
public sealed record PresentMod(string Id, string Version, ReadOnlyMemory<byte> Fingerprint)
{
    /// <summary>Whether the player has it switched on.</summary>
    public bool Active { get; init; } = true;

    /// <summary>With an error or incompatible with this version of the game (rule 18).</summary>
    public bool Faulty { get; init; }
}

public enum ModNoticeKind
{
    Missing,
    MajorChanged,
    Faulty,
    VersionChanged,
    ContentChanged,
    ExtraDeactivated,
    OrderChanged,
}

/// <summary>One difference between the mods of a save and those installed.</summary>
/// <param name="ModId">Null for a difference of the whole set.</param>
public sealed record ModNotice(
    ModNoticeKind Kind, string? ModId, string? SavedVersion = null, string? InstalledVersion = null);

/// <param name="LoadSet">The mods to load, in the order of the save and as installed. Empty if blocked.</param>
public sealed record ModSetReport(IReadOnlyList<SavedMod> LoadSet, IReadOnlyList<ModNotice> Notices)
{
    /// <summary>Whether the save cannot be entered.</summary>
    public bool Blocked => throw new NotImplementedException();
}

public static class ModSetCheck
{
    /// <param name="saved">The mods of the header, in load order.</param>
    /// <param name="present">The installed mods, in the load order of the player.</param>
    public static ModSetReport Compare(IReadOnlyList<SavedMod> saved, IReadOnlyList<PresentMod> present) =>
        throw new NotImplementedException();

    /// <summary>Whether the load goes on, asking the player only if there is something to choose.</summary>
    public static bool Accept(ModSetReport report, ILoadDecisions decisions) => throw new NotImplementedException();

    /// <summary>Whether the load goes on with the <c>data/</c> composed for the mods of the report.</summary>
    public static bool AcceptData(
        SaveHeader header, ContentSet content, ModSetReport report, ILoadDecisions decisions) =>
        throw new NotImplementedException();
}
