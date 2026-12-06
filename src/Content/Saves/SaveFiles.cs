using System;

namespace TheGrass.Content.Saves;

/// <summary>Naming, recognition and cleanup of save files (ADR-0025 D2 and D4).</summary>
public static class SaveFiles
{
    /// <summary>Derives a file name (with extension) from a visible name; <paramref name="isTaken"/> is case-insensitive in the caller.</summary>
    public static string NewFileName(string visibleName, Func<string, bool> isTaken) =>
        throw new NotImplementedException();

    /// <summary>True only when the file name ends in the save extension; temporaries never qualify.</summary>
    public static bool IsSaveFile(string fileName) => throw new NotImplementedException();

    /// <summary>Deletes files matching the exact temporary pattern directly inside the folder; failures are ignored.</summary>
    public static void DeleteOrphanTemporaries(string directory) => throw new NotImplementedException();
}
