using System.Linq;
using TheGrass.Content;
using TheGrass.Game.Valley;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Tests.Hosting;
using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 045: the keys of the magnet in the real controls (camera and controls, rules 16 and 19).</summary>
public sealed class RoadMagnetControlsDataTests
{
    private static readonly ConvertedControls Controls =
        ControlsDataConversion.Convert(BaseGameContent.Controls(BaseGameContent.LoadWithPresentation(RepositoryData.Find())));

    private static readonly ActionResolver Resolver = new(Controls.Catalogue, Controls.Bindings, Controls.MovementKeys);

    // CA-H045-3: the draw context is of level 4 and is in the profile of Trazar only.
    [Fact]
    public void BaseData_DrawContext_IsLevelFourInTheProfileOfTrazar()
    {
        var draw = Controls.Catalogue.Contexts.Single(context => context.Id == "draw");

        Assert.Equal(4, draw.Level);
        Assert.Contains("draw", Profile("roads_draw").Contexts);
        Assert.DoesNotContain("draw", Profile(ToolSelector.NoToolProfileId).Contexts);
    }

    // CA-H045-3: I toggles the magnet with Trazar open.
    [Fact]
    public void BaseData_KeyI_TogglesTheMagnetInTrazar()
    {
        Assert.True(Resolver.TryResolve(Profile("roads_draw"), new KeyPress("KeyI", "i"), InputGesture.Press, Always.Met, out var action));
        Assert.Equal(RoadMagnetCursor.ToggleAction, action);
    }

    // CA-H045-3: either Alt held suspends the magnet; Alt is an input, not a modifier.
    [Theory]
    [InlineData("AltLeft")]
    [InlineData("AltRight")]
    public void BaseData_AltHeld_SuspendsTheMagnetInTrazar(string alt)
    {
        Assert.Contains(alt, Controls.Catalogue.KnownInputs);
        Assert.True(Resolver.TryResolve(Profile("roads_draw"), new KeyPress(alt, string.Empty), InputGesture.Hold, Always.Met, out var action));
        Assert.Equal(RoadMagnetCursor.SuspendAction, action);
    }

    // CA-H045-3: with no tool the keys of the magnet do nothing.
    [Fact]
    public void BaseData_NoTool_TheKeysOfTheMagnetDoNothing()
    {
        var noTool = Profile(ToolSelector.NoToolProfileId);

        Assert.False(Resolver.TryResolve(noTool, new KeyPress("KeyI", "i"), InputGesture.Press, Always.Met, out _));
        Assert.False(Resolver.TryResolve(noTool, new KeyPress("AltLeft", string.Empty), InputGesture.Hold, Always.Met, out _));
    }

    private static InputProfile Profile(string id) => Controls.Catalogue.Profiles.Single(profile => profile.Id == id);

    private sealed class Always : IActionConditions
    {
        public static readonly Always Met = new();

        public bool IsMet(string action) => true;
    }
}
