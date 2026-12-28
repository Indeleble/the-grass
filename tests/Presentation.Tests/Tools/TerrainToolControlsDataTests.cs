using System.Linq;
using TheGrass.Content;
using TheGrass.Game.Valley;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Tests.Hosting;
using TheGrass.Presentation.Tests.Support;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 088a: the keys of the height and of the width of the stroke in the real controls.</summary>
public sealed class TerrainToolControlsDataTests
{
    private static readonly ConvertedControls Controls =
        ControlsDataConversion.Convert(BaseGameContent.Controls(BaseGameContent.LoadWithPresentation(RepositoryData.Find())));

    private static readonly ActionResolver Resolver = new(Controls.Catalogue, Controls.Bindings, Controls.MovementKeys);

    [Fact]
    public void BaseData_ToolsContext_IsLevelThree()
    {
        Assert.Equal(3, Controls.Catalogue.Contexts.Single(context => context.Id == "tools").Level);
    }

    [Theory]
    [InlineData("terrain_excavate")]
    [InlineData("terrain_fill")]
    [InlineData("terrain_wall")]
    public void BaseData_TerrainProfilesOfH3_HaveTheToolsContext(string profile)
    {
        Assert.Contains("tools", Profile(profile).Contexts);
    }

    [Theory]
    [InlineData("PageUp", KeyModifiers.None, InputGesture.Press, "height_step_up")]
    [InlineData("PageDown", KeyModifiers.None, InputGesture.Press, "height_step_down")]
    [InlineData("PageUp", KeyModifiers.Ctrl, InputGesture.Press, "stroke_width_up")]
    [InlineData("PageDown", KeyModifiers.Ctrl, InputGesture.Press, "stroke_width_down")]
    [InlineData("mouse_wheel", KeyModifiers.Ctrl, InputGesture.Wheel, "stroke_width_wheel")]
    [InlineData("mouse_wheel", KeyModifiers.None, InputGesture.Wheel, "zoom_wheel")]
    public void BaseData_Excavate_ResolvesTheKeysOfTheTools(string input, KeyModifiers modifiers, InputGesture gesture, string expected)
    {
        Assert.True(Resolver.TryResolve(Profile("terrain_excavate"), new KeyPress(input, string.Empty, modifiers), gesture, Always.Met, out var action));
        Assert.Equal(expected, action);
    }

    [Fact]
    public void BaseData_NoTool_PageUpDoesNothing()
    {
        Assert.False(Resolver.TryResolve(Profile("no_tool"), new KeyPress("PageUp", string.Empty), InputGesture.Press, Always.Met, out _));
    }

    /// <summary>Story tools 088d3b3 (CA-25e): the key answers whatever the sub-tool of the terrain tool.</summary>
    [Theory]
    [InlineData("terrain_level")]
    [InlineData("terrain_excavate")]
    [InlineData("terrain_fill")]
    [InlineData("terrain_sloped_plane")]
    [InlineData("terrain_terrace")]
    [InlineData("terrain_wall")]
    public void BaseData_TerrainProfiles_CtrlShiftZCancelsTheLastOrder(string profile)
    {
        var press = new KeyPress("KeyZ", "z", KeyModifiers.Ctrl | KeyModifiers.Shift);

        Assert.True(Resolver.TryResolve(Profile(profile), press, InputGesture.Press, Always.Met, out var action));
        Assert.Equal("cancel_last_order", action);
        Assert.Equal("tools", Controls.Bindings.Single(binding => binding.Action == action).Context);
    }

    [Theory]
    [InlineData("no_tool")]
    [InlineData("roads_draw")]
    [InlineData("roads_edit")]
    [InlineData("roads_path")]
    [InlineData("roads_footbridge")]
    public void BaseData_OutsideTheTerrainTool_CtrlShiftZDoesNothing(string profile)
    {
        var press = new KeyPress("KeyZ", "z", KeyModifiers.Ctrl | KeyModifiers.Shift);

        Assert.False(Resolver.TryResolve(Profile(profile), press, InputGesture.Press, Always.Met, out _));
    }

    /// <summary>Story tools 088d3b4 (camera and controls, rule 20): a Ctrl combination is named by its letter.</summary>
    [Theory]
    [InlineData("KeyW", "z", true)] // AZERTY
    [InlineData("KeyZ", "w", false)] // AZERTY
    [InlineData("KeyY", "z", true)] // QWERTZ
    [InlineData("KeyZ", "y", false)] // QWERTZ
    public void BaseData_CtrlShiftZ_FollowsTheLetterOfTheLayout(string physicalKey, string letter, bool cancels)
    {
        var press = new KeyPress(physicalKey, letter, KeyModifiers.Ctrl | KeyModifiers.Shift);

        Resolver.TryResolve(Profile("terrain_excavate"), press, InputGesture.Press, Always.Met, out var action);

        Assert.Equal(cancels, action == "cancel_last_order");
    }

    private static InputProfile Profile(string id) => Controls.Catalogue.Profiles.Single(profile => profile.Id == id);
}
