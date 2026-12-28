using System;
using System.IO;
using System.Linq;

namespace TheGrass.Content.Saves;

/// <summary>
/// The recording of a game while it is played (story montaje 044): every block is in the file as soon as it is
/// given, so that it survives the end of the process. After its creation it is for one thread at a time.
/// </summary>
public sealed class GameRecordingWriter : IDisposable
{
    // Technical constants of the files, not design values.
    private const string Extension = ".tgrec";
    private const string CompanionExtension = ".water.log";

    private readonly FileStream _file;

    private GameRecordingWriter(FileStream file) => _file = file;

    public string Path => _file.Name;

    /// <summary>The file of the water that goes with this recording and is deleted with it (story montaje 047).</summary>
    public string CompanionPath => CompanionOf(Path);

    /// <summary>Why the recording stopped, or null while it goes on.</summary>
    public string? Failure { get; private set; }

    /// <summary>Starts a recording and deletes the oldest ones beyond <paramref name="kept"/>.</summary>
    /// <param name="name">The file name without its extension; it sorts by age, as a date does.</param>
    /// <param name="kept">How many recordings stay, this one included.</param>
    /// <exception cref="IOException">The folder cannot be written.</exception>
    /// <exception cref="UnauthorizedAccessException">As above.</exception>
    public static GameRecordingWriter Create(string folder, string name, GameRecordingHeader header, int kept)
    {
        ArgumentNullException.ThrowIfNull(header);
        Directory.CreateDirectory(folder);
        var writer = new GameRecordingWriter(NewFile(folder, name));
        try
        {
            // Without a buffer, each block goes to the system in one call and outlives the process.
            writer._file.Write(GameRecording.BlockOf(header.ToBytes()));
        }
        catch
        {
            writer.Dispose();
            throw;
        }

        DeleteOldest(folder, kept);
        return writer;
    }

    /// <summary>Adds an order. It never throws because of the disk: see <see cref="Failure"/>.</summary>
    public void Write(ReadOnlyMemory<byte> order)
    {
        // A block after one that is not whole could not be read.
        if (Failure is not null)
        {
            return;
        }

        try
        {
            _file.Write(GameRecording.BlockOf(order.Span));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ObjectDisposedException)
        {
            Failure = error.Message;
        }
    }

    public void Dispose() => _file.Dispose();

    // The first free name, so that two games started at the same moment do not share a file.
    private static FileStream NewFile(string folder, string name)
    {
        for (var counter = 1; ; counter++)
        {
            var suffix = counter == 1 ? string.Empty : $"-{counter}";
            var path = System.IO.Path.Combine(folder, name + suffix + Extension);
            try
            {
                return new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read, bufferSize: 0);
            }
            catch (IOException) when (File.Exists(path))
            {
            }
        }
    }

    private static void DeleteOldest(string folder, int kept)
    {
        var oldest = Directory.EnumerateFiles(folder)
            .Where(path => path.EndsWith(Extension, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(path => System.IO.Path.GetFileNameWithoutExtension(path), StringComparer.Ordinal)
            .Skip(kept)
            .ToArray();
        foreach (var path in oldest)
        {
            TryDelete(path);
            TryDelete(CompanionOf(path));
        }
    }

    private static string CompanionOf(string path) => System.IO.Path.ChangeExtension(path, null) + CompanionExtension;

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // Of a game still open, or protected: the next game tries again.
        }
    }
}
