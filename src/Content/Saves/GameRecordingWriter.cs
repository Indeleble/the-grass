using System;

namespace TheGrass.Content.Saves;

/// <summary>
/// The recording of a game while it is played (story montaje 044): every block is in the file as soon as it is
/// given, so that it survives the end of the process.
/// </summary>
public sealed class GameRecordingWriter : IDisposable
{
    private GameRecordingWriter(string path) => Path = path;

    public string Path { get; }

    /// <summary>Why the recording stopped, or null while it goes on.</summary>
    public string? Failure { get; }

    /// <summary>Starts a recording and deletes the oldest ones beyond <paramref name="kept"/>.</summary>
    /// <param name="name">The file name without its extension; it sorts by age, as a date does.</param>
    /// <param name="kept">How many recordings stay, this one included.</param>
    /// <exception cref="System.IO.IOException">The folder cannot be written.</exception>
    /// <exception cref="UnauthorizedAccessException">As above.</exception>
    public static GameRecordingWriter Create(string folder, string name, GameRecordingHeader header, int kept) =>
        throw new NotImplementedException($"{folder} {name} {header} {kept}");

    /// <summary>Adds an order. It never throws because of the disk: see <see cref="Failure"/>.</summary>
    public void Write(ReadOnlyMemory<byte> order) => throw new NotImplementedException($"{order.Length}");

    public void Dispose()
    {
    }
}
