using System;
using System.Collections.Generic;

namespace TheGrass.Content.Saves;

/// <summary>What a recording says of the game it is of.</summary>
/// <param name="DataHash">The hash of data/ the game was created with.</param>
/// <param name="Build">The build of the game, with its commit when the compiler knew it.</param>
/// <param name="Mods">Each code mod as "id@version".</param>
public sealed record GameRecordingHeader(string Seed, string DataHash, string Build, IReadOnlyList<string> Mods);

/// <summary>A recording read back (story montaje 044).</summary>
/// <param name="Orders">The orders as the game handed them over, for <c>GameSession.ReplayOf</c>.</param>
/// <param name="IsCutShort">The last block was not whole, so the game ended while writing it; it is left out.</param>
public sealed record GameRecording(
    GameRecordingHeader Header, IReadOnlyList<ReadOnlyMemory<byte>> Orders, bool IsCutShort)
{
    /// <summary>Reads a recording, also while the game goes on writing it.</summary>
    /// <exception cref="System.IO.InvalidDataException">The file is not a recording this version reads.</exception>
    public static GameRecording Read(string path) => throw new NotImplementedException(path);
}
