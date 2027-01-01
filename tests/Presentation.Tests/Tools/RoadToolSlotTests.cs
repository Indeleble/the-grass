using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 140: what the selector sees of the roads tool.</summary>
public class RoadToolSlotTests
{
    private readonly RoadEditScene _scene = new();

    public RoadToolSlotTests() => _scene.Road();

    // CA-H140-8
    [Fact]
    public void MarksWithoutStrokes_AreAPendingPlan()
    {
        Assert.False(_scene.Selector.HasPendingPlan(ToolKind.Roads));

        _scene.Input.Delete(new(40, 50));

        Assert.True(_scene.Selector.HasPendingPlan(ToolKind.Roads));
    }

    // CA-H140-8
    [Fact]
    public void Strokes_AreStillAPendingPlan()
    {
        _scene.Plan.PlacePoint(1, 1);

        Assert.True(_scene.Selector.HasPendingPlan(ToolKind.Roads));
    }

    // CA-H140-5
    [Theory]
    [InlineData(BackTrigger.Escape)]
    [InlineData(BackTrigger.RightClick)]
    public void GoingBack_LetsTheSelectionGoFirst(BackTrigger trigger)
    {
        _scene.Plan.PlacePoint(1, 1);
        _scene.Input.Click(new(40, 50));

        _scene.Selector.Back(trigger);

        Assert.Equal(default, _scene.Sight.Selected);
        Assert.Equal(ToolKind.Roads, _scene.Selector.Active);
        Assert.Single(_scene.Plan.CurrentStroke);
    }

    // CA-H140-5: marks are not a step of Escape.
    [Theory]
    [InlineData(BackTrigger.Escape, null)]
    [InlineData(BackTrigger.RightClick, ToolKind.Roads)]
    public void WithNeitherSelectionNorStrokes_OnlyEscapeLeaves_AndTheMarksStay(BackTrigger trigger, ToolKind? active)
    {
        _scene.Input.Delete(new(40, 50));

        _scene.Selector.Back(trigger);

        Assert.Equal(active, _scene.Selector.Active);
        Assert.Single(_scene.Edit.Marked);
    }

    // CA-H140-6
    [Fact]
    public void ChangingSubTool_LetsTheSelectionGo_AndKeepsTheMarks()
    {
        _scene.Input.Delete(new(40, 50));
        _scene.Input.Click(new(40, 50));
        _scene.Input.Hover(new(40, 50));

        _scene.Selector.SelectSubTool(1);

        Assert.Equal(default, _scene.Sight.Selected);
        Assert.Equal(default, _scene.Sight.Highlighted);
        Assert.Single(_scene.Edit.Marked);
    }
}
