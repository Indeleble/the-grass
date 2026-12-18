using System.Linq;
using TheGrass.Content;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Tests.Hosting;
using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>The selector built over the input profiles of the real data (herramientas-de-trazado 017p).</summary>
public sealed class ToolSelectorDataTests
{
    // CA-H017a0-3
    [Fact]
    public void BaseData_Profiles_BuildTheSelectorAndGiveEveryToolItsProfile()
    {
        var selector = new ToolSelector(new EmptyPlan(), new EmptyPlan(), BaseProfiles());

        Assert.Equal("no_tool", selector.ActiveProfile.Id);
        selector.Select(ToolKind.Roads);
        Assert.Equal("roads_draw", selector.ActiveProfile.Id);
        selector.Select(ToolKind.Terrain);
        Assert.Equal("terrain_level", selector.ActiveProfile.Id);
    }

    // CA-H017a0-1: with every tool the camera and the clock keep answering.
    [Fact]
    public void BaseData_EveryToolProfile_KeepsTheGlobalAndCameraContexts()
    {
        var profiles = BaseProfiles().Where(profile => profile.Id != "no_tool").ToList();

        Assert.Equal(10, profiles.Count);
        Assert.All(profiles, profile =>
        {
            Assert.Contains("global", profile.Contexts);
            Assert.Contains("camera", profile.Contexts);
        });
    }

    private static InputProfile[] BaseProfiles()
    {
        var data = BaseGameContent.Controls(BaseGameContent.LoadWithPresentation(RepositoryData.Find()));
        return [.. data.Profiles.Select(profile => new InputProfile(profile.Id, profile.Contexts))];
    }

    private sealed class EmptyPlan : IToolPlanSlot
    {
        public bool HasContent => false;

        public bool TryStepBack(bool undoesPoints) => false;

        public void ReleaseSelectionAndGesture()
        {
        }

        public void FinishStroke()
        {
        }
    }
}
