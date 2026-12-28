using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Content.Saves;

/// <summary>What a recording says of the game it is of.</summary>
/// <param name="DataHash">The hash of data/ the game was created with.</param>
/// <param name="Build">The build of the game, with its commit when the compiler knew it.</param>
/// <param name="Mods">Each code mod as "id@version".</param>
public sealed record GameRecordingHeader(string Seed, string DataHash, string Build, IReadOnlyList<string> Mods)
{
    // Technical constants of the file format, not design values.
    private const string Mark = "the-grass-recording";
    private const int FormatVersion = 1;

    internal byte[] ToBytes()
    {
        var writer = new CanonicalWriter();
        writer.Write(Mark);
        writer.Write(FormatVersion);
        writer.Write(Seed);
        writer.Write(DataHash);
        writer.Write(Build);
        writer.WriteCount(Mods.Count);
        foreach (var mod in Mods)
        {
            writer.Write(mod);
        }

        return writer.WrittenBytes.ToArray();
    }

    internal static GameRecordingHeader Of(ReadOnlyMemory<byte> bytes)
    {
        var reader = new CanonicalReader(bytes);
        if (reader.ReadString() != Mark)
        {
            throw new InvalidDataException("The file is not a recording of a game.");
        }

        var version = reader.ReadInt32();
        if (version != FormatVersion)
        {
            throw new InvalidDataException($"The recording has format {version} and this version reads {FormatVersion}.");
        }

        var (seed, dataHash, build) = (reader.ReadString(), reader.ReadString(), reader.ReadString());
        var mods = Enumerable.Range(0, reader.ReadCount()).Select(_ => reader.ReadString()).ToArray();
        return new GameRecordingHeader(seed, dataHash, build, mods);
    }
}

/// <summary>
/// A recording read back (story montaje 044). The file is a list of blocks, each with its length in front: the
/// header and then the orders, so that a block can be added at the end and one that is not whole is told apart.
/// </summary>
/// <param name="Orders">The orders as the game handed them over, for <c>GameSession.ReplayOf</c>.</param>
/// <param name="IsCutShort">The last block was not whole, so the game ended while writing it; it is left out.</param>
public sealed record GameRecording(
    GameRecordingHeader Header, IReadOnlyList<ReadOnlyMemory<byte>> Orders, bool IsCutShort)
{
    /// <summary>Reads a recording, also while the game goes on writing it.</summary>
    /// <exception cref="InvalidDataException">The file is not a recording this version reads.</exception>
    public static GameRecording Read(string path)
    {
        ReadOnlyMemory<byte> left = AllBytesOf(path);
        if (!TryTakeBlock(ref left, out var header))
        {
            throw new InvalidDataException("The file is not a recording of a game.");
        }

        var orders = new List<ReadOnlyMemory<byte>>();
        while (TryTakeBlock(ref left, out var order))
        {
            orders.Add(order);
        }

        return new GameRecording(GameRecordingHeader.Of(header), orders, IsCutShort: !left.IsEmpty);
    }

    internal static byte[] BlockOf(ReadOnlySpan<byte> content)
    {
        var writer = new CanonicalWriter();
        writer.WriteCount(content.Length);
        writer.Write(content);
        return writer.WrittenBytes.ToArray();
    }

    // The game may have the file open to write.
    private static byte[] AllBytesOf(string path)
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var bytes = new MemoryStream();
        file.CopyTo(bytes);
        return bytes.ToArray();
    }

    private static bool TryTakeBlock(ref ReadOnlyMemory<byte> left, out ReadOnlyMemory<byte> block)
    {
        block = default;
        if (left.Length < sizeof(int))
        {
            return false;
        }

        var length = new CanonicalReader(left).ReadInt32();
        if (length < 0 || length > left.Length - sizeof(int))
        {
            return false;
        }

        block = left.Slice(sizeof(int), length);
        left = left[(sizeof(int) + length)..];
        return true;
    }
}
