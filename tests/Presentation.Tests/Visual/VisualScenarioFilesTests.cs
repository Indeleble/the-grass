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
