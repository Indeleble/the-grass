using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Saving;

/// <summary>Something the load goes on without.</summary>
public enum SaveWarning
{
    CommandLogLost,
    PresentationLost,
}

/// <summary>What was read from a save file.</summary>
public sealed record SaveFile
{
    public required SaveHeader Header { get; init; }

    public required ReadOnlyMemory<byte> Metadata { get; init; }

    public required IReadOnlyList<StateSection> StateSections { get; init; }

    public required StateHash Hash { get; init; }

    public StateSection? CommandLog { get; init; }

    public StateSection? Presentation { get; init; }

    public required IReadOnlyList<SaveWarning> Warnings { get; init; }
}

public static class SaveFileReader
{
    /// <summary>
    /// Reads a seekable stream that holds a save from its current position to its end. Throws
    /// <see cref="InvalidDataException"/> on a damaged or truncated file.
    /// </summary>
    public static SaveFile Read(Stream source)
    {
        var start = source.Position;

        // First, so that a save of another format is told apart from a damaged one.
        var header = SaveHeaderCodec.ReadHeader(source);
        var index = SectionIndex.Read(source, start, source.Position - start);
        var warnings = new List<SaveWarning>();

        var state = index.Sections
            .Where(entry => !SideSectionIds.Contains(entry.Id))
            .Select(entry => Section(source, start, entry))
            .ToArray();

        return new SaveFile
        {
            Header = header,

            // Unchecked: the block verifies itself, and a damaged one does not stop the load.
            Metadata = SectionIndex.ReadAt(source, start + index.Metadata.Position, index.Metadata.Length),
            StateSections = state,
            Hash = ReadFooter(Verified(source, start, index.Footer) ?? throw Damaged("footer")),
            CommandLog = Optional(source, start, index, SideSectionIds.CommandLog),
            Presentation = Optional(source, start, index, SideSectionIds.Presentation),
            Warnings = warnings,
        };

        StateSection? Optional(Stream stream, long from, SectionIndex table, string id)
        {
            foreach (var entry in table.Sections.Where(section => section.Id == id))
            {
                try
                {
                    return Section(stream, from, entry);
                }
                catch (InvalidDataException)
                {
                    break;
                }
            }

            warnings.Add(id == SideSectionIds.CommandLog
                ? SaveWarning.CommandLogLost
                : SaveWarning.PresentationLost);
            return null;
        }
    }

    private static StateSection Section(Stream source, long start, SectionEntry entry) =>
        new(entry.Id, entry.StateVersion, BlockReader.Read(source, start, entry.Id, entry.Blocks));

    private static byte[]? Verified(Stream source, long start, Region region)
    {
        var bytes = SectionIndex.ReadAt(source, start + region.Position, region.Length);
        return SectionIndex.HashOf(bytes) == region.Hash ? bytes : null;
    }

    private static StateHash ReadFooter(byte[] bytes)
    {
        var reader = new CanonicalReader(bytes);
        var total = unchecked((ulong)reader.ReadInt64());
        var systems = new SystemHash[reader.ReadCount()];
        for (var i = 0; i < systems.Length; i++)
        {
            systems[i] = new SystemHash(reader.ReadString(), unchecked((ulong)reader.ReadInt64()));
        }

        return new StateHash(total, systems);
    }

    private static InvalidDataException Damaged(string part) => new($"The part '{part}' of the save is damaged.");
}
