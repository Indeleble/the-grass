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

    public static BlockManifest Write(Stream destination, long position, ReadOnlySpan<byte> raw) =>
        throw new NotImplementedException();
}
