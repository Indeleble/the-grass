using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Presentation.Tests.Text;
using Xunit;

namespace TheGrass.Presentation.Tests.Architecture;

/// <summary>No scene of the game carries a hand-written text (CA-23, scenes).</summary>
public class NoLiteralsInScenesTests
{
    private const string SampleFile = "src/Game/Ui/Menu.tscn";

    private static readonly HashSet<string> Keys = new(StringComparer.Ordinal) { "ui.menu.start" };

    [Fact]
    public void Ca23_NoSceneOfTheGame_HasAHandWrittenText()
    {
        var game = Path.Combine(LocaleData.RepositoryRoot(), "src", "Game");
        Assert.True(Directory.Exists(game), $"'{game}' does not exist: the test would check nothing.");
        var keys = SourceTree.EnglishKeys();

        var findings = SourceTree.Files("*.tscn", "Game")
            .SelectMany(file => SceneTextScanner.Scan(file.Shown, File.ReadAllText(file.Path), keys))
            .ToList();

        Assert.True(findings.Count == 0, string.Join(Environment.NewLine, findings));
    }

    [Fact]
    public void ASampleWithALiteralAMissingKeyAndAValidKey_GivesExactlyTheTwoFailuresWithFileAndLine()
    {
        const string Scene = """
            [gd_scene format=3]

            [node name="Menu" type="Control"]

            [node name="Accept" type="Button" parent="."]
            text = "Aceptar"

            [node name="Missing" type="Label" parent="."]
            text = "ui.menu.missing"

            [node name="Start" type="Button" parent="."]
            text = "ui.menu.start"
            """;

        var findings = Scan(Scene);

        Assert.Equal([6, 9], findings.Select(finding => finding.Line));
        Assert.StartsWith($"{SampleFile}:6:", findings[0].ToString(), StringComparison.Ordinal);
        Assert.Contains("Aceptar", findings[0].ToString(), StringComparison.Ordinal);
        Assert.Contains("ui.menu.missing", findings[1].ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("text")]
    [InlineData("tooltip_text")]
    [InlineData("placeholder_text")]
    [InlineData("title")]
    [InlineData("popup/item_0/text")]
    public void EveryTextProperty_IsChecked(string property) =>
        Assert.Single(Scan($"[node name=\"A\" type=\"Control\"]\n{property} = \"Aceptar\"\n"));

    [Theory]
    [InlineData("text = \"\"")]
    [InlineData("text = \"ui.menu.start\"")]
    [InlineData("theme_type_variation = \"Header\"")]
    [InlineData("metadata/context = \"Aceptar\"")]
    public void AnEmptyTextAKeyOrAnotherProperty_IsAccepted(string line) =>
        Assert.Empty(Scan($"[node name=\"A\" type=\"Control\"]\r\n{line}\r\n"));

    [Fact]
    public void APropertyOutsideANode_IsIgnored() =>
        Assert.Empty(Scan("[sub_resource type=\"Resource\" id=\"a\"]\ntitle = \"Internal\"\n"));

    [Fact]
    public void ATextOverSeveralLines_IsOneFailureAndDoesNotShiftTheNextOnes()
    {
        const string Scene = "[node name=\"A\" type=\"Label\"]\ntext = \"One\n[two]\ntext = \\\"three\\\"\"\ntitle = \"Four\"\n";

        Assert.Equal([2, 5], Scan(Scene).Select(finding => finding.Line));
    }

    private static IReadOnlyList<LiteralFinding> Scan(string scene) => SceneTextScanner.Scan(SampleFile, scene, Keys);
}
