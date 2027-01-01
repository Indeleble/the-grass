using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace TheGrass.Simulation.Tests.Architecture;

/// <summary>No folder joins a circle of folders, and the circles there are do not grow (calidad-de-codigo 002).</summary>
public sealed class FolderCyclesTests
{
    private const string BaselineFile = "folder-cycles-baseline.txt";

    private static readonly string[] Assemblies = ["Simulation", "Presentation", "Game"];

    private static readonly string[] NamedInTheFailure = ["Simulation", "Roads", "Water", "Roads/Road.cs"];

    private static readonly CodeFile[] Circle =
    [
        new("Roads/Road.cs", "namespace N.Roads; public class Road { N.Water.River? river; }"),
        new("Water/River.cs", "namespace N.Water; public class River { N.Roads.Road? road; }"),
    ];

    // CA-H002-3, 4 and 5
    [Fact]
    public void Folders_MakeNoCircleBeyondTheBaseline()
    {
        var crossings = Assemblies
            .SelectMany(assembly => FolderGraph.Crossings(FolderGraph.Uses(assembly, Sources(assembly))))
            .ToList();
        var baseline = File.ReadAllLines(Path.Combine(
            RepositoryRoot(), "tests", "Simulation.Tests", "Architecture", BaselineFile));

        var failures = FolderGraph.Compare(baseline, crossings);

        Assert.Contains(crossings, crossing => crossing.Assembly == "Simulation");
        Assert.True(failures.Count == 0, string.Join('\n', failures));
    }

    // CA-H002-2: an unbound name would be a use that nobody counts.
    [Theory]
    [Trait("Category", "Slow")]
    [InlineData("Simulation")]
    [InlineData("Presentation")]
    public void Sources_AreBoundWithoutErrors(string assembly)
    {
        var sources = Sources(assembly);

        Assert.NotEmpty(FolderGraph.Uses(assembly, sources));
        Assert.Empty(FolderGraph.BindingErrors(assembly, sources));
    }

    // CA-H002-1
    [Theory]
    [InlineData("GameStatus/A.cs", "GameStatus")]
    [InlineData("World/Terrain/A.cs", "World/Terrain")]
    [InlineData("World/Terrain/Deep/A.cs", "World/Terrain")]
    [InlineData("A.cs", "(root)")]
    public void Folder_IsThatOfTheFileUpToTwoLevels(string path, string folder) =>
        Assert.Equal(folder, FolderGraph.FolderOf(path));

    [Fact]
    public void Folder_OfAType_IsNotItsNamespace()
    {
        var uses = Uses(
            new("GameStatus/Status.cs", "namespace N.Session; public class Status { }"),
            new("Session/Game.cs", "namespace N.Session; public class Game { Status? status; }"));

        Assert.Equal("Session -> GameStatus: Session/Game.cs", Assert.Single(uses));
    }

    // CA-H002-2
    [Theory]
    [InlineData("Saving.SaveMode mode;")]
    [InlineData("N.Saving.SaveMode mode;")]
    [InlineData("System.Collections.Generic.List<Saving.SaveMode>? modes;")]
    [InlineData("object M() => Saving.SaveMode.Full;")]
    [InlineData("void M(Saving.Slot slot) { var mode = slot.Mode; }")]
    [InlineData("void M(Saving.Slot slot) { var modes = slot.Modes; }")]
    public void Use_OfATypeWithoutUsing_IsCounted(string member) =>
        Assert.Contains("Session -> Saving: Session/Game.cs", Uses(Saving, Session(member)));

    [Fact]
    public void Use_OfAnExtensionMethod_IsCounted() =>
        Assert.Equal(
            "Session -> Saving: Session/Game.cs",
            Assert.Single(Uses(
                new("Saving/Text.cs", "namespace N; public static class Text { public static int Twice(this int n) => n; }"),
                new("Session/Game.cs", "namespace N; public class Game { int M() => 1.Twice(); }"))));

    [Theory]
    [InlineData("// Saving.SaveMode\n")]
    [InlineData("/* Saving.SaveMode */")]
    [InlineData("/// <summary><see cref=\"Saving.SaveMode\"/></summary>\nint f;")]
    [InlineData("string s = \"Saving.SaveMode\";")]
    public void Use_InACommentOrAText_IsNotCounted(string member) =>
        Assert.Empty(Uses(Saving, Session(member)));

    // CA-H002-3
    [Fact]
    public void NewUse_InsideACircle_FailsNamingFoldersAndFiles()
    {
        var failures = FolderGraph.Compare([], Crossings(Circle));

        Assert.Equal(2, failures.Count);
        Assert.All(NamedInTheFailure, part => Assert.Contains(part, failures[0], StringComparison.Ordinal));
    }

    [Fact]
    public void Use_InOneDirectionOnly_IsNoCrossing() => Assert.Empty(Crossings(
        Circle[0], new("Water/River.cs", "namespace N.Water; public class River { }")));

    // CA-H002-4
    [Fact]
    public void Baseline_WithTheSameFigures_Passes() => Assert.Empty(FolderGraph.Compare(
        ["Simulation Roads -> Water 1", "Simulation Water -> Roads 1"], Crossings(Circle)));

    [Theory]
    [InlineData("Simulation Roads -> Water 0", "up from 0")]
    [InlineData("Simulation Roads -> Water 2", "\"Simulation Roads -> Water 1\"")]
    public void Baseline_WithAnotherFigure_Fails(string line, string said)
    {
        var failures = FolderGraph.Compare([line, "Simulation Water -> Roads 1"], Crossings(Circle));

        Assert.Contains(said, Assert.Single(failures), StringComparison.Ordinal);
    }

    [Fact]
    public void Baseline_UseThatIsNoLongerInACircle_FailsAskingToDeleteTheLine()
    {
        var failures = FolderGraph.Compare(["Simulation Roads -> Water 1"], Crossings(Circle[0]));

        var failure = Assert.Single(failures);
        Assert.Contains("Simulation Roads -> Water 1", failure, StringComparison.Ordinal);
        Assert.Contains("Delete", failure, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Simulation Water -> Roads", "malformed")]
    [InlineData("Simulation Water -> Roads 1", "repeated")]
    [InlineData("Game A -> B 1", "out of order")]
    public void Baseline_BadLine_Fails(string extra, string said)
    {
        var failures = FolderGraph.Compare(
            ["Simulation Roads -> Water 1", "Simulation Water -> Roads 1", extra], Crossings(Circle));

        Assert.Contains(failures, failure => failure.Contains(said, StringComparison.Ordinal));
    }

    // CA-H002-6
    [Theory]
    [InlineData("A>B B>C A>C", "")]
    [InlineData("A>B B>A B>C", "A,B")]
    [InlineData("A>B B>C C>A D>A", "A,B,C")]
    [InlineData("A>B B>A B>C C>D D>C", "A,B|C,D")]
    public void Cycles_AreTheFoldersThatReachEachOther(string graph, string cycles)
    {
        var edges = graph.Split(' ').Select(edge => (edge[..1], edge[2..]));

        Assert.Equal(cycles, string.Join('|', FolderGraph.Cycles(edges).Select(cycle => string.Join(',', cycle))));
    }

    private static CodeFile Saving => new(
        "Saving/SaveMode.cs",
        "namespace N.Saving; public enum SaveMode { Full } "
        + "public class Slot { public SaveMode Mode; public SaveMode[]? Modes; }");

    private static CodeFile Session(string member) =>
        new("Session/Game.cs", $"namespace N.Session; public class Game {{ {member} }}");

    private static List<string> Uses(params CodeFile[] sources) => FolderGraph.Uses("Simulation", sources)
        .Select(use => $"{use.From} -> {use.To}: {string.Join(", ", use.Files)}")
        .ToList();

    private static IReadOnlyList<FolderUse> Crossings(params CodeFile[] sources) =>
        FolderGraph.Crossings(FolderGraph.Uses("Simulation", sources));

    private static List<CodeFile> Sources(string assembly)
    {
        var folder = Path.Combine(RepositoryRoot(), "src", assembly);

        return Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories)
            .Select(file => new CodeFile(
                Path.GetRelativePath(folder, file).Replace('\\', '/'), File.ReadAllText(file)))
            .Where(CodeSizeScanner.IsScanned)
            .OrderBy(file => file.Path, StringComparer.Ordinal)
            .ToList();
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(directory.FullName, "TheGrass.sln")))
        {
            directory = directory.Parent ?? throw new InvalidOperationException("TheGrass.sln was not found.");
        }

        return directory.FullName;
    }
}
