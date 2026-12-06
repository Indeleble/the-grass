using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace TheGrass.Simulation.Tests.Architecture;

// ADR-0026: `Game` names the presentation assembly (src/Game); no other namespace, folder or type may be called that.
public class GameNamespaceSegmentTests
{
    private static readonly Regex NamespaceLine = new(
        @"^\s*(?:namespace|using)\s+(?:static\s+)?([\w.]+)", RegexOptions.Multiline | RegexOptions.CultureInvariant);

    private static readonly Regex GameType = new(
        @"\b(?:class|struct|enum|interface|record)\s+Game\b", RegexOptions.CultureInvariant);

    [Theory]
    [InlineData("namespace TheGrass.Game.Ui;", true)]
    [InlineData("namespace TheGrass.Game;", true)]
    [InlineData("namespace TheGrass.Simulation.Game;", false)]
    [InlineData("namespace TheGrass.Content.Game.Time;", false)]
    [InlineData("namespace TheGrass.Simulation.GameClock;", true)]
    public void HasGameSegmentOutsideThePresentation_ByNamespaceText(string line, bool allowed)
    {
        Assert.Equal(allowed, !HasMisplacedGameSegment(line));
    }

    [Theory]
    [InlineData("Simulation")]
    [InlineData("Content")]
    [InlineData("ModApi")]
    public void Source_OutsideThePresentation_HasNoGameSegmentFolderOrType(string assembly)
    {
        var folder = Path.Combine(RepositoryRoot(), "src", assembly);
        var files = Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .ToList();

        var misplaced = files
            .Where(file => Path.GetRelativePath(folder, file).Split(Path.DirectorySeparatorChar).SkipLast(1).Contains("Game")
                || HasMisplacedGameSegment(File.ReadAllText(file))
                || GameType.IsMatch(File.ReadAllText(file)))
            .Select(file => Path.GetRelativePath(folder, file))
            .ToList();

        Assert.Empty(misplaced);
    }

    private static bool HasMisplacedGameSegment(string csharp) =>
        NamespaceLine.Matches(csharp)
            .Select(match => match.Groups[1].Value.Split('.'))
            .Any(segments => segments.Skip(1).Contains("Game")
                && !(segments.Length >= 2 && segments[0] == "TheGrass" && segments[1] == "Game"));

    private static string RepositoryRoot()
    {
        for (var current = new DirectoryInfo(AppContext.BaseDirectory); current is not null; current = current.Parent)
        {
            if (Directory.Exists(Path.Combine(current.FullName, "src")))
            {
                return current.FullName;
            }
        }

        throw new InvalidOperationException("No repository root above the build output.");
    }
}
