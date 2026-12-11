using System;
using System.Collections.Generic;
using System.IO;

namespace TheGrass.Simulation.Saving;

/// <summary>One block of a section, as the index declares it.</summary>
internal readonly record struct Block(int StoredLength, int RawLength, ulong Hash);

/// <summary>How a section is laid out from <see cref="Position"/> (ADR-0012 D7).</summary>
internal sealed record BlockManifest(
    long Position, byte Compression, byte Filter, int RawLength, IReadOnlyList<Block> Blocks);

/// <summary>Writes a section in blocks of raw bytes, each with the xxHash64 of its content.</summary>
internal static class BlockWriter
{
    // Constants of the file format, not design values. The MVP declares neither compression nor filter.
    public const int BlockBytes = 4 << 20;
    public const byte None = 0;

    /// <param name="position">Where in the save the first block goes.</param>
    public static BlockManifest Write(Stream destination, long position, ReadOnlySpan<byte> raw)
    {
        var blocks = new List<Block>();
        for (var done = 0; done < raw.Length; done += BlockBytes)
        {
            var block = raw.Slice(done, Math.Min(BlockBytes, raw.Length - done));
            destination.Write(block);
            blocks.Add(new Block(block.Length, block.Length, SectionIndex.HashOf(block)));
        }

        return new BlockManifest(position, None, None, raw.Length, blocks);
    }
}
