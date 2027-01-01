using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Roads;
using Xunit;
using static TheGrass.Presentation.Tests.Tools.RoadEditNetwork;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 141b: how long the reason next to the cursor lasts. A point of the screen is that metre of the ground.</summary>
public class RoadEditReasonTests
{
    private readonly RoadEditScene _scene = new();
    private readonly RoadEditReason _reason;

    public RoadEditReasonTests()
    {
        _reason = new(_scene.Selector, _scene.Plan, _scene.Edit, _scene.Input);
        _scene.Input.Refused += _reason.Say;
    }

    [Fact]
    public void WithNothingSaid_ThereIsNoReason() => Assert.Null(FrameAt(40, 50));

    // CA-H141b-1: along the same section the highlight and the reason stay.
    [Fact]
    public void WithNothingSelected_LastsAlongTheSectionItSpeaksOf()
    {
        TwoSectionsBeingDismantled();

        _scene.Input.Delete(new(40, 50));

        Assert.Equal(RoadEditReasons.NotErasable, FrameAt(40, 50));
        Assert.Equal(RoadEditReasons.NotErasable, FrameAt(35, 50));
    }

    // CA-H141b-1: what the key acts on is the section, not the whole road, and that is what is highlighted.
    [Fact]
    public void WithNothingSelected_EndsOnAnotherSectionOfTheSameRoad()
    {
        var (west, east) = OneRoadOfTwoSections();
        _scene.Plan.PlacePoint(1, 1);
        FrameAt(40, 50);
        var highlighted = _scene.Sight.Highlighted;
        _scene.Input.Delete(new(40, 50));
        Assert.Equal(RoadEditReasons.PendingStrokes, FrameAt(40, 50));

        var said = FrameAt(60, 50);

        Assert.Equal(SectionOf(west), highlighted);
        Assert.Equal(SectionOf(east), _scene.Sight.Highlighted);
        Assert.Equal(SectionOf(east), _scene.Input.Target);
        Assert.Null(said);
    }

    // CA-H141b-1: the key acts where the cursor is, even if no frame has been drawn there yet.
    [Fact]
    public void SaidBeforeTheFrameOfThatCursor_IsStillSaidInIt()
    {
        TwoSectionsBeingDismantled();
        FrameAt(40, 90);

        _scene.Input.Delete(new(40, 50));

        Assert.Equal(RoadEditReasons.NotErasable, FrameAt(40, 50));
    }

    // CA-H141b-2: with something selected the cursor does not matter.
    [Fact]
    public void WithSomethingSelected_LastsWhereverTheCursorGoes_UntilTheSelectionChanges()
    {
        OneRoadOfTwoSections();
        _scene.Input.Click(new(40, 50));
        _scene.Input.Delete(new(40, 50));

        Assert.Equal(RoadEditReasons.WholeRoad, FrameAt(60, 50));
        Assert.Equal(RoadEditReasons.WholeRoad, FrameAt(40, 90));

        _scene.Input.Click(new(40, 50));

        Assert.Null(FrameAt(40, 50));
    }

    // CA-H141b-3
    [Fact]
    public void Ends_WhenTheSubToolChanges_AndDoesNotComeBack()
    {
        _scene.Input.Delete(new(40, 90));
        Assert.Equal(RoadEditReasons.NothingThere, FrameAt(40, 90));

        _scene.Selector.SelectSubTool(1);
        Assert.Null(FrameAt(40, 90));
        _scene.Selector.SelectSubTool(2);

        Assert.Null(FrameAt(40, 90));
    }

    // CA-H141b-3
    [Fact]
    public void Ends_WhenThePlanChanges()
    {
        _scene.Road();
        _scene.Plan.PlacePoint(1, 1);
        _scene.Input.Delete(new(40, 50));
        Assert.Equal(RoadEditReasons.PendingStrokes, FrameAt(40, 50));

        _scene.Plan.PlacePoint(10, 10);

        Assert.Null(FrameAt(40, 50));
    }

    // CA-H141b-3: in Draw there is nothing to delete under the cursor, so only the marks end it.
    [Fact]
    public void InDraw_LastsWhereverTheCursorGoes_UntilTheMarksChange()
    {
        _scene.Road();
        _scene.Input.Delete(new(40, 50));
        _scene.Selector.SelectSubTool(1);
        _reason.Say(RoadEditReasons.MarksPending);

        Assert.Equal(RoadEditReasons.MarksPending, FrameAt(40, 90));
        Assert.Equal(RoadEditReasons.MarksPending, FrameAt(40, 50));

        _scene.Edit.Undo();

        Assert.Null(FrameAt(40, 50));
    }

    private string? FrameAt(float x, float z)
    {
        _scene.Input.Hover(new(x, z));
        return _reason.Frame();
    }

    // What cannot be erased, on the two sides of a node.
    private void TwoSectionsBeingDismantled()
    {
        var middle = _scene.World.Node(50, 50);
        var west = _scene.World.Built(_scene.World.Node(30, 50), middle, Footbridge);
        var east = _scene.World.Built(middle, _scene.World.Node(70, 50), Footbridge);
        _scene.World.Network.Transition(west, RoadSectionState.Dismantling);
        _scene.World.Network.Transition(east, RoadSectionState.Dismantling);
        _scene.Publish();
    }

    private (RoadSectionId West, RoadSectionId East) OneRoadOfTwoSections()
    {
        var sections = _scene.World.RoadOfTwoSections();
        _scene.Publish();
        return sections;
    }
}
