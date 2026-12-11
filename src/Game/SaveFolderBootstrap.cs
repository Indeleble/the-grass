using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using TheGrass.Content.Saves;

namespace TheGrass.Game;

/// <summary>
/// The autoload of the folder of the saves (ADR-0025 D1 and D4): resolves it once, creates it and sweeps the
/// temporaries of interrupted writes before anything lists the saves.
/// </summary>
public partial class SaveFolderBootstrap : Node
{
    // The name of the folder inside user://, fixed by ADR-0025 D1: part of the layout on disk, not a design value.
    private const string SavesFolderPath = "user://saves";

    /// <summary>The absolute path of the folder of the saves; the rest of the game receives this, not user://.</summary>
    public string SavesFolder { get; private set; } = string.Empty;

    public override void _EnterTree()
    {
        SavesFolder = ProjectSettings.GlobalizePath(SavesFolderPath);
        try
        {
            Directory.CreateDirectory(SavesFolder);
            SaveFiles.DeleteOrphanTemporaries(SavesFolder);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // The game starts all the same; writing a save is what reports a folder that cannot be used.
            GD.PushWarning($"The folder of the saves cannot be prepared: {error.Message}");
        }

        GD.Print($"Saves folder: {SavesFolder}");
    }

    /// <summary>A file name for a new save that no file of the folder has, ignoring case as Windows does.</summary>
    public string NewSaveFileName(string visibleName)
    {
        var taken = new HashSet<string>(
            Directory.EnumerateFileSystemEntries(SavesFolder).Select(path => Path.GetFileName(path)),
            StringComparer.OrdinalIgnoreCase);
        return SaveFiles.NewFileName(visibleName, taken.Contains);
    }
}
