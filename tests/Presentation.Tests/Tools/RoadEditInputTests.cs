using System;
using System.Collections.Generic;
using System.Numerics;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Roads;
using Xunit;
using static TheGrass.Presentation.Tests.Tools.RoadEditNetwork;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 140: the click, the delete key and Enter in Edit. A point of the screen is that metre of the ground; the scale is apart.</summary>
public class RoadEditInputTests
{
    private readonly RoadEditScene _scene = new();

    // CA-H140-1: 8 px at half a metre per pixel are 4 m, and the road is 1 m to each side.
    [Theory]
    [InlineData(0.5, 55.0f, RoadSelectionKind.Road)]
    [InlineData(0.5, 55.01f, RoadSelectionKind.None)]
    [InlineData(1.0, 59.0f, RoadSelectionKind.Road)]
    [InlineData(1.0, 59.01f, RoadSelectionKind.None)]
    public void Click_ReachesAsFarAsTheSelectionRadiusOnTheGround(double metresPerPixel, float z, RoadSelectionKind kind)
    {
        _scene.Road();
        _scene.MetresPerPixel = metresPerPixel;

        Assert.True(_scene.Input.Click(new(40, z)));

        Assert.Equal(kind, _scene.Sight.Selected.Kind);
    }

    // CA-H140-1: the click knows what is selected, so the second one takes the section; a double click is two.
    [Fact]
    public void TwoClicksOnARoad_SelectTheRoadAndThenTheSection()
    {
        var section = _scene.Road();

        _scene.Input.Click(new(40, 50));
        Assert.Equal(RoadSelectionKind.Road, _scene.Sight.Selected.Kind);
        _scene.Input.Click(new(40, 50));

        Assert.Equal(SectionOf(section), _scene.Sight.Selected);
    }

    // CA-H140-1
    [Fact]
    public void Click_OutsideEdit_IsNotTaken()
    {
        _scene.Road();
        _scene.Selector.SelectSubTool(1);

        Assert.False(_scene.Input.Click(new(40, 50)));
        Assert.Equal(default, _scene.Sight.Selected);
    }

    // CA-H140-1
    [Fact]
    public void Click_OverNoGround_KeepsTheSelection()
    {
        _scene.Road();
        _scene.Input.Click(new(40, 50));
        _scene.NoGround = true;

        Assert.True(_scene.Input.Click(new(40, 50)));

        Assert.Equal(RoadSelectionKind.Road, _scene.Sight.Selected.Kind);
    }

    // CA-H140-2, and story tools 161: with nothing selected, the section the delete key would mark.
    [Fact]
    public void Hover_HighlightsWithoutSelecting()
    {
        var section = _scene.Road();

        _scene.Input.Hover(new(40, 50));
        Assert.Equal(SectionOf(section), _scene.Sight.Highlighted);
        Assert.Equal(default, _scene.Sight.Selected);

        _scene.Input.Click(new(40, 50));
        _scene.Input.Hover(new(40, 50));

        Assert.Equal(SectionOf(section), _scene.Sight.Highlighted);
        Assert.Equal(RoadSelectionKind.Road, _scene.Sight.Selected.Kind);
    }

    // Story tools 161: on a section, and within reach of the node where three meet.
    [Theory]
    [InlineData(50, 57)]
    [InlineData(50, 52)]
    [InlineData(47, 50)]
    public void Hover_WithNothingSelected_HighlightsWhatDeleteMarks(float x, float z)
    {
        _scene.Tee();
        _scene.Input.Hover(new(x, z));
        var highlighted = _scene.Sight.Highlighted;

        _scene.Input.Delete(new(x, z));

        Assert.Equal(RoadSelectionKind.Section, highlighted.Kind);
        Assert.Equal([highlighted.Id], _scene.Edit.Marked);
    }

    // CA-H140-2
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Hover_WithNoCursorOrOutsideEdit_HighlightsNothing(bool noCursor)
    {
        _scene.Road();
        _scene.Input.Hover(new(40, 50));
        if (!noCursor)
        {
            _scene.Selector.SelectSubTool(1);
        }

        _scene.Input.Hover(noCursor ? null : new ScreenPoint(40, 50));

        Assert.Equal(default, _scene.Sight.Highlighted);
    }

    // CA-H140-2: with the cursor still, the highlight comes back after being let go and follows the network.
    [Fact]
    public void Hover_WithTheCursorStill_FollowsWhatChangesUnderIt()
    {
        var section = _scene.World.Planned(_scene.World.Node(30, 50), _scene.World.Node(50, 50));
        _scene.Publish();
        _scene.Input.Hover(new(40, 50));
        _scene.Sight.TryRelease();

        _scene.Input.Hover(new(40, 50));
        Assert.Equal(SectionOf(section), _scene.Sight.Highlighted);

        _scene.World.Network.Transition(section, RoadSectionState.Cancelled);
        _scene.Publish();
        _scene.Input.Hover(new(40, 50));

        Assert.Equal(default, _scene.Sight.Highlighted);
    }

    // CA-H140-3
    [Fact]
    public void Delete_MarksWhatIsSelected_AndNotWhatIsUnderTheCursor()
    {
        var tee = _scene.Tee();
        _scene.Input.Click(new(55, 50));
        _scene.Input.Click(new(55, 50));

        Assert.True(_scene.Input.Delete(new(50, 57)));

        Assert.Equal(Ids(tee.East), _scene.Edit.Marked);
        Assert.Empty(_scene.Refusals);
    }

    // CA-H140-3
    [Fact]
    public void Delete_WithNothingSelected_MarksTheSectionUnderTheCursor()
    {
        var tee = _scene.Tee();

        _scene.Input.Delete(new(50, 57));

        Assert.Equal(Ids(tee.South), _scene.Edit.Marked);
    }

    // CA-H140-3
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Delete_WithNothingSelectedNorUnderTheCursor_SaysSo(bool noCursor)
    {
        _scene.Road();

        _scene.Input.Delete(noCursor ? null : new ScreenPoint(40, 90));

        Assert.Equal([RoadEditReasons.NothingThere], _scene.Refusals);
    }

    // CA-H140-3
    [Fact]
    public void Delete_OnANodeOfTwoBranches_SaysWhy()
    {
        var corner = _scene.World.Node(40, 40);
        _scene.World.Built(_scene.World.Node(30, 40), corner);
        _scene.World.Built(corner, _scene.World.Node(40, 30));
        _scene.Publish();
        _scene.Input.Click(new(40, 40));

        _scene.Input.Delete(null);

        Assert.Equal([RoadEditReasons.TwoBranchNode], _scene.Refusals);
    }

    // CA-H140-3
    [Fact]
    public void Delete_OnAWholeRoad_SaysWhy()
    {
        _scene.Road();
        _scene.Input.Click(new(40, 50));

        _scene.Input.Delete(null);

        Assert.Equal([RoadEditReasons.WholeRoad], _scene.Refusals);
    }

    // CA-H140-3
    [Fact]
    public void Delete_OnWhatCannotBeErased_SaysWhy()
    {
        var section = _scene.World.Built(_scene.World.Node(30, 50), _scene.World.Node(50, 50), Footbridge);
        _scene.World.Network.Transition(section, RoadSectionState.Dismantling);
        _scene.Publish();

        _scene.Input.Delete(new(40, 50));

        Assert.Equal([RoadEditReasons.NotErasable], _scene.Refusals);
    }

    // CA-H140-3
    [Fact]
    public void Delete_WithStrokesNotConfirmed_SaysWhy()
    {
        _scene.Road();
        _scene.Plan.PlacePoint(1, 1);

        _scene.Input.Delete(new(40, 50));

        Assert.Equal([RoadEditReasons.PendingStrokes], _scene.Refusals);
        Assert.Empty(_scene.Edit.Marked);
    }

    // CA-H140-3
    [Fact]
    public void Delete_OutsideEdit_IsNotTaken()
    {
        _scene.Road();
        _scene.Selector.SelectSubTool(1);

        Assert.False(_scene.Input.Delete(new(40, 50)));
        Assert.Empty(_scene.Edit.Marked);
    }

    // CA-H140-5
    [Fact]
    public void Enter_AsksToConfirm_AndSendsNothing()
    {
        _scene.Road();
        _scene.Input.Delete(new(40, 50));
        var asked = 0;
        _scene.Input.ConfirmRequested += () => asked++;

        Assert.True(_scene.Input.Confirm());

        Assert.Equal(1, asked);
        Assert.Empty(_scene.Inbox.Submitted);
        Assert.Single(_scene.Edit.Marked);
    }

    // CA-H140-5
    [Fact]
    public void Enter_OutsideEdit_IsNotTaken()
    {
        _scene.Selector.SelectSubTool(1);
        var asked = 0;
        _scene.Input.ConfirmRequested += () => asked++;

        Assert.False(_scene.Input.Confirm());
        Assert.Equal(0, asked);
    }

    // CA-H140-6
    [Fact]
    public void DrawWithMarksPending_PlacesNoPoint_AndSaysWhy()
    {
        _scene.Road();
        _scene.Input.Delete(new(40, 50));
        _scene.Selector.SelectSubTool(1);
        var draw = Draw(out var refusals);

        Assert.True(draw.Click(new(10, 10), doubleClick: false));

        Assert.Equal(PlanState.Empty, _scene.Plan.State);
        Assert.Equal([RoadEditReasons.MarksPending], refusals);
    }

    // CA-H140-6
    [Fact]
    public void DrawWithoutMarks_PlacesThePoint()
    {
        _scene.Selector.SelectSubTool(1);
        var draw = Draw(out var refusals);

        draw.Click(new(10, 10), doubleClick: false);

        Assert.Single(_scene.Plan.CurrentStroke);
        Assert.Empty(refusals);
    }

    // CA-H140-6: marks only stop new points; the click on the last point asks to confirm and places none (081a).
    [Fact]
    public void DrawWithMarksPending_ClickOnTheLastPoint_StillAsksToConfirm()
    {
        _scene.Road();
        _scene.Input.Delete(new(40, 50));
        _scene.Selector.SelectSubTool(1);
        var draw = Draw(
            out var refusals,
            (_, _) => new MagnetResult(new(10_000, 10_000), default, MagnetTarget.None) { OnLastPoint = true });
        var asked = 0;
        draw.ConfirmRequested += () => asked++;

        draw.Click(new(10, 10), doubleClick: false);

        Assert.Equal(1, asked);
        Assert.Empty(refusals);
    }

    // CA-H140-6: with the magnet too, a new point is refused.
    [Fact]
    public void DrawWithMarksPending_ResolvedElsewhere_PlacesNoPoint_AndSaysWhy()
    {
        _scene.Road();
        _scene.Input.Delete(new(40, 50));
        _scene.Selector.SelectSubTool(1);
        var draw = Draw(out var refusals, (_, _) => new MagnetResult(new(10_000, 10_000), default, MagnetTarget.None));

        draw.Click(new(10, 10), doubleClick: false);

        Assert.Equal(PlanState.Empty, _scene.Plan.State);
        Assert.Equal([RoadEditReasons.MarksPending], refusals);
    }

    private RoadToolInput Draw(out List<string> refusals, Func<ScreenPoint, Vector3, MagnetResult>? resolvePoint = null)
    {
        var draw = new RoadToolInput(
            _scene.Selector, _scene.Plan, point => new Vector3(point.X, 0, point.Y), resolvePoint)
        {
            ErasuresPending = () => _scene.Edit.Marked.Count > 0,
        };
        var told = new List<string>();
        draw.Refused += told.Add;
        refusals = told;
        return draw;
    }
}
