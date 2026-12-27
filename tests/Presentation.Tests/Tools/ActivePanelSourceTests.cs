using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story 088b2: the one panel shows the active tool and its buttons act on it.</summary>
public sealed class ActivePanelSourceTests
{
    private static readonly PanelPlanState Roads = new(
        new PlanSummary(2, 1, [], QueryFailed: false), false, true, true, false)
    {
        Queued = 3,
        Outcome = new TextKey("tools.status.roads_test"),
    };

    private static readonly PanelPlanState Terrain = new(null, true, true, false, true)
    {
        Queued = 1,
    };

    [Fact]
    public void With_terrain_active_a_change_in_the_roads_queue_shows_nothing_of_the_roads()
    {
        var turn = ActivePanelSource.Of(ToolKind.Terrain, Roads with { Queued = 4 }, Terrain);

        Assert.Equal(Terrain, turn.State);
        Assert.Equal(ToolKind.Terrain, turn.Buttons);
    }

    [Fact]
    public void With_roads_active_the_panel_shows_the_roads_and_the_buttons_go_to_them()
    {
        var turn = ActivePanelSource.Of(ToolKind.Roads, Roads, Terrain);

        Assert.Equal(Roads, turn.State);
        Assert.Equal(ToolKind.Roads, turn.Buttons);
    }

    // Story tools 145: the summary of the marks goes to the panel with the rest of the state of the roads.
    [Fact]
    public void With_roads_active_the_panel_shows_what_is_marked_to_be_erased()
    {
        var marked = Roads with { Erase = new EraseSummary(3, 30, 1) };

        var turn = ActivePanelSource.Of(ToolKind.Roads, marked, Terrain);

        Assert.Equal(new EraseSummary(3, 30, 1), turn.State.Erase);
    }

    [Fact]
    public void With_no_tool_open_the_panel_is_empty_and_the_buttons_go_to_nobody()
    {
        var turn = ActivePanelSource.Of(null, Roads, Terrain);

        Assert.Equal(PanelPlanState.Empty, turn.State);
        Assert.Null(turn.Buttons);
    }

    [Fact]
    public void Changing_tool_leaves_nothing_of_the_previous_one()
    {
        ActivePanelSource.Of(ToolKind.Roads, Roads, Terrain);

        var turn = ActivePanelSource.Of(ToolKind.Terrain, Roads, terrain: null);

        Assert.Equal(PanelPlanState.Empty, turn.State);
        Assert.Equal(ToolKind.Terrain, turn.Buttons);
    }

    [Fact]
    public void An_active_tool_with_no_source_shows_the_empty_state()
    {
        var turn = ActivePanelSource.Of(ToolKind.Roads, roads: null, Terrain);

        Assert.Equal(PanelPlanState.Empty, turn.State);
        Assert.Equal(ToolKind.Roads, turn.Buttons);
    }
}
