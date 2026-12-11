using System;
using System.Buffers.Binary;
using System.IO;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Randomness;

namespace TheGrass.Simulation.Saving;

/// <summary>
/// The frame of the <c>metadata</c> block: version, length, canonical content and the xxHash64 of the three
/// (ADR-0012, note of 2026-12-03). A frame that cannot be read gives no data and never stops a load.
/// </summary>
public static class SaveMetadataCodec
{
    public const int Version = 1;

    // Constants of the file format, not design values.
    private const int LengthOffset = sizeof(int);
    private const int PrefixBytes = 2 * sizeof(int);
    private const int HashBytes = sizeof(ulong);

    // Far above any real block: it stops a damaged length from reserving memory.
    private const int MaxContentBytes = 1 << 20;

    public static byte[] Write(SaveMetadata metadata)
    {
        var content = new CanonicalWriter();
        content.Write(metadata.Name);
        content.Write((byte)metadata.Kind);
        content.Write(metadata.GameId);
        content.Write(metadata.Year);
        content.Write(metadata.SeasonId);
        content.Write(metadata.Day);
        content.Write(metadata.SecondOfDay);
        content.Write(metadata.Population);

        var length = content.WrittenBytes.Length;
        var frame = new byte[PrefixBytes + length + HashBytes];
        BinaryPrimitives.WriteInt32LittleEndian(frame, Version);
        BinaryPrimitives.WriteInt32LittleEndian(frame.AsSpan(LengthOffset), length);
        content.WrittenBytes.CopyTo(frame.AsSpan(PrefixBytes));
        BinaryPrimitives.WriteUInt64LittleEndian(frame.AsSpan(PrefixBytes + length), HashOf(frame));
        return frame;
    }

    /// <summary>The data of the block at the start of <paramref name="frame"/>, or null.</summary>
    public static SaveMetadata? TryRead(ReadOnlyMemory<byte> frame) => TryRead(new MemoryStream(frame.ToArray()));

    /// <summary>
    /// The data of the block at the current position, which is where the header ends, or null. It reads nothing
    /// beyond the block.
    /// </summary>
    public static SaveMetadata? TryRead(Stream source)
    {
        try
        {
            return Read(source);
        }
        catch (InvalidDataException)
        {
            return null;
        }
    }

    private static SaveMetadata Read(Stream source)
    {
        var prefix = new byte[PrefixBytes];
        ReadAll(source, prefix);
        var length = BinaryPrimitives.ReadInt32LittleEndian(prefix.AsSpan(LengthOffset));
        if (BinaryPrimitives.ReadInt32LittleEndian(prefix) != Version || length is < 0 or > MaxContentBytes)
        {
            throw new InvalidDataException("The metadata block has an unknown version or an impossible length.");
        }

        var frame = new byte[PrefixBytes + length + HashBytes];
        prefix.CopyTo(frame, 0);
        ReadAll(source, frame.AsSpan(PrefixBytes));
        return BinaryPrimitives.ReadUInt64LittleEndian(frame.AsSpan(PrefixBytes + length)) == HashOf(frame)
            ? Parse(new CanonicalReader(frame.AsMemory(PrefixBytes, length)))
            : throw new InvalidDataException("The metadata block does not match its hash.");
    }

    // The fields are read in the order Write gives them.
    private static SaveMetadata Parse(CanonicalReader reader)
    {
        var name = reader.ReadString();
        var kind = (SaveKind)reader.ReadByte();
        if (!Enum.IsDefined(kind))
        {
            throw new InvalidDataException($"Unknown kind of save ({(int)kind}).");
        }

        return new SaveMetadata
        {
            Name = name,
            Kind = kind,
            GameId = reader.ReadString(),
            Year = reader.ReadInt64(),
            SeasonId = reader.ReadString(),
            Day = reader.ReadInt32(),
            SecondOfDay = reader.ReadInt32(),
            Population = reader.ReadInt32(),
        };
    }

    private static ulong HashOf(byte[] frame) => XxHash64.Hash(frame.AsSpan(..^HashBytes), seed: 0);

    private static void ReadAll(Stream source, Span<byte> destination)
    {
        if (source.ReadAtLeast(destination, destination.Length, throwOnEndOfStream: false) < destination.Length)
        {
            throw new InvalidDataException("The metadata block is cut short.");
        }
    }
}
