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
public sealed class StateSectionSet(long step, IReadOnlyList<StateSection> sections)
{
    public long Step { get; } = step;

    public IReadOnlyList<StateSection> Sections { get; } = sections;

    /// <summary>The hash of the state at the boundary the sections were taken on.</summary>
    public StateHash Hash { get; } = new(0, []);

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
        // Read now: the systems go on changing once the world moves.
        var headers = systems.Select(system => (system.SystemId, system.StateVersion)).ToArray();
        var writers = mode == SaveMode.Frozen ? FromLiveState(systems) : FromCopies(systems);
        if (mode == SaveMode.Frozen)
        {
            var taken = Serialise();
            return () => taken;
        }

        return Serialise;

        StateSectionSet Serialise()
        {
            var writer = new CanonicalWriter();
            var sections = new StateSection[headers.Length];
            for (var i = 0; i < sections.Length; i++)
            {
                writer.Reset();
                writers[i](writer);
                sections[i] = new StateSection(
                    headers[i].SystemId, headers[i].StateVersion, writer.WrittenBytes.ToArray());
            }

            return new StateSectionSet(step, sections) { Finished = finished };
        }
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

    private static Action<ICanonicalWriter>[] FromLiveState(IReadOnlyList<ISavableState> systems) =>
        systems.Select<ISavableState, Action<ICanonicalWriter>>(system => system.ExportState).ToArray();

    // Every copy is taken before the first one is serialised: it is what the save thread will receive.
    private static Action<ICanonicalWriter>[] FromCopies(IReadOnlyList<ISavableState> systems)
    {
        var arena = new SnapshotArena();
        return systems
            .Select(system => system.CaptureForSave(arena))
            .ToArray()
            .Select<ISaveSnapshot, Action<ICanonicalWriter>>(snapshot => snapshot.ExportState)
            .ToArray();
    }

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
}
