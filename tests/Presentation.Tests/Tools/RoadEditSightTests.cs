using System.Collections.Generic;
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

    // CA-H140-4: moving the cursor does not remake the other lists.
    [Fact]
    public void ANewHighlight_KeepsTheOtherLists()
    {
        var tee = MarkedQueuedAndSelected();
        var before = _scene.Sight.Drawing;

        _scene.Sight.Highlight(SectionOf(tee.East));
        var after = _scene.Sight.Drawing;

        Assert.Same(before.Marked, after.Marked);
        Assert.Same(before.Queued, after.Queued);
        Assert.Same(before.Selected, after.Selected);
        Assert.Single(after.Highlighted);
    }

    // CA-H140-4
    [Fact]
    public void ANewSelection_KeepsTheOtherLists()
    {
        var tee = MarkedQueuedAndSelected();
        _scene.Sight.Highlight(SectionOf(tee.East));
        var before = _scene.Sight.Drawing;

        _scene.Sight.Select(SectionOf(tee.East));
        var after = _scene.Sight.Drawing;

        Assert.Same(before.Marked, after.Marked);
        Assert.Same(before.Queued, after.Queued);
        Assert.Same(before.Highlighted, after.Highlighted);
        Assert.Equal(Ends(Assert.Single(after.Highlighted)), Ends(Assert.Single(after.Selected)));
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

    // Story roads 040: the drawing of a footbridge follows its deck.
    [Fact]
    public void WhatIsHighlightedSelectedMarkedOrQueuedOfAFootbridge_CarriesTheRampOfItsDeck()
    {
        var section = Footbridge();
        _scene.Sight.Highlight(SectionOf(section));
        _scene.Sight.Select(SectionOf(section));
        _scene.Input.Delete(new(40, 50));

        var marked = Assert.Single(_scene.Sight.Drawing.Marked);
        Assert.Equal(new DeckRamp(2, 3), marked.Deck);
        Assert.Equal(new DeckRamp(2, 3), Assert.Single(_scene.Sight.Drawing.Highlighted).Deck);
        Assert.Equal(new DeckRamp(2, 3), Assert.Single(_scene.Sight.Drawing.Selected).Deck);

        _scene.Edit.Confirm();

        Assert.Equal(new DeckRamp(2, 3), Assert.Single(_scene.Sight.Drawing.Queued).Deck);
    }

    [Fact]
    public void ASelectedNodeOfAFootbridge_IsAtTheHeightOfItsDeck()
    {
        var section = Footbridge();

        _scene.Sight.Select(NodeOf(_scene.World.Network.Section(section).End));

        Assert.Equal(new DeckRamp(3, 3), Assert.Single(_scene.Sight.Drawing.Selected).Deck);
    }

    // The disc of 2 m of road has 1.6 m of radius, where this deck has risen 0.08 m from its low end.
    [Fact]
    public void ASelectedNodeAtTheLowEndOfAFootbridge_IsAsHighAsTheDeckGetsUnderItsDisc()
    {
        var section = Footbridge();

        _scene.Sight.Select(NodeOf(_scene.World.Network.Section(section).Start));

        var deck = Assert.Single(_scene.Sight.Drawing.Selected).Deck!.Value;
        Assert.Equal(2.08f, deck.StartM, 3);
        Assert.Equal(deck.StartM, deck.EndM);
    }

    [Fact]
    public void ARoadOnTheGround_HasNoDeck()
    {
        _scene.Sight.Select(SectionOf(_scene.Road()));

        Assert.Null(Assert.Single(_scene.Sight.Drawing.Selected).Deck);
    }

    // Along z = 50 from x = 30 to 50, from 2 m high up to 3 m.
    private RoadSectionId Footbridge()
    {
        var network = _scene.World.Network;
        var section = _scene.World.Built(
            network.AddNode(new(30_000, 50_000), 20_000), network.AddNode(new(50_000, 50_000), 30_000),
            RoadEditNetwork.Footbridge);
        _scene.Publish();
        return section;
    }

    // The south branch queued to be erased, the east one marked and the west one selected.
    private (RoadNodeId Centre, RoadSectionId West, RoadSectionId East, RoadSectionId South) MarkedQueuedAndSelected()
    {
        var tee = _scene.Tee();
        _scene.Input.Delete(new(50, 57));
        _scene.Edit.Confirm();
        _scene.Input.Delete(new(55, 50));
        _scene.Sight.Select(SectionOf(tee.West));

        Assert.Single(_scene.Sight.Drawing.Queued);
        Assert.Single(_scene.Sight.Drawing.Marked);
        return tee;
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
