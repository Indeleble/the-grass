using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Randomness;

namespace TheGrass.Simulation.Saving;

/// <summary>The ids of the sections that are not part of the hashed state (ADR-0012 D4).</summary>
public static class SideSectionIds
{
    public const string CommandLog = "command-log";
    public const string Presentation = "presentation";

    internal static bool Contains(string id) => id is CommandLog or Presentation;
}

/// <summary>Where a run of bytes is, counted from the start of the save, and its xxHash64.</summary>
internal readonly record struct Region(long Position, int Length, ulong Hash);

internal readonly record struct SectionEntry(string Id, int StateVersion, BlockManifest Blocks);

/// <summary>
/// The table at the end of a save and the tail of fixed size that finds it: its position and its xxHash64
/// (ADR-0012 D4). A file without a valid tail is cut short.
/// </summary>
internal sealed record SectionIndex(Region Metadata, Region Footer, IReadOnlyList<SectionEntry> Sections)
{
    // A constant of the file format.
    public const int TailBytes = sizeof(long) + sizeof(long);

    public static ulong HashOf(ReadOnlySpan<byte> bytes) => XxHash64.Hash(bytes, seed: 0);

    /// <summary>The index followed by its tail.</summary>
    /// <param name="position">Where the index is going to be written.</param>
    public byte[] ToBytes(long position)
    {
        var writer = new CanonicalWriter();
        Write(writer, Metadata);
        Write(writer, Footer);
        writer.WriteCount(Sections.Count);
        foreach (var section in Sections)
        {
            writer.Write(section.Id);
            writer.Write(section.StateVersion);
            Write(writer, section.Blocks);
        }

        var hash = HashOf(writer.WrittenBytes);
        writer.Write(position);
        writer.Write(unchecked((long)hash));
        return writer.WrittenBytes.ToArray();
    }

    /// <summary>
    /// Reads the index of the save that starts at <paramref name="start"/> and ends with the stream. Every region
    /// it gives lies between <paramref name="firstPosition"/> and the index.
    /// </summary>
    public static SectionIndex Read(Stream source, long start, long firstPosition)
    {
        var end = source.Length - start;
        var tailPosition = end - TailBytes;
        if (tailPosition < firstPosition)
        {
            throw Damaged("The save is cut short: it has no tail.");
        }

        var tail = new CanonicalReader(ReadAt(source, start + tailPosition, TailBytes));
        var position = tail.ReadInt64();
        var hash = unchecked((ulong)tail.ReadInt64());
        if (position < firstPosition || position > tailPosition || tailPosition - position > int.MaxValue)
        {
            throw Damaged("The save is cut short or damaged: its tail points nowhere.");
        }

        var bytes = ReadAt(source, start + position, (int)(tailPosition - position));
        return HashOf(bytes) == hash
            ? Parse(new CanonicalReader(bytes), firstPosition, position)
            : throw Damaged("The index of the save does not match its hash.");
    }

    public static byte[] ReadAt(Stream source, long position, int length)
    {
        source.Position = position;
        var bytes = new byte[length];
        source.ReadExactly(bytes);
        return bytes;
    }

    private static SectionIndex Parse(CanonicalReader reader, long firstPosition, long indexPosition)
    {
        var metadata = ReadRegion(reader, firstPosition, indexPosition);
        var footer = ReadRegion(reader, firstPosition, indexPosition);
        var sections = new SectionEntry[reader.ReadCount()];
        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < sections.Length; i++)
        {
            var id = reader.ReadString();
            var version = reader.ReadInt32();
            sections[i] = new SectionEntry(id, version, ReadManifest(reader, firstPosition, indexPosition));
            if (!ids.Add(id))
            {
                throw Damaged($"The save has two sections '{id}'.");
            }
        }

        return new SectionIndex(metadata, footer, sections);
    }

    private static void Write(CanonicalWriter writer, Region region)
    {
        writer.Write(region.Position);
        writer.Write(region.Length);
        writer.Write(unchecked((long)region.Hash));
    }

    private static void Write(CanonicalWriter writer, BlockManifest manifest)
    {
        writer.Write(manifest.Position);
        writer.Write(manifest.Compression);
        writer.Write(manifest.Filter);
        writer.Write(manifest.RawLength);
        writer.WriteCount(manifest.Blocks.Count);
        foreach (var block in manifest.Blocks)
        {
            writer.Write(block.StoredLength);
            writer.Write(block.RawLength);
            writer.Write(unchecked((long)block.Hash));
        }
    }

    private static BlockManifest ReadManifest(CanonicalReader reader, long firstPosition, long indexPosition)
    {
        var position = reader.ReadInt64();
        var compression = reader.ReadByte();
        var filter = reader.ReadByte();
        var rawLength = reader.ReadInt32();
        var blocks = new Block[reader.ReadCount()];
        for (var i = 0; i < blocks.Length; i++)
        {
            blocks[i] = new Block(reader.ReadInt32(), reader.ReadInt32(), unchecked((ulong)reader.ReadInt64()));
        }

        var stored = blocks.Sum(block => (long)Math.Max(0, block.StoredLength));
        return position >= firstPosition && rawLength >= 0 && position <= indexPosition - stored
            && rawLength <= indexPosition
            ? new BlockManifest(position, compression, filter, rawLength, blocks)
            : throw Damaged("The index of the save points outside the file.");
    }

    private static Region ReadRegion(CanonicalReader reader, long firstPosition, long indexPosition)
    {
        var position = reader.ReadInt64();
        var length = reader.ReadInt32();
        var hash = unchecked((ulong)reader.ReadInt64());
        return position >= firstPosition && length >= 0 && position <= indexPosition - length
            ? new Region(position, length, hash)
            : throw Damaged("The index of the save points outside the file.");
    }

    private static InvalidDataException Damaged(string reason) => new(reason);
}
