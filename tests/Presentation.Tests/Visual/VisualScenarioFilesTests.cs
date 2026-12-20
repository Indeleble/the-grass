using System;
using System.IO;
using System.Linq;
using TheGrass.Presentation.Tests.Text;
using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Visual;

/// <summary>The real files of the visual check are valid, so a broken one fails here and not when the game is launched.</summary>
public class VisualScenarioFilesTests
{
    private static readonly string VisualFolder = Path.Combine(LocaleData.RepositoryRoot(), "tests", "visual");

    private static readonly PlanStateSnapshot Empty = new([], [], null);

    [Fact]
    public void TheScenariosFile_IsValid()
    {
        RoadScenarioSet.Read(File.ReadAllText(Path.Combine(VisualFolder, "escenarios.jsonc")));
    }

    // CA-H064-2: the cases the story names.
    [Theory]
    [InlineData("bend_030")]
    [InlineData("bend_150")]
    [InlineData("bend_sharp_015")]
    [InlineData("crossing")]
    [InlineData("crossing_on_slope")]
    [InlineData("end_on_node")]
    [InlineData("parallel_close")]
    [InlineData("too_short")]
    [InlineData("long_road")]
    [InlineData("near_river")]
    [InlineData("undo")]
    [InlineData("discard")]
    public void TheScenariosFile_CoversTheCase(string id)
    {
        var set = RoadScenarioSet.Read(File.ReadAllText(Path.Combine(VisualFolder, "escenarios.jsonc")));

        Assert.Contains(id, set.Scenarios.Select(scenario => scenario.Id));
    }

    // Request 8 of the user (2026-12-20): at least 8 complex scenarios, every stroke of 9 to 14 points, each captured
    // again under the tilted camera of the game.
    [Fact]
    public void TheComplexFamily_HasLongStrokesAndASecondTiltedCapture()
    {
        var complex = RoadScenarioSet.Read(File.ReadAllText(Path.Combine(VisualFolder, "escenarios.jsonc")))
            .Scenarios.Where(scenario => scenario.Id.StartsWith("complex_", StringComparison.Ordinal)).ToList();

        Assert.True(complex.Count >= 8, $"{complex.Count} complex scenarios");
        foreach (var scenario in complex)
        {
            Assert.True(scenario.SecondCamera is { PitchDeg: < 90 }, $"{scenario.Id}: no tilted second camera");
            Assert.All(StrokeLengths(scenario), points => Assert.InRange(points, 9, 14));
        }
    }

    private static int[] StrokeLengths(RoadScenario scenario)
    {
        var lengths = new System.Collections.Generic.List<int> { 0 };
        foreach (var step in scenario.Steps)
        {
            if (step.Kind == ScenarioStepKind.Finish)
            {
                lengths.Add(0);
            }
            else if (step.Kind is ScenarioStepKind.Click or ScenarioStepKind.DoubleClick)
            {
                lengths[^1]++;
            }
        }

        return [.. lengths.Where(points => points > 0)];
    }

    [Fact]
    public void EveryExpectation_IsReadableAndNamesAScenario()
    {
        var ids = RoadScenarioSet.Read(File.ReadAllText(Path.Combine(VisualFolder, "escenarios.jsonc")))
            .Scenarios.Select(scenario => scenario.Id).ToHashSet(StringComparer.Ordinal);

        foreach (var file in Directory.GetFiles(Path.Combine(VisualFolder, "esperado"), "*.json"))
        {
            Assert.Contains(Path.GetFileNameWithoutExtension(file), ids);
            Assert.DoesNotContain(PlanStateDump.Mismatches(Empty, File.ReadAllText(file)), line => line.StartsWith("unknown", StringComparison.Ordinal));
        }
    }
}
