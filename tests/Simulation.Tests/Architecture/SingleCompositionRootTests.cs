using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using TheGrass.Simulation.Tests.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Architecture;

/// <summary>There is one composition of a game (ADR-0029, validation criterion 1; story montaje 010b).</summary>
public sealed class SingleCompositionRootTests
{
    private const string Pieces = "(CommandQueue|SimulationStep|SimulationWorld)";

    // Both ways of writing a construction: 'new X(' and 'X name = new('.
    private static readonly Regex Construction =
        new($@"\bnew\s+{Pieces}\s*\(|\b{Pieces}\??\s+\w+\s*=\s*new\s*\(");

    private static readonly string[] Searched = ["src", "tools"];

    private static readonly string[] Expected =
        ["BaseGameContent.Load(", "SessionCreation.Create(", "new InlineSimulationRunner("];

    private static readonly string[] Forbidden =
    [
        "CommandTypeRegistry", "CommandCodecs", "EmitterTable", "SessionValley", "MapGenerator", "GameSession.Build",
    ];

    private static readonly string Root = Directory.GetParent(DataFolderTests.Find())!.FullName;

    // CA-MON010b-2 and 6
    [Fact]
    public void QueueStepAndWorld_AreBuiltOnlyInTheSessionFolder()
    {
        var session = Path.Combine(Root, "src", "Simulation", "Session") + Path.DirectorySeparatorChar;

        var elsewhere = Searched
            .SelectMany(folder => Directory.EnumerateFiles(
                Path.Combine(Root, folder), "*.cs", SearchOption.AllDirectories))
            .Where(file => !IsBuildOutput(file) && !file.StartsWith(session, StringComparison.OrdinalIgnoreCase))
            .Where(file => Construction.IsMatch(File.ReadAllText(file)))
            .Select(file => Path.GetRelativePath(Root, file).Replace('\\', '/'));

        Assert.Empty(elsewhere);
    }

    // CA-MON010b-1
    [Fact]
    public void SimCli_LoadsTheContentCreatesTheGameAndRunsItInline()
    {
        var source = File.ReadAllText(Path.Combine(Root, "tools", "SimCli", "Program.cs"));

        Assert.All(Expected, call => Assert.Contains(call, source, StringComparison.Ordinal));
        Assert.All(Forbidden, piece => Assert.DoesNotContain(piece, source, StringComparison.Ordinal));
    }

    // CA-MON013-1: the game mounts as SimCli does, on the runner with a thread, from its autoload.
    [Fact]
    public void Game_LoadsTheContentCreatesTheGameAndRunsItOnAThread()
    {
        var source = string.Concat(GameSources().Select(File.ReadAllText));
        var project = File.ReadAllText(Path.Combine(Root, "src", "Game", "project.godot"));

        // With its presentation data, which the clock of the game needs (herramientas 007).
        string[] expected =
            ["BaseGameContent.LoadWithPresentation(", "SessionCreation.Create(", "new ThreadedSimulationRunner("];
        Assert.All(expected, call => Assert.Contains(call, source, StringComparison.Ordinal));
        Assert.All(Forbidden, piece => Assert.DoesNotContain(piece, source, StringComparison.Ordinal));
        Assert.Contains("SessionHost=\"*res://SessionHost.cs\"", project, StringComparison.Ordinal);
    }

    // CA-MON013-3: not even named, so no way of writing a construction gets through.
    [Fact]
    public void Game_NeverNamesQueueStepOrWorld() =>
        Assert.DoesNotContain(GameSources(), file => Regex.IsMatch(File.ReadAllText(file), $@"\b{Pieces}\b"));

    // CA-MON013-5: what belongs to the simulation thread is only asked for through the runner.
    [Fact]
    public void Game_AsksTheSimulationBetweenStepsOnlyThroughTheRunner() =>
        Assert.DoesNotContain(
            GameSources().SelectMany(File.ReadAllLines),
            line => Regex.IsMatch(line, @"\bSaveCoordinator\b|\.Saves\.|\b(PublishBetweenSteps|StandAt)\b")
                && !line.Contains("RunBetweenSteps", StringComparison.Ordinal));

    private static IEnumerable<string> GameSources() =>
        Directory.EnumerateFiles(Path.Combine(Root, "src", "Game"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !IsBuildOutput(file));

    private static bool IsBuildOutput(string file) =>
        file.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj" or ".godot");
}
