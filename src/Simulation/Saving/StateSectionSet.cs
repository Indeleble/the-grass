using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Saving;

/// <summary>What one system exported, and with which version of its state.</summary>
public sealed record StateSection(string SystemId, int StateVersion, ReadOnlyMemory<byte> State);

/// <summary>
/// The state of a world at a step boundary: one section per system, in ordinal order of their ids (ADR-0012 D4).
/// </summary>
public sealed class StateSectionSet(long step, IReadOnlyList<StateSection> sections, StateHash hash)
{
    public long Step { get; } = step;

    public IReadOnlyList<StateSection> Sections { get; } = sections;

    /// <summary>The hash of the state at the boundary the sections were taken on.</summary>
    public StateHash Hash { get; } = hash;

    /// <summary>Whether the game was finished when the state was taken.</summary>
    public bool Finished { get; private init; }

    /// <summary>
    /// Takes the state out of the live systems, which has to happen between two steps. What it returns builds the
    /// set: in <see cref="SaveMode.Background"/> it serialises the copies and may run on any thread; in
    /// <see cref="SaveMode.Frozen"/> the live state is already serialised here.
    /// </summary>
    /// <param name="systems">In ordinal order of their ids.</param>
    internal static Func<StateSectionSet> Capture(
        IReadOnlyList<ISavableState> systems, long step, SaveMode mode, bool finished)
    {
        // Ids and versions are read now: the systems go on changing once the world moves.
        var sources = mode == SaveMode.Frozen ? FromLiveState(systems) : FromCopies(systems);
        if (mode == SaveMode.Frozen)
        {
            var taken = Serialise(sources, step, finished);
            return () => taken;
        }

        return () => Serialise(sources, step, finished);
    }

    /// <param name="systems">In ordinal order of their ids.</param>
    /// <param name="contextFor">Asked for a context right before each call to a system.</param>
    internal void Restore(IReadOnlyList<ISavableState> systems, Func<ISavableState, ILoadContext> contextFor)
    {
        // Checked before importing anything, so that a save of other systems changes none.
        ThrowIfOtherSystems(systems);
        FormatVersionCheck.ThrowIfStateVersionsDiffer(Sections, systems);
        for (var i = 0; i < systems.Count; i++)
        {
            Import(systems[i], Sections[i], contextFor(systems[i]));
        }

        foreach (var system in systems)
        {
            system.RebuildDerived(contextFor(system));
        }
    }

    private static void Import(ISavableState system, StateSection section, ILoadContext context)
    {
        var reader = new CanonicalReader(section.State);
        system.ImportState(reader, section.StateVersion, context);
        if (!reader.AtEnd)
        {
            throw new InvalidDataException($"The system '{section.SystemId}' does not read all of its section.");
        }
    }

    // The hash comes from what the sections come from: the exported bytes are not always the hashed ones.
    private static StateSectionSet Serialise(IReadOnlyList<Source> sources, long step, bool finished)
    {
        var writer = new CanonicalWriter();
        var sections = new StateSection[sources.Count];
        var hashes = new SystemHash[sources.Count];
        for (var i = 0; i < sources.Count; i++)
        {
            var source = sources[i];
            // Exported first: a mod that cannot save cancels here, and its failure is told once.
            writer.Reset();
            source.WriteExported(writer);
            sections[i] = new StateSection(source.SystemId, source.StateVersion, writer.WrittenBytes.ToArray());
            writer.Reset();
            source.WriteHashed(writer);
            hashes[i] = new SystemHash(source.SystemId, writer.ComputeHash());
        }

        return new StateSectionSet(step, sections, StateHasher.Combine(hashes, writer)) { Finished = finished };
    }

    private static Source[] FromLiveState(IReadOnlyList<ISavableState> systems) => systems
        .Select(system => new Source(system.SystemId, system.StateVersion, system.WriteState, system.ExportState))
        .ToArray();

    // Every copy is taken before the first one is serialised: it is what the save thread will receive.
    private static Source[] FromCopies(IReadOnlyList<ISavableState> systems)
    {
        var arena = new SnapshotArena();
        return systems.Select(system => Copied(system, system.CaptureForSave(arena))).ToArray();
    }

    private static Source Copied(ISavableState system, ISaveSnapshot copy) =>
        new(system.SystemId, system.StateVersion, copy.WriteState, copy.ExportState);

    private void ThrowIfOtherSystems(IReadOnlyList<ISavableState> systems)
    {
        var saved = Sections.Select(section => section.SystemId).ToList();
        var expected = systems.Select(system => system.SystemId).ToList();
        if (saved.SequenceEqual(expected, StringComparer.Ordinal))
        {
            return;
        }

        throw new InvalidDataException(
            $"The sections of the save are not those of this world: it lacks [{Missing(expected, saved)}] " +
            $"and has [{Missing(saved, expected)}] too many.");
    }

    private static string Missing(IEnumerable<string> wanted, IEnumerable<string> present) =>
        string.Join(", ", wanted.Except(present, StringComparer.Ordinal));

    // Where the section of one system and its hash come from: the live system or its copy.
    private sealed record Source(
        string SystemId,
        int StateVersion,
        Action<ICanonicalWriter> WriteHashed,
        Action<ICanonicalWriter> WriteExported);
}
