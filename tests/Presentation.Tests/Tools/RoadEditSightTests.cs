using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using Xunit;
using static TheGrass.Presentation.Tests.Tools.RoadEditNetwork;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 140: what Edit draws over the roads, and when the selection is let go.</summary>
public class RoadEditSightTests
{
    private readonly RoadEditScene _scene = new();

    // CA-H140-4
    [Fact]
    public void ASelectedSection_IsDrawnWithItsAxisAndWidth()
    {
        var section = _scene.Road();

        _scene.Sight.Select(SectionOf(section));

        var shape = Assert.Single(_scene.Sight.Drawing.Selected);
        Assert.Equal([new Mm2(30_000, 50_000), new Mm2(50_000, 50_000)], Ends(shape));
        Assert.Equal(2_000, shape.WidthMm);
        Assert.Empty(_scene.Sight.Drawing.Highlighted);
    }

    // CA-H140-4
    [Fact]
    public void AHighlightedRoad_IsDrawnWithAllItsSections()
    {
        var road = _scene.World.Network.AddRoad();
        var middle = _scene.World.Node(40, 40);
        AddTo(road, _scene.World.Node(30, 40), middle);
        AddTo(road, middle, _scene.World.Node(50, 40));
        _scene.Publish();

        _scene.Sight.Highlight(new(RoadSelectionKind.Road, road.Value));

        Assert.Equal(2, _scene.Sight.Drawing.Highlighted.Count);
        Assert.Empty(_scene.Sight.Drawing.Selected);
    }

    // CA-H140-4
    [Fact]
    public void ASelectedNode_IsDrawnAsAPointAsWideAsItsWidestSection()
    {
        var tee = _scene.Tee();

        _scene.Sight.Select(NodeOf(tee.Centre));

        var shape = Assert.Single(_scene.Sight.Drawing.Selected);
        Assert.Equal([new Mm2(50_000, 50_000)], shape.Axis.ToArray());
        Assert.Equal(2_000, shape.WidthMm);
    }

    // CA-H140-4
    [Fact]
    public void WhatIsMarked_AndThenQueued_IsDrawnApart()
    {
        _scene.Road();
        _scene.Input.Delete(new(40, 50));

        Assert.Single(_scene.Sight.Drawing.Marked);
        Assert.Empty(_scene.Sight.Drawing.Queued);

        _scene.Edit.Confirm();

        Assert.Empty(_scene.Sight.Drawing.Marked);
        Assert.Single(_scene.Sight.Drawing.Queued);
    }

    // CA-H140-4: what is queued and no longer live is not drawn.
    [Fact]
    public void AQueuedSectionNoLongerLive_IsNotDrawn()
    {
        var section = _scene.World.Planned(_scene.World.Node(30, 50), _scene.World.Node(50, 50));
        _scene.Publish();
        _scene.Input.Delete(new(40, 50));
        _scene.Edit.Confirm();

        _scene.World.Network.Transition(section, RoadSectionState.Cancelled);
        _scene.Publish();

        Assert.Empty(_scene.Sight.Drawing.Queued);
    }

    // CA-H140-4: the drawing is compared by reference.
    [Fact]
    public void WhileNothingChanges_TheDrawingIsTheSame()
    {
        var section = _scene.Road();
        _scene.Sight.Select(SectionOf(section));
        var drawing = _scene.Sight.Drawing;

        _scene.Sight.Select(SectionOf(section));
        _scene.Sight.Highlight(default);

        Assert.Same(drawing, _scene.Sight.Drawing);
    }

    // CA-H140-7
    [Theory]
    [InlineData(RoadSelectionKind.Section)]
    [InlineData(RoadSelectionKind.Road)]
    [InlineData(RoadSelectionKind.Node)]
    public void WhatIsNoLongerLive_IsLetGo(RoadSelectionKind kind)
    {
        var start = _scene.World.Node(30, 50);
        var road = _scene.World.Network.AddRoad();
        var section = AddTo(road, start, _scene.World.Node(50, 50));
        _scene.Publish();
        var selection = new RoadSelection(kind, kind switch
        {
            RoadSelectionKind.Section => section.Value,
            RoadSelectionKind.Road => road.Value,
            _ => start.Value,
        });
        _scene.Sight.Select(selection);
        _scene.Sight.Highlight(selection);

        _scene.World.Network.Transition(section, RoadSectionState.Cancelled);
        _scene.Publish();

        Assert.Equal(default, _scene.Sight.Selected);
        Assert.Equal(default, _scene.Sight.Highlighted);
    }

    // CA-H140-7
    [Fact]
    public void WhatIsStillLive_StaysSelected()
    {
        var tee = _scene.Tee();
        _scene.Sight.Select(NodeOf(tee.Centre));

        _scene.World.Built(_scene.World.Node(10, 10), _scene.World.Node(20, 10));
        _scene.Publish();

        Assert.Equal(NodeOf(tee.Centre), _scene.Sight.Selected);
    }

    private RoadSectionId AddTo(RoadId road, RoadNodeId start, RoadNodeId end)
    {
        var network = _scene.World.Network;
        var stroke = new Stroke(
            [new StrokePoint(network.Node(start).Position), new StrokePoint(network.Node(end).Position)], [default]);
        return network.AddSection(new RoadSectionDraft(
            road, start, end, Path, 2_000, RoadPlanMode.Straight, RoadProfileMode.FollowTerrain, stroke));
    }

    private static IEnumerable<Mm2> Ends(RoadShape shape) => [shape.Axis.Span[0], shape.Axis.Span[^1]];
}
