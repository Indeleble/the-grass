using System;
using System.IO;
using System.Text;

namespace TheGrass.Content.Saves;

/// <summary>Naming, recognition and cleanup of save files (ADR-0025 D2 and D4).</summary>
public static class SaveFiles
{
    // Technical constants of the file format, not design values (ADR-0025 D2).
    private const string Extension = ".tgsave";
    private const int MaxFileNameBytes = 200; // leaves room for the temporary's suffix inside 255

    /// <summary>
    /// Derives a file name (with extension) from a visible name, adding " (2)", " (3)"… while <paramref name="isTaken"/> says so.
    /// The predicate receives the full file name and must compare ignoring case.
    /// </summary>
    public static string NewFileName(string visibleName, Func<string, bool> isTaken)
    {
        var stem = SaveFileNameSanitiser.Stem(visibleName);
        for (var counter = 1; ; counter++)
        {
            var candidate = Candidate(stem, counter);
            if (!isTaken(candidate))
            {
                return candidate;
            }
        }
    }

    /// <summary>True only when the file name ends in the save extension; temporaries never qualify.</summary>
    public static bool IsSaveFile(string fileName) =>
        fileName.Length > Extension.Length && fileName.EndsWith(Extension, StringComparison.OrdinalIgnoreCase);

    /// <summary>Deletes files matching the exact temporary pattern directly inside the folder; failures are ignored.</summary>
    public static void DeleteOrphanTemporaries(string directory)
    {
        if (!Directory.Exists(directory))
        {
            return;
        }

        foreach (var path in Directory.EnumerateFiles(directory))
        {
            if (TemporaryFileName.Matches(Path.GetFileName(path)))
            {
                TryDelete(path);
            }
        }
    }

    private static string Candidate(string stem, int counter)
    {
        var suffix = counter == 1 ? string.Empty : $" ({counter})";
        var room = MaxFileNameBytes - Encoding.UTF8.GetByteCount(Extension + suffix);
        return SaveFileNameSanitiser.CutToBytes(stem, room) + suffix + Extension;
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Still in use or protected: the next start-up tries again.
        }
    }
}
