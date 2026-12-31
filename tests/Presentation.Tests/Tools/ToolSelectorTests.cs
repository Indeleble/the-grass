using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

public class ToolSelectorTests
{
    private readonly FakePlan _roads = new();
    private readonly FakePlan _terrain = new();
    private readonly ToolSelector _selector;

    public ToolSelectorTests() => _selector = new ToolSelector(_roads, _terrain, Profiles());

    [Fact]
    public void WithoutATool_TheProfileIsTheOneWithoutTools()
    {
        Assert.Null(_selector.Active);
        Assert.Equal("no_tool", _selector.ActiveProfile.Id);
    }

    [Theory]
    [InlineData(ToolKind.Roads, SubTool.Draw, "roads_draw")]
    [InlineData(ToolKind.Terrain, SubTool.Excavate, "terrain_excavate")]
    [InlineData(ToolKind.Ditches, SubTool.Ditch, "ditches_ditch")]
    public void ChoosingATool_ActivatesItsDefaultSubToolAndProfile(ToolKind tool, SubTool expected, string profile)
    {
        _selector.Select(tool);

        Assert.Equal(tool, _selector.Active);
        Assert.Equal(expected, _selector.ActiveSubTool);
        Assert.Equal(profile, _selector.ActiveProfile.Id);
    }

    [Fact]
    public void ChoosingASubTool_ChangesTheProfile()
    {
        _selector.Select(ToolKind.Terrain);

        Assert.True(_selector.SelectSubTool(3));

        Assert.Equal(SubTool.Fill, _selector.ActiveSubTool);
        Assert.Equal("terrain_fill", _selector.ActiveProfile.Id);
    }

    // CA-H152-1 and CA-H152-3: the only place that says it is the selector.
    [Theory]
    [InlineData(SubTool.Draw, true)]
    [InlineData(SubTool.Edit, true)]
    [InlineData(SubTool.Path, false)]
    [InlineData(SubTool.Footbridge, true)]
    [InlineData(SubTool.Level, false)]
    [InlineData(SubTool.Excavate, true)]
    [InlineData(SubTool.Fill, true)]
    [InlineData(SubTool.SlopedPlane, false)]
    [InlineData(SubTool.Terrace, false)]
    [InlineData(SubTool.Wall, true)]
    [InlineData(SubTool.Ditch, true)]
    public void ASubToolNotMadeYet_HasAReasonAndCannotBeChosen(SubTool subTool, bool available)
    {
        var tool = Enum.GetValues<ToolKind>().Single(kind => ToolSelector.SubToolsOf(kind).Contains(subTool));
        var number = ToolSelector.SubToolsOf(tool).ToList().IndexOf(subTool) + 1;
        _selector.Select(tool);
        var before = _selector.ActiveSubTool;

        Assert.Equal(available, ToolSelector.DisabledReasonOf(subTool) is null);
        Assert.Equal(available, _selector.HasSubTool(number));
        Assert.Equal(available, _selector.SelectSubTool(number));
        Assert.Equal(available ? subTool : before, _selector.ActiveSubTool);
    }

    [Fact]
    public void ChoosingASubToolNotMadeYet_TouchesNothing()
    {
        _selector.Select(ToolKind.Roads);

        _selector.SelectSubTool(3);

        Assert.Empty(_roads.Calls);
    }

    // CA-H108-1: the panel numbers its buttons from this list, so number n must be its n-th entry.
    [Fact]
    public void ChoosingNumberN_ActivatesTheNthSubToolOfThePublishedList()
    {
        foreach (var tool in Enum.GetValues<ToolKind>())
        {
            var published = ToolSelector.SubToolsOf(tool);
            _selector.Select(tool);

            Assert.NotEmpty(published);
            for (var number = 1; number <= published.Count; number++)
            {
                if (ToolSelector.DisabledReasonOf(published[number - 1]) is null)
                {
                    Assert.True(_selector.SelectSubTool(number));
                    Assert.Equal(published[number - 1], _selector.ActiveSubTool);
                }
            }

            Assert.False(_selector.HasSubTool(published.Count + 1));
        }
    }

    // A sub-tool in no list would have no button; one in two would have two.
    [Fact]
    public void EverySubTool_IsPublishedByExactlyOneTool()
    {
        var published = Enum.GetValues<ToolKind>().SelectMany(ToolSelector.SubToolsOf);

        Assert.Equal(Enum.GetValues<SubTool>(), published.Order());
    }

    [Fact]
    public void ChangingTool_OrLeaving_KeepsEachPlanAndSaysWhichArePending()
    {
        _selector.Select(ToolKind.Roads);
        _roads.HasContent = true;

        _selector.Select(ToolKind.Terrain);
        _selector.Exit();

        Assert.Null(_selector.Active);
        Assert.True(_selector.HasPendingPlan(ToolKind.Roads));
        Assert.False(_selector.HasPendingPlan(ToolKind.Terrain));
        Assert.DoesNotContain("finish", _roads.Calls);
    }

    [Fact]
    public void ChangingTool_CancelsTheGestureAndTheSelection()
    {
        _selector.Select(ToolKind.Roads);

        _selector.Select(ToolKind.Terrain);

        Assert.Equal(["release"], _roads.Calls);
    }

    [Fact]
    public void EachTool_RemembersItsSubToolAndOptions()
    {
        _selector.Select(ToolKind.Roads);
        _selector.SelectSubTool(2);
        _selector.Options(ToolKind.Roads).Magnet = false;

        _selector.Select(ToolKind.Terrain);
        _selector.Options(ToolKind.Terrain).RespectRoads = false;
        _selector.Select(ToolKind.Roads);

        Assert.Equal(SubTool.Edit, _selector.ActiveSubTool);
        Assert.False(_selector.Options(ToolKind.Roads).Magnet);
        Assert.False(_selector.Options(ToolKind.Terrain).RespectRoads);
    }

    [Fact]
    public void OpeningAToolAfterLeaving_TurnsTheMagnetAndRespectRoadsOnAgain()
    {
        _selector.Select(ToolKind.Terrain);
        _selector.SelectSubTool(2);
        _selector.Options(ToolKind.Terrain).RespectRoads = false;
        _selector.Options(ToolKind.Roads).Magnet = false;

        _selector.Exit();
        _selector.Select(ToolKind.Terrain);

        Assert.True(_selector.Options(ToolKind.Terrain).RespectRoads);
        Assert.True(_selector.Options(ToolKind.Roads).Magnet);
        Assert.Equal(SubTool.Excavate, _selector.ActiveSubTool);
    }

    [Fact]
    public void ChangingSubTool_ReleasesCancelsAndFinishesTheStroke()
    {
        _selector.Select(ToolKind.Roads);

        _selector.SelectSubTool(2);

        Assert.Equal(["release", "finish"], _roads.Calls);
    }

    [Fact]
    public void ChoosingTheSubToolAlreadyActive_TouchesNothing()
    {
        _selector.Select(ToolKind.Roads);

        _selector.SelectSubTool(1);
        _selector.Select(ToolKind.Roads);

        Assert.Empty(_roads.Calls);
    }

    [Fact]
    public void EscapeWithNothingToDo_LeavesTheTool()
    {
        _selector.Select(ToolKind.Roads);

        _selector.Back(BackTrigger.Escape);

        Assert.Null(_selector.Active);
    }

    [Fact]
    public void EscapeWithSomethingToDo_StaysInTheTool()
    {
        _selector.Select(ToolKind.Roads);
        _roads.StepsBack = 1;

        _selector.Back(BackTrigger.Escape);

        Assert.Equal(ToolKind.Roads, _selector.Active);
    }

    // CA-H081b-1 (rewrites CA-H011-4): the right click undoes points like Escape, but never leaves the tool.
    [Fact]
    public void RightClick_UndoesPointsLikeEscape()
    {
        _selector.Select(ToolKind.Roads);
        _roads.StepsBack = 1;

        _selector.Back(BackTrigger.RightClick);

        Assert.Equal(ToolKind.Roads, _selector.Active);
        Assert.Equal(["back"], _roads.Calls);
    }

    [Fact]
    public void RightClickWithNothingToDo_NeverLeavesTheTool()
    {
        _selector.Select(ToolKind.Roads);

        _selector.Back(BackTrigger.RightClick);

        Assert.Equal(ToolKind.Roads, _selector.Active);
    }

    [Theory]
    [InlineData(ToolKind.Roads, 2, true)]
    [InlineData(ToolKind.Roads, 5, false)]
    [InlineData(ToolKind.Terrain, 3, true)]
    [InlineData(ToolKind.Terrain, 7, false)]
    [InlineData(ToolKind.Terrain, 0, false)]
    public void ASubToolExists_OnlyWithinTheActiveTool(ToolKind tool, int number, bool exists)
    {
        _selector.Select(tool);
        var before = _selector.ActiveSubTool;

        Assert.Equal(exists, _selector.HasSubTool(number));
        if (!exists)
        {
            Assert.False(_selector.SelectSubTool(number));
            Assert.Equal(before, _selector.ActiveSubTool);
        }
    }

    [Fact]
    public void AnActionOfAMissingSubTool_PassesItsInputToTheLevelBelow()
    {
        var resolver = new ActionResolver(
            new ActionCatalogue(
                [new("sub_tool_5"), new("below")],
                [new("tools", 3), new("global", 1)],
                [new("test", ["tools", "global"])],
                new HashSet<string> { "F5" }),
            [new InputBinding("sub_tool_5", "tools", "F5"), new InputBinding("below", "global", "F5")],
            new HashSet<string>());
        _selector.Select(ToolKind.Roads);

        var found = resolver.TryResolve(
            new InputProfile("test", ["tools", "global"]), new KeyPress("F5", string.Empty, KeyModifiers.None),
            InputGesture.Press, new SubToolCondition(_selector), out var action);

        Assert.True(found);
        Assert.Equal("below", action);
    }

    [Theory]
    [InlineData("roads_edit")]
    [InlineData("ditches_ditch")]
    public void AMissingProfile_IsRejected(string absent)
    {
        var incomplete = Profiles().Where(profile => profile.Id != absent).ToList();

        var error = Assert.Throws<ArgumentException>(() => new ToolSelector(_roads, _terrain, incomplete));

        Assert.Contains(absent, error.Message, StringComparison.Ordinal);
    }

    // Story obras-hidraulicas 015c.
    [Fact]
    public void Ditches_HaveOneSubTool() =>
        Assert.Equal([SubTool.Ditch], ToolSelector.SubToolsOf(ToolKind.Ditches));

    [Fact]
    public void ChoosingAndLeavingDitches_TouchesNeitherThePlansNorTheOptionsOfTheOthers()
    {
        var ditches = new FakePlan();
        var selector = new ToolSelector(_roads, _terrain, Profiles(), ditches);
        selector.Select(ToolKind.Roads);
        selector.SelectSubTool(2);
        selector.Select(ToolKind.Terrain);
        selector.SelectSubTool(3);
        selector.Select(ToolKind.Ditches);
        _roads.Calls.Clear();
        _terrain.Calls.Clear();

        selector.Back(BackTrigger.RightClick);
        selector.Back(BackTrigger.Escape);

        Assert.Null(selector.Active);
        Assert.Empty(_roads.Calls);
        Assert.Empty(_terrain.Calls);
        Assert.Equal(["back", "back", "release"], ditches.Calls);
        Assert.Equal(SubTool.Edit, selector.Options(ToolKind.Roads).SubTool);
        Assert.Equal(SubTool.Fill, selector.Options(ToolKind.Terrain).SubTool);
    }

    [Fact]
    public void TheDitchPlan_IsItsOwnAndStaysAfterLeaving()
    {
        var ditches = new FakePlan { HasContent = true };
        var selector = new ToolSelector(_roads, _terrain, Profiles(), ditches);

        selector.Select(ToolKind.Ditches);
        selector.Select(ToolKind.Roads);
        selector.Exit();

        Assert.True(selector.HasPendingPlan(ToolKind.Ditches));
        Assert.False(selector.HasPendingPlan(ToolKind.Roads));
        Assert.False(selector.HasPendingPlan(ToolKind.Terrain));
        Assert.Equal(["release"], ditches.Calls);
    }

    [Fact]
    public void DitchOptions_AreTheirOwnAndItsSafeguardsComeBackOnLeaving()
    {
        _selector.Select(ToolKind.Ditches);
        _selector.Options(ToolKind.Ditches).Magnet = false;

        Assert.True(_selector.Options(ToolKind.Roads).Magnet);
        Assert.True(_selector.Options(ToolKind.Terrain).Magnet);
        _selector.Exit();
        Assert.True(_selector.Options(ToolKind.Ditches).Magnet);
    }

    [Fact]
    public void WithoutADitchPlan_ThereIsNothingPendingNorToStepBackFrom()
    {
        _terrain.HasContent = true;
        _selector.Select(ToolKind.Ditches);

        Assert.False(_selector.HasPendingPlan(ToolKind.Ditches));
        _selector.Back(BackTrigger.Escape);

        Assert.Null(_selector.Active);
        Assert.Empty(_terrain.Calls);
    }

    private static readonly string[] ProfileIds =
    [
        "no_tool", "roads_draw", "roads_edit", "roads_path", "roads_footbridge", "terrain_level",
        "terrain_excavate", "terrain_fill", "terrain_sloped_plane", "terrain_terrace", "terrain_wall",
        "ditches_ditch",
    ];

    private static List<InputProfile> Profiles() => [.. ProfileIds.Select(id => new InputProfile(id, [id]))];

    private sealed class SubToolCondition(ToolSelector selector) : IActionConditions
    {
        public bool IsMet(string action) => action != "sub_tool_5" || selector.HasSubTool(5);
    }

    private sealed class FakePlan : IToolPlanSlot
    {
        public List<string> Calls { get; } = [];

        public int StepsBack { get; set; }

        public bool HasContent { get; set; }

        public bool TryStepBack()
        {
            Calls.Add("back");
            return StepsBack-- > 0;
        }

        public void ReleaseSelectionAndGesture() => Calls.Add("release");

        public void FinishStroke() => Calls.Add("finish");
    }
}
