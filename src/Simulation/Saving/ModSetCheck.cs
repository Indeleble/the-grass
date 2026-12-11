using System;
using System.Collections.Generic;
using System.Linq;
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
    public bool Blocked => Notices.Any(notice =>
        notice.Kind is ModNoticeKind.Missing or ModNoticeKind.MajorChanged or ModNoticeKind.Faulty);
}

/// <summary>
/// What happens with the mods when loading (partida/opciones-y-mods, rules 19 and 20; ADR-0012 D12): the set and
/// the order are those of the save, with the installed version of the same major.
/// </summary>
public static class ModSetCheck
{
    /// <param name="saved">The mods of the header, in load order.</param>
    /// <param name="present">The installed mods, in the load order of the player.</param>
    public static ModSetReport Compare(IReadOnlyList<SavedMod> saved, IReadOnlyList<PresentMod> present)
    {
        ThrowIfOtherForm(present);
        var installed = present.ToDictionary(mod => mod.Id, StringComparer.Ordinal);

        var notices = saved
            .Select(mod => Difference(mod, installed.GetValueOrDefault(mod.Id)))
            .OfType<ModNotice>()
            .ToList();
        notices.AddRange(Extras(saved, present));
        if (OrderDiffers(saved, present))
        {
            notices.Add(new ModNotice(ModNoticeKind.OrderChanged, ModId: null));
        }

        var report = new ModSetReport([], notices);
        return report.Blocked
            ? report
            : report with { LoadSet = saved.Select(mod => AsInstalled(installed[mod.Id])).ToList() };
    }

    /// <summary>Whether the load goes on, asking the player only if there is something to choose.</summary>
    public static bool Accept(ModSetReport report, ILoadDecisions decisions) =>
        !report.Blocked && (report.Notices.Count == 0 || decisions.EnterWithModDifferences(report));

    /// <summary>Whether the load goes on with the <c>data/</c> composed for the mods of the report.</summary>
    public static bool AcceptData(
        SaveHeader header, ContentSet content, ModSetReport report, ILoadDecisions decisions)
    {
        // A mod that is another one has already been accepted, and with it that its data differ.
        var modsChanged = report.Notices.Any(notice =>
            notice.Kind is ModNoticeKind.VersionChanged or ModNoticeKind.ContentChanged);

        return modsChanged
            || string.Equals(header.DataHash, content.Hash, StringComparison.Ordinal)
            || decisions.EnterWithChangedData(header.DataHash, content.Hash);
    }

    private static void ThrowIfOtherForm(IReadOnlyList<PresentMod> present)
    {
        foreach (var mod in present)
        {
            if (SavedMod.FormError(mod.Id, mod.Version) is { } error)
            {
                throw new ArgumentException(error, nameof(present));
            }
        }
    }

    private static ModNotice? Difference(SavedMod saved, PresentMod? installed)
    {
        ModNotice Notice(ModNoticeKind kind) => new(kind, saved.Id, saved.Version, installed?.Version);

        if (installed is null)
        {
            return Notice(ModNoticeKind.Missing);
        }

        if (installed.Faulty)
        {
            return Notice(ModNoticeKind.Faulty);
        }

        if (!string.Equals(installed.Version, saved.Version, StringComparison.Ordinal))
        {
            return Notice(Major(installed.Version) == Major(saved.Version)
                ? ModNoticeKind.VersionChanged
                : ModNoticeKind.MajorChanged);
        }

        return installed.Fingerprint.Span.SequenceEqual(saved.Fingerprint.Span)
            ? null
            : Notice(ModNoticeKind.ContentChanged);
    }

    private static string Major(string version) => version[..version.IndexOf('.', StringComparison.Ordinal)];

    private static IEnumerable<ModNotice> Extras(IReadOnlyList<SavedMod> saved, IReadOnlyList<PresentMod> present)
    {
        var used = saved.Select(mod => mod.Id).ToHashSet(StringComparer.Ordinal);
        return present
            .Where(mod => mod.Active && !used.Contains(mod.Id))
            .Select(mod => new ModNotice(ModNoticeKind.ExtraDeactivated, mod.Id, InstalledVersion: mod.Version));
    }

    // Only the mods that are both in the save and switched on have an order to compare.
    private static bool OrderDiffers(IReadOnlyList<SavedMod> saved, IReadOnlyList<PresentMod> present)
    {
        var active = present.Where(mod => mod.Active).Select(mod => mod.Id).ToList();
        var savedIds = saved.Select(mod => mod.Id).ToList();

        return !savedIds.Intersect(active, StringComparer.Ordinal)
            .SequenceEqual(active.Intersect(savedIds, StringComparer.Ordinal), StringComparer.Ordinal);
    }

    private static SavedMod AsInstalled(PresentMod mod) => new(mod.Id, mod.Version, mod.Fingerprint);
}
