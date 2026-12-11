using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace TheGrass.Simulation.Tests.Saves;

// guardado-y-carga 017: the game has its own user folder and a start-up that sweeps it (ADR-0025 D1 and D4).
// The sweep itself is covered by AtomicFileWriteTests; what runs in the engine, by a headless run of Godot.
public class GameUserFolderSettingsTests
{
    [Theory]
    [InlineData("application", "config/use_custom_user_dir", "true")]
    [InlineData("application", "config/custom_user_dir_name", "\"The Grass\"")]
    [InlineData("autoload", "SaveFolder", "\"*res://SaveFolderBootstrap.cs\"")]
    public void TheProjectSettings_GiveTheGameItsFolderAndSweepItAtStartUp(string section, string key, string value)
    {
        var settings = Section(section);

        Assert.Contains($"{key}={value}", settings);
    }

    private static List<string> Section(string name) =>
        File.ReadLines(ProjectFile())
            .Select(line => line.Trim())
            .SkipWhile(line => line != $"[{name}]")
            .Skip(1)
            .TakeWhile(line => !line.StartsWith('['))
            .ToList();

    private static string ProjectFile()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "TheGrass.sln")))
        {
            folder = folder.Parent;
        }

        Assert.NotNull(folder);
        return Path.Combine(folder.FullName, "src", "Game", "project.godot");
    }
}
