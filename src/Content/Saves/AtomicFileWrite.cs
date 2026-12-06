using System;
using System.IO;

namespace TheGrass.Content.Saves;

/// <summary>Writes a file through a temporary beside the destination and one rename (ADR-0025 D3).</summary>
public sealed class AtomicFileWrite : IDisposable
{
    private AtomicFileWrite()
    {
    }

    /// <summary>The stream the save coordinator writes to.</summary>
    public Stream Stream => throw new NotImplementedException();

    /// <summary>Opens the temporary file beside <paramref name="destinationPath"/>, creating the folder if missing.</summary>
    public static AtomicFileWrite Begin(string destinationPath, ExistingFilePolicy policy) =>
        throw new NotImplementedException();

    /// <summary>Flushes to disk, closes and renames. Throws and leaves the destination untouched on failure.</summary>
    public void Commit() => throw new NotImplementedException();

    /// <summary>Without a successful <see cref="Commit"/>, discards this writer's own temporary file.</summary>
    public void Dispose() => throw new NotImplementedException();
}
