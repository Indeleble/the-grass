using System;
using System.IO;

namespace TheGrass.Simulation.Saving;

/// <summary>
/// The frame of the <c>metadata</c> block: version, length, canonical content and the xxHash64 of the three
/// (ADR-0012, note of 2026-12-03). A frame that cannot be read gives no data and never stops a load.
/// </summary>
public static class SaveMetadataCodec
{
    public const int Version = 1;

    public static byte[] Write(SaveMetadata metadata) => throw new NotImplementedException();

    /// <summary>The data of the block at the start of <paramref name="frame"/>, or null.</summary>
    public static SaveMetadata? TryRead(ReadOnlyMemory<byte> frame) => throw new NotImplementedException();

    /// <summary>
    /// The data of the block at the current position, which is where the header ends, or null. It reads nothing
    /// beyond the block.
    /// </summary>
    public static SaveMetadata? TryRead(Stream source) => throw new NotImplementedException();
}
