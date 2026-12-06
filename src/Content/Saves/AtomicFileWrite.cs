using System;
using System.IO;

namespace TheGrass.Content.Saves;

/// <summary>Writes a file through a temporary beside the destination and one rename (ADR-0025 D3).</summary>
public sealed class AtomicFileWrite : IDisposable
{
    private readonly FileStream _stream;
    private readonly string _temporaryPath;
    private readonly string _destinationPath;
    private readonly ExistingFilePolicy _policy;
    private bool _committed;

    private AtomicFileWrite(string destinationPath, ExistingFilePolicy policy)
    {
        _destinationPath = destinationPath;
        _policy = policy;
        _temporaryPath = TemporaryFileName.NextTo(destinationPath);
        _stream = new FileStream(_temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
    }

    /// <summary>The stream the save coordinator writes to.</summary>
    public Stream Stream => _stream;

    /// <summary>Opens the temporary file beside <paramref name="destinationPath"/>, creating the folder if missing.</summary>
    public static AtomicFileWrite Begin(string destinationPath, ExistingFilePolicy policy)
    {
        var fullPath = Path.GetFullPath(destinationPath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        return new AtomicFileWrite(fullPath, policy);
    }

    /// <summary>Flushes to disk, closes and renames. Throws and leaves the destination untouched on failure.</summary>
    public void Commit()
    {
        // Without the flush, the rename can reach the disk before the data and leave a truncated destination.
        _stream.Flush(flushToDisk: true);
        _stream.Dispose();
        File.Move(_temporaryPath, _destinationPath, overwrite: _policy == ExistingFilePolicy.Replace);
        _committed = true;
    }

    /// <summary>Without a successful <see cref="Commit"/>, discards this writer's own temporary file.</summary>
    public void Dispose()
    {
        _stream.Dispose();
        if (_committed)
        {
            return;
        }

        try
        {
            File.Delete(_temporaryPath);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Left for the sweep at start-up (ADR-0025 D4); the original failure must not be hidden.
        }
    }
}
