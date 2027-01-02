using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;

namespace TheGrass.Simulation.Saving;

/// <summary>
/// Loads a save into a world that has just been built (ADR-0012 D13, steps 5 to 8). The game being played is not
/// touched: whoever holds it puts the new world in its place only if the load ends well.
/// </summary>
public static class WorldLoader
{
    /// <param name="newWorld">
    /// Builds the world of this run from what has been read, which the mounting depends on; called only if the file
    /// can be read. It may still add tables to <paramref name="contentIds"/>.
    /// </param>
    /// <param name="contentIds">
    /// The content of this run, for this load alone: it keeps the ids that are missing.
    /// </param>
    /// <param name="refusal">
    /// Why what has been read cannot be entered in this run, or null; asked before the world is built.
    /// </param>
    public static LoadResult Load(
        Stream source, Func<SaveFile, SimulationWorld> newWorld, ContentIdResolver contentIds,
        Func<SaveFile, LoadResult?>? refusal = null)
    {
        var read = FormatVersionCheck.Read(source);
        return read.File is { } file
            ? refusal?.Invoke(file) ?? Import(file, newWorld(file), contentIds)
            : read;
    }

    private static LoadResult Import(SaveFile file, SimulationWorld world, ContentIdResolver contentIds)
    {
        string? section = null;
        try
        {
            new StateSectionSet(file.Header.Step, file.StateSections, file.Hash).Restore(
                world.SavableStates(),
                system =>
                {
                    section = system.SystemId;
                    return new LoadContext(file.Header, contentIds, system.SystemId);
                });
        }
        catch (InvalidDataException error)
        {
            // A system may fail only because a missing id left it without content.
            return contentIds.Missing.Count > 0
                ? MissingContent(file, contentIds.Missing)
                : Damaged(file, section, error.Message);
        }

        if (contentIds.Missing.Count > 0)
        {
            return MissingContent(file, contentIds.Missing);
        }

        var hash = world.ComputeHash();
        return hash.Total == file.Hash.Total
            ? new LoadResult(LoadStatus.Loaded, file, Detail: null) { World = world }
            : Damaged(file, FirstThatDiffers(file.Hash, hash), "its state does not have the hash of the save");
    }

    private static LoadResult Damaged(SaveFile file, string? section, string reason)
    {
        var detail = section is null ? reason : $"The section '{section}' of the save cannot be loaded: {reason}";
        return new LoadResult(LoadStatus.Damaged, file, detail) { Section = section };
    }

    private static LoadResult MissingContent(SaveFile file, IReadOnlyList<MissingContentId> missing)
    {
        var ids = string.Join(", ", missing.Select(id => $"{id.Table}:{id.TextId} ({id.SystemId})"));
        return new LoadResult(LoadStatus.MissingContent, file, $"The save uses content this game lacks: {ids}.")
        {
            Missing = missing,
        };
    }

    // Both lists are of the same systems, in the same order: Restore has already checked it.
    private static string? FirstThatDiffers(StateHash saved, StateHash loaded) =>
        loaded.Systems.Except(saved.Systems).Select(system => system.SystemId).FirstOrDefault();

    private sealed class LoadContext(SaveHeader header, ContentIdResolver contentIds, string systemId) : ILoadContext
    {
        public SaveHeader Header => header;

        public int[] ResolveContentIds(string table, IReadOnlyList<string> savedTextIds) =>
            contentIds.Resolve(systemId, table, savedTextIds);
    }
}
