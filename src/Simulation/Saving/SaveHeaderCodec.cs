using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Randomness;

namespace TheGrass.Simulation.Saving;

/// <summary>A save that is intact but was written with a format this game does not read.</summary>
public sealed class UnsupportedSaveVersionException(int savedVersion)
    : Exception($"The save has format version {savedVersion}; this game reads {SaveHeaderCodec.FormatVersion}.")
{
    public int SavedVersion { get; } = savedVersion;

    /// <summary>Written by a newer game; otherwise, by an older one whose saves are no longer admitted.</summary>
    public bool IsNewer => SavedVersion > SaveHeaderCodec.FormatVersion;
}

/// <summary>
/// The frame at the start of a save, the same in every version of the format: mark, version, length of the header,
/// header and the xxHash64 of all of them (ADR-0012 D3).
/// </summary>
public static class SaveHeaderCodec
{
    public const int FormatVersion = 2;

    // Constants of the file format, not design values.
    private const int RequiredChunkSideCells = 16; // ADR-0008.
    private const int FingerprintBytes = 32; // SHA-256 (ADR-0021 D9).
    private const int VersionOffset = 4;
    private const int LengthOffset = 8;
    private const int PrefixBytes = 12;
    private const int HashBytes = 8;

    // Far above any real header: it stops a damaged length from reserving memory.
    private const int MaxHeaderBytes = 1 << 20;

    private static ReadOnlySpan<byte> Mark => "TGSV"u8;

    /// <summary>Writes the frame; nothing reaches the destination if the header is not valid.</summary>
    public static void Write(Stream destination, SaveHeader header)
    {
        if (RangeError(header) is { } error)
        {
            throw new ArgumentException(error, nameof(header));
        }

        var body = new CanonicalWriter();
        WriteBody(body, header);

        var length = body.WrittenBytes.Length;
        var frame = new byte[PrefixBytes + length + HashBytes];
        Mark.CopyTo(frame);
        BinaryPrimitives.WriteInt32LittleEndian(frame.AsSpan(VersionOffset), FormatVersion);
        BinaryPrimitives.WriteInt32LittleEndian(frame.AsSpan(LengthOffset), length);
        body.WrittenBytes.CopyTo(frame.AsSpan(PrefixBytes));
        var hash = XxHash64.Hash(frame.AsSpan(..^HashBytes), seed: 0);
        BinaryPrimitives.WriteUInt64LittleEndian(frame.AsSpan(frame.Length - HashBytes), hash);

        destination.Write(frame);
    }

    /// <summary>
    /// Reads the header and not one byte more. Throws <see cref="InvalidDataException"/> on a damaged file and
    /// <see cref="UnsupportedSaveVersionException"/> on an intact one of another version.
    /// </summary>
    public static SaveHeader ReadHeader(Stream source)
    {
        var frame = ReadFrame(source);
        var hash = BinaryPrimitives.ReadUInt64LittleEndian(frame.AsSpan(frame.Length - HashBytes));
        if (XxHash64.Hash(frame.AsSpan(..^HashBytes), seed: 0) != hash)
        {
            throw new InvalidDataException("The header of the save does not match its hash.");
        }

        // After the hash: only an intact file may be called one of another version.
        var version = BinaryPrimitives.ReadInt32LittleEndian(frame.AsSpan(VersionOffset));
        if (version != FormatVersion)
        {
            throw new UnsupportedSaveVersionException(version);
        }

        return ReadBody(frame.AsMemory(PrefixBytes..^HashBytes));
    }

    private static byte[] ReadFrame(Stream source)
    {
        var prefix = new byte[PrefixBytes];
        ReadAll(source, prefix);
        if (!prefix.AsSpan(..VersionOffset).SequenceEqual(Mark))
        {
            throw new InvalidDataException("The file is not a save of this game.");
        }

        var length = BinaryPrimitives.ReadInt32LittleEndian(prefix.AsSpan(LengthOffset));
        if (length is < 0 or > MaxHeaderBytes)
        {
            throw new InvalidDataException($"Impossible length of the header of the save ({length} bytes).");
        }

        var frame = new byte[PrefixBytes + length + HashBytes];
        prefix.CopyTo(frame, 0);
        ReadAll(source, frame.AsSpan(PrefixBytes));
        return frame;
    }

    private static void ReadAll(Stream source, Span<byte> destination)
    {
        if (source.ReadAtLeast(destination, destination.Length, throwOnEndOfStream: false) < destination.Length)
        {
            throw new InvalidDataException("The header of the save is cut short.");
        }
    }

    // The order of the fields is that of the table of ADR-0012 D3; ReadBody follows it.
    private static void WriteBody(CanonicalWriter writer, SaveHeader header)
    {
        writer.Write(header.GameVersion);
        writer.Write(header.SeedText);
        writer.Write(header.GeneratorVersion);
        writer.Write(unchecked((long)header.ValleyHash));
        writer.Write(header.MapSideCells);
        writer.Write(header.ChunkSideCells);
        writer.Write(header.RandomVersion);
        WriteList(writer, header.RollPurposes.Order(StringComparer.Ordinal), writer.Write);
        writer.Write(header.DetMathVersion);
        writer.Write(header.DataHash);
        WriteList(
            writer,
            header.SchemaVersions.OrderBy(schema => schema.Schema, StringComparer.Ordinal),
            schema => WriteSchema(writer, schema));
        WriteList(writer, header.Mods, mod => WriteMod(writer, mod));
        writer.Write(header.WorldStepSeconds);
        writer.Write(header.SubstepsPerNaturalDay);
        writer.Write(header.WaterDelaySteps);
        writer.Write(header.Step);
        writer.Write(header.Finished);
        writer.Write(header.River);
        WriteList(writer, header.AbsentSystems.Order(StringComparer.Ordinal), writer.Write);

        // Standalone terrain: the snapshot of the terrain is not written in the MVP (ADR-0012, note of 2026-12-03).
        writer.Write(false);
    }

    private static SaveHeader ReadBody(ReadOnlyMemory<byte> body)
    {
        var reader = new CanonicalReader(body);
        var header = new SaveHeader
        {
            GameVersion = reader.ReadString(),
            SeedText = reader.ReadString(),
            GeneratorVersion = reader.ReadInt32(),
            ValleyHash = unchecked((ulong)reader.ReadInt64()),
            MapSideCells = reader.ReadInt32(),
            ChunkSideCells = reader.ReadInt32(),
            RandomVersion = reader.ReadInt32(),
            RollPurposes = ReadList(reader, reader.ReadString),
            DetMathVersion = reader.ReadInt32(),
            DataHash = reader.ReadString(),
            SchemaVersions = ReadList(reader, () => new SavedSchemaVersion(reader.ReadString(), reader.ReadInt32())),
            Mods = ReadList(reader, () => ReadMod(reader)),
            WorldStepSeconds = reader.ReadInt32(),
            SubstepsPerNaturalDay = reader.ReadInt32(),
            WaterDelaySteps = reader.ReadInt32(),
            Step = reader.ReadInt64(),
            Finished = reader.ReadBoolean(),
            River = reader.ReadBoolean(),
            AbsentSystems = ReadList(reader, reader.ReadString),
        };

        if (reader.ReadBoolean() || !reader.AtEnd)
        {
            throw new InvalidDataException("The save has standalone terrain, or bytes left at the end of its header.");
        }

        return RangeError(header) is not { } error ? header
            : throw new InvalidDataException($"The header of the save is out of range. {error}");
    }

    // One rule for both directions: what is written can always be read.
    private static string? RangeError(SaveHeader header) => header switch
    {
        { ChunkSideCells: not RequiredChunkSideCells } =>
            $"{nameof(header.ChunkSideCells)} is {header.ChunkSideCells}; the side is {RequiredChunkSideCells}.",
        { Step: < 0 } => $"{nameof(header.Step)} is negative ({header.Step}).",
        { MapSideCells: <= 0 } => $"{nameof(header.MapSideCells)} is not positive ({header.MapSideCells}).",
        { WorldStepSeconds: <= 0 } =>
            $"{nameof(header.WorldStepSeconds)} is not positive ({header.WorldStepSeconds}).",
        { SubstepsPerNaturalDay: <= 0 } =>
            $"{nameof(header.SubstepsPerNaturalDay)} is not positive ({header.SubstepsPerNaturalDay}).",
        { WaterDelaySteps: <= 0 } => $"{nameof(header.WaterDelaySteps)} is not positive ({header.WaterDelaySteps}).",
        _ => null,
    };

    private static void WriteSchema(CanonicalWriter writer, SavedSchemaVersion schema)
    {
        writer.Write(schema.Schema);
        writer.Write(schema.Version);
    }

    private static void WriteMod(CanonicalWriter writer, SavedMod mod)
    {
        if (mod.Fingerprint.Length != FingerprintBytes)
        {
            throw new ArgumentException(
                $"The fingerprint of mod '{mod.Id}' has {mod.Fingerprint.Length} bytes, not {FingerprintBytes}.",
                nameof(mod));
        }

        if (SavedMod.FormError(mod.Id, mod.Version) is { } error)
        {
            throw new ArgumentException(error, nameof(mod));
        }

        writer.Write(mod.Id);
        writer.Write(mod.Version);
        writer.Write(mod.Fingerprint.Span);
    }

    private static SavedMod ReadMod(CanonicalReader reader)
    {
        var id = reader.ReadString();
        var version = reader.ReadString();
        var fingerprint = new byte[FingerprintBytes];
        reader.ReadBytes(fingerprint);
        return SavedMod.FormError(id, version) is { } error
            ? throw new InvalidDataException(error)
            : new SavedMod(id, version, fingerprint);
    }

    private static void WriteList<T>(CanonicalWriter writer, IEnumerable<T> items, Action<T> write)
    {
        var list = items.ToList();
        writer.WriteCount(list.Count);
        foreach (var item in list)
        {
            write(item);
        }
    }

    private static T[] ReadList<T>(CanonicalReader reader, Func<T> read)
    {
        var items = new T[reader.ReadCount()];
        for (var i = 0; i < items.Length; i++)
        {
            items[i] = read();
        }

        return items;
    }
}
