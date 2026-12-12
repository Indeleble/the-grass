using System;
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

    private static bool IsBuildOutput(string file) =>
        file.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj" or ".godot");
}
