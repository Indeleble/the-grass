using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Saving;

/// <summary>What goes into a save file.</summary>
public sealed record SaveFileContent
{
    public required SaveHeader Header { get; init; }

    /// <summary>The framed <c>metadata</c> block, which this layer does not interpret.</summary>
    public required ReadOnlyMemory<byte> Metadata { get; init; }

    public required IReadOnlyList<StateSection> StateSections { get; init; }

    /// <summary>The hash of the state at the boundary where the sections were taken.</summary>
    public required StateHash Hash { get; init; }

    public StateSection? CommandLog { get; init; }

    /// <summary>Bytes of the host, which the simulation does not interpret.</summary>
    public StateSection? Presentation { get; init; }
}

/// <summary>Writes a save in one pass, without seeking (ADR-0012 D4).</summary>
public static class SaveFileWriter
{
    /// <summary>
    /// Header, metadata, state sections in ordinal order of their ids, side sections, footer, index and tail.
    /// Throws <see cref="InvalidOperationException"/>, writing nothing, if two sections share an id.
    /// </summary>
    public static void Write(Stream destination, SaveFileContent content)
    {
        var sections = InFileOrder(content);

        var header = new MemoryStream();
        SaveHeaderCodec.Write(header, content.Header);

        var output = new Output(destination);
        output.Append(header.ToArray());
        var metadata = output.Append(content.Metadata.Span);
        var entries = sections
            .Select(section => new SectionEntry(
                section.SystemId, section.StateVersion, output.AppendInBlocks(section.State.Span)))
            .ToList();
        var footer = output.Append(Footer(content.Hash));
        destination.Write(new SectionIndex(metadata, footer, entries).ToBytes(output.Position));
    }

    private static List<StateSection> InFileOrder(SaveFileContent content)
    {
        List<StateSection> sections =
        [
            .. content.StateSections.OrderBy(section => section.SystemId, StringComparer.Ordinal),
            .. new[] { content.CommandLog, content.Presentation }.OfType<StateSection>(),
        ];
        var repeated = sections
            .GroupBy(section => section.SystemId, StringComparer.Ordinal)
            .FirstOrDefault(group => group.Count() > 1);

        return repeated is null
            ? sections
            : throw new InvalidOperationException($"Two sections of the save are called '{repeated.Key}'.");
    }

    private static byte[] Footer(StateHash hash)
    {
        var writer = new CanonicalWriter();
        writer.Write(unchecked((long)hash.Total));
        writer.WriteCount(hash.Systems.Count);
        foreach (var system in hash.Systems)
        {
            writer.Write(system.SystemId);
            writer.Write(unchecked((long)system.Hash));
        }

        return writer.WrittenBytes.ToArray();
    }

    // Counts what it writes, so that the destination never has to say where it is.
    private sealed class Output(Stream destination)
    {
        public long Position { get; private set; }

        public Region Append(ReadOnlySpan<byte> bytes)
        {
            var region = new Region(Position, bytes.Length, SectionIndex.HashOf(bytes));
            destination.Write(bytes);
            Position += bytes.Length;
            return region;
        }

        public BlockManifest AppendInBlocks(ReadOnlySpan<byte> bytes)
        {
            var manifest = BlockWriter.Write(destination, Position, bytes);
            Position += bytes.Length;
            return manifest;
        }
    }
}
