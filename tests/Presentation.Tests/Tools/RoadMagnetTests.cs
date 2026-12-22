using System;
using System.Collections.Generic;
using TheGrass.Presentation.Tests.View;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;
using Xunit;
using static TheGrass.Presentation.Tests.View.ViewFakes;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 043: the magnet resolves the point of the cursor and its anchor (rule 11, ADR-0016 D10).</summary>
public class RoadMagnetTests
{
    private const int SpacingMm = 2000;
    private const double SnapPx = 10;
    private const double MaxSnapM = 5;
    private const double MaxLayoutMPerPx = 1;
    private const double NearMPerPx = 0.5;

    // A straight section from (10 m, 10 m) to (30 m, 10 m), and another one far from it.
    private static readonly Mm2 West = new(10_000, 10_000);
    private static readonly Mm2 East = new(30_000, 10_000);
    private static readonly Mm2 FarNorth = new(10_000, 40_000);
    private static readonly Mm2 FarSouth = new(10_000, 60_000);

    private readonly ToolPlan _plan = new(SpacingMm);
    private readonly RoadNetwork _network = new(4, 4, 32_000);
    private readonly long _westNode;
    private readonly long _eastNode;
    private readonly long _section;
    private PublishedRoadNetwork? _published;

    public RoadMagnetTests()
    {
        var road = _network.AddRoad();
        var west = _network.AddNode(West, 0);
        var east = _network.AddNode(East, 0);
        var north = _network.AddNode(FarNorth, 0);
        var south = _network.AddNode(FarSouth, 0);
        _section = AddSection(road, west, East, east, West).Value;
        AddSection(road, north, FarSouth, south, FarNorth);
        (_westNode, _eastNode) = (west.Value, east.Value);
    }

    // CA-H043-1, CA-H043-2
    [Fact]
    public void NodeWithinThePixelsAndTheMetres_GivesTheNodeAndItsAnchor()
    {
        var result = Resolve(10, 13, new FakeScreen(new Mm2(10_000, 13_000), NearMPerPx));

        Assert.Equal(new MagnetResult(West, new Anchor(AnchorKind.Node, _westNode), MagnetTarget.Node) { PointIndex = -1 }, result);
    }

    // CA-H043-2: the distance on screen is at most the threshold.
    [Theory]
    [InlineData(10.0, MagnetTarget.Node)]
    [InlineData(10.001, MagnetTarget.None)]
    public void NodeAtTheThresholdOnScreen_EngagesOnlyUpToIt(double pixels, MagnetTarget expected)
    {
        // The foot on the section is the node itself.
        var screen = new FakeScreen(new Mm2(10_000, 13_000), NearMPerPx) { [West] = pixels };

        Assert.Equal(expected, Resolve(10, 13, screen).Target);
    }

    // CA-H043-2: and the distance on the ground is at most max_snap_distance_m.
    [Theory]
    [InlineData(15.000, MagnetTarget.Node)]
    [InlineData(15.001, MagnetTarget.None)]
    public void NodeAtTheMaximumOnTheGround_EngagesOnlyUpToIt(double zMetres, MagnetTarget expected)
    {
        var screen = new FakeScreen(Mm(10, zMetres), metresPerPixel: 0.6);

        Assert.Equal(expected, Resolve(10, zMetres, screen).Target);
    }

    // CA-H043-2: closer than the node spacing it engages whatever the screen says; at 2.00 m exactly, not that way.
    [Theory]
    [InlineData(11.999, MagnetTarget.Node)]
    [InlineData(12.000, MagnetTarget.None)]
    public void NodeCloserThanTheSpacing_EngagesEvenFarOnScreen(double zMetres, MagnetTarget expected)
    {
        var screen = new FakeScreen(Mm(10, zMetres), NearMPerPx) { Default = 100 };

        Assert.Equal(expected, Resolve(10, zMetres, screen).Target);
    }

    // CA-H043-1: the foot on a section, with its id and the point of the axis.
    [Fact]
    public void NearASectionAwayFromItsNodes_GivesTheFootAndTheSection()
    {
        var result = Resolve(20, 13, new FakeScreen(new Mm2(20_000, 13_000), NearMPerPx));

        Assert.Equal(MagnetTarget.Section, result.Target);
        Assert.Equal(new Mm2(20_000, 10_000), result.Point);
        Assert.Equal(new Anchor(AnchorKind.Segment, _section), result.Anchor);
    }

    // CA-H043-2: a foot closer than the spacing to a node of its section is that node; at 2.00 m it stays a foot.
    [Theory]
    [InlineData(11.999, MagnetTarget.Node)]
    [InlineData(12.000, MagnetTarget.Section)]
    public void FootNearANodeOfItsSection_EngagesTheNode(double xMetres, MagnetTarget expected)
    {
        var screen = new FakeScreen(Mm(xMetres, 12.5), NearMPerPx) { [West] = 100 };

        var result = Resolve(xMetres, 12.5, screen);

        Assert.Equal(expected, result.Target);
        Assert.Equal(expected == MagnetTarget.Node ? West : Mm(xMetres, 10), result.Point);
    }

    // CA-H043-3: a node wins over a section even if the section is closer on screen.
    [Fact]
    public void NodeAndSectionBothInReach_TheNodeWins()
    {
        var screen = new FakeScreen(new Mm2(12_500, 12_000), NearMPerPx) { [West] = 9, [new Mm2(12_500, 10_000)] = 1 };

        var result = Resolve(12.5, 12, screen);

        Assert.Equal(new Anchor(AnchorKind.Node, _westNode), result.Anchor);
    }

    // CA-H043-3: between two nodes, the closer on screen, though farther on the ground.
    [Fact]
    public void TwoNodesInReach_TheCloserOnScreenWins()
    {
        var (west, east) = TwoNodesThreeMetresApart();
        var screen = new FakeScreen(new Mm2(51_000, 50_000), NearMPerPx) { [west] = 6, [east] = 4 };

        var result = Resolve(51, 50, screen);

        Assert.Equal(east, result.Point);
    }

    // CA-H043-3: as close on screen, the lower id.
    [Fact]
    public void TwoNodesAsCloseOnScreen_TheLowerIdWins()
    {
        var (west, east) = TwoNodesThreeMetresApart();
        var screen = new FakeScreen(new Mm2(51_500, 50_000), NearMPerPx) { [west] = 4, [east] = 4 };

        var result = Resolve(51.5, 50, screen);

        Assert.Equal(west, result.Point);
    }

    // CA-H043-3: the last node of the stroke in progress is no candidate; the ones before it are.
    [Fact]
    public void LastPointOfTheStrokeInProgress_IsNoCandidate()
    {
        _plan.PlacePoint(50, 50);

        var result = Resolve(50, 51, new FakeScreen(new Mm2(50_000, 51_000), NearMPerPx));

        Assert.Equal(MagnetTarget.None, result.Target);
    }

    // CA-H081a-2: closer than the spacing to the last point it would engage, whatever the screen says: that click
    // confirms. At the spacing and out of the pixels, it does not.
    [Theory]
    [InlineData(51.999, true)]
    [InlineData(52.0, false)]
    public void TheLastPointOfTheStrokeInProgress_IsUnderTheCursorUpToTheSpacing(double zMetres, bool expected)
    {
        _plan.PlacePoint(50, 50);

        var result = Resolve(50, zMetres, new FakeScreen(Mm(50, zMetres), NearMPerPx) { Default = 1000 });

        Assert.Equal(expected, result.OnLastPoint);
    }

    // CA-H081a-2: within the pixels and the metres, beyond the spacing, it is under the cursor too.
    [Theory]
    [InlineData(10.0, true)]
    [InlineData(10.001, false)]
    public void TheLastPointWithinThePixels_IsUnderTheCursor(double pixels, bool expected)
    {
        _plan.PlacePoint(50, 50);

        var result = Resolve(50, 53, new FakeScreen(new Mm2(50_000, 53_000), NearMPerPx) { Default = pixels });

        Assert.Equal(expected, result.OnLastPoint);
    }

    // CA-H081a-2 [PREGUNTA: aplicada la recomendada]: with the magnet off, the same distances say it.
    [Fact]
    public void WithTheMagnetOff_TheLastPointIsStillUnderTheCursor()
    {
        _plan.PlacePoint(50, 50);

        var result = Resolve(50, 51.999, new FakeScreen(Mm(50, 51.999), NearMPerPx) { Default = 1000 }, isOn: false);

        Assert.True(result.OnLastPoint);
    }

    // CA-H081a-2: also when the last point is a node of the network the stroke ends on.
    [Fact]
    public void TheNodeTheStrokeInProgressEndsOn_IsUnderTheCursor()
    {
        _plan.PlacePoint(10, 10, new Anchor(AnchorKind.Node, _westNode));

        var result = Resolve(11, 11, new FakeScreen(new Mm2(11_000, 11_000), NearMPerPx));

        Assert.True(result.OnLastPoint);
    }

    // CA-H081a-2 (previa r646 M-2): the last point is under the cursor only if the magnet would choose it among the
    // candidates it engages: a node of the network closer on screen wins, and the click joins it.
    [Theory]
    [InlineData(1, 9, MagnetTarget.Node, false)]
    [InlineData(9, 1, MagnetTarget.Node, true)]
    public void TheLastPointAndANodeEngaged_TheCloserOnScreenWins(
        double nodePx, double lastPx, MagnetTarget target, bool onLastPoint)
    {
        _plan.PlacePoint(10, 14);
        var screen = new FakeScreen(new Mm2(10_000, 10_500), NearMPerPx) { [West] = nodePx, [new Mm2(10_000, 14_000)] = lastPx };

        var result = Resolve(10, 10.5, screen);

        Assert.Equal((target, onLastPoint), (result.Target, result.OnLastPoint));
    }

    // CA-H081a-3: the end of a finished stroke is no last point: without a stroke in progress nothing confirms.
    [Fact]
    public void WithNoStrokeInProgress_NoPointIsTheLast()
    {
        FinishedStroke((50, 50), (60, 50));

        var result = Resolve(60, 50.5, new FakeScreen(new Mm2(60_000, 50_500), NearMPerPx));

        Assert.False(result.OnLastPoint);
    }

    // CA-H043-3: nor is the node of the network the stroke in progress last engaged, also through a foot near it.
    [Fact]
    public void NodeTheStrokeInProgressEndsOn_IsNoCandidate()
    {
        _plan.PlacePoint(10, 10, new Anchor(AnchorKind.Node, _westNode));

        var result = Resolve(11, 11, new FakeScreen(new Mm2(11_000, 11_000), NearMPerPx));

        Assert.Equal(MagnetTarget.None, result.Target);
    }

    // CA-H043-3 (r563 m1): nor is the junction in T the stroke in progress ends on, through a foot of that section
    // closer than the spacing: it is the same point, and the spacing would reject the click.
    [Fact]
    public void TeeTheStrokeInProgressEndsOn_IsNoCandidate()
    {
        _plan.PlacePoint(20, 10, new Anchor(AnchorKind.Segment, _section));

        var result = Resolve(20.5, 10.5, new FakeScreen(new Mm2(20_500, 10_500), NearMPerPx));

        Assert.Equal(MagnetTarget.None, result.Target);
    }

    // CA-H043-3 (r563 m1): farther than the spacing from the tee, the same section engages again.
    [Fact]
    public void SameSectionBeyondTheSpacingFromTheTee_EngagesAgain()
    {
        _plan.PlacePoint(20, 10, new Anchor(AnchorKind.Segment, _section));

        var result = Resolve(22, 10.5, new FakeScreen(new Mm2(22_000, 10_500), NearMPerPx));

        Assert.Equal((MagnetTarget.Section, new Mm2(22_000, 10_000)), (result.Target, result.Point));
    }

    // CA-H043-6: a point of the stroke in progress before the last one: the exact point, with no anchor.
    [Fact]
    public void EarlierPointOfTheStrokeInProgress_GivesTheExactPointWithoutAnchor()
    {
        _plan.PlacePoint(50, 50);
        _plan.PlacePoint(70, 50);

        var result = Resolve(50, 51, new FakeScreen(new Mm2(50_000, 51_000), NearMPerPx));

        Assert.Equal(new MagnetResult(new Mm2(50_000, 50_000), default, MagnetTarget.PlanPoint) { PointIndex = 0 }, result);
    }

    // CA-H043-6: the end of a finished stroke, with the stroke and the index the click reopens it from.
    [Fact]
    public void EndOfAFinishedStroke_GivesThePointTheStrokeAndItsIndex()
    {
        var stroke = FinishedStroke((50, 50), (70, 50));

        var result = Resolve(71, 50, new FakeScreen(new Mm2(71_000, 50_000), NearMPerPx));

        Assert.Equal(
            new MagnetResult(new Mm2(70_000, 50_000), default, MagnetTarget.PlanPoint) { Stroke = stroke, PointIndex = 1 },
            result);
    }

    // CA-H043-6: the foot on a span of the plan, exact and without anchor.
    [Fact]
    public void SpanOfAFinishedStroke_GivesTheFootWithoutAnchor()
    {
        var stroke = FinishedStroke((50, 50), (70, 50));

        var result = Resolve(60, 53, new FakeScreen(new Mm2(60_000, 53_000), NearMPerPx));

        Assert.Equal(
            new MagnetResult(new Mm2(60_000, 50_000), default, MagnetTarget.PlanSpan) { Stroke = stroke, PointIndex = -1 },
            result);
    }

    // CA-H043-2 on the plan: a foot closer than the spacing to a point of its span is that point.
    [Fact]
    public void FootOnASpanNearItsPoint_GivesThePoint()
    {
        var stroke = FinishedStroke((50, 50), (70, 50));

        var result = Resolve(51.5, 52.5, new FakeScreen(new Mm2(51_500, 52_500), NearMPerPx) { [new Mm2(50_000, 50_000)] = 50 });

        Assert.Equal(new MagnetResult(new Mm2(50_000, 50_000), default, MagnetTarget.PlanPoint) { Stroke = stroke, PointIndex = 0 }, result);
    }

    // CA-H043-4: with the option off or "suspend magnet" held, the ground as it is.
    [Fact]
    public void MagnetOff_GivesTheGroundWithoutAnchor()
    {
        var result = Resolve(10, 11, new FakeScreen(new Mm2(10_000, 11_000), NearMPerPx), isOn: false);

        Assert.Equal(new MagnetResult(new Mm2(10_000, 11_000), default, MagnetTarget.None) { PointIndex = -1 }, result);
    }

    // CA-H043-4: a pixel covering more than max_layout_m_per_px: no anchor, and the result says to come closer.
    [Fact]
    public void FromTooFar_NoAnchorAndComeCloser()
    {
        var result = Resolve(10, 11, new FakeScreen(new Mm2(10_000, 11_000), metresPerPixel: 1.001));

        Assert.Equal(MagnetTarget.None, result.Target);
        Assert.Equal(default, result.Anchor);
        Assert.Equal(new Mm2(10_000, 11_000), result.Point);
        Assert.True(result.MustComeCloser);
    }

    // CA-H043-4 (r563 m2): "more than" max_layout_m_per_px: exactly at it the magnet still engages.
    [Fact]
    public void AtTheMaximumMetresPerPixel_StillEngages()
    {
        var result = Resolve(10, 11, new FakeScreen(new Mm2(10_000, 11_000), metresPerPixel: MaxLayoutMPerPx));

        Assert.Equal(new Anchor(AnchorKind.Node, _westNode), result.Anchor);
        Assert.False(result.MustComeCloser);
    }

    // CA-H043-4: from as far, on free ground nothing would join: nothing to come closer for.
    [Fact]
    public void FromTooFarOnFreeGround_NothingToComeCloserFor()
    {
        var result = Resolve(100, 100, new FakeScreen(new Mm2(100_000, 100_000), metresPerPixel: 2));

        Assert.False(result.MustComeCloser);
    }

    // CA-H043-1: the resolved point of free ground is rounded to the millimetre as the plan rounds it.
    [Fact]
    public void FreeGround_IsRoundedToTheMillimetre()
    {
        var result = Resolve(100.0004, 100.0006, new FakeScreen(new Mm2(100_000, 100_001), NearMPerPx));

        Assert.Equal(new MagnetResult(new Mm2(100_000, 100_001), default, MagnetTarget.None) { PointIndex = -1 }, result);
    }

    // CA-H043-7: the same point of the ground and the same network give the same point and anchor.
    [Fact]
    public void SameGroundAndNetwork_SameResult()
    {
        var screen = new FakeScreen(new Mm2(12_500, 12_000), NearMPerPx);

        var first = Resolve(12.5, 12, screen);
        var second = new RoadMagnet(Parameters, _plan, () => _published).Resolve(12.5, 12, screen, isOn: true);

        Assert.Equal(first, second);
    }

    private static RoadMagnetParameters Parameters => new(SnapPx, MaxSnapM, MaxLayoutMPerPx, SpacingMm);

    private static Mm2 Mm(double xMetres, double zMetres) =>
        new((int)Math.Round(xMetres * 1000, MidpointRounding.AwayFromZero), (int)Math.Round(zMetres * 1000, MidpointRounding.AwayFromZero));

    private MagnetResult Resolve(double xMetres, double zMetres, FakeScreen screen, bool isOn = true)
    {
        _published ??= Publish();
        return new RoadMagnet(Parameters, _plan, () => _published).Resolve(xMetres, zMetres, screen, isOn);
    }

    private PlanStroke FinishedStroke(params (double X, double Z)[] points)
    {
        foreach (var (x, z) in points)
        {
            _plan.PlacePoint(x, z);
        }

        _plan.FinishStroke();
        return _plan.Strokes[^1];
    }

    // Two nodes 3 m apart, (50 m, 50 m) and (53 m, 50 m), with the section between them.
    private (Mm2 West, Mm2 East) TwoNodesThreeMetresApart()
    {
        var (west, east) = (new Mm2(50_000, 50_000), new Mm2(53_000, 50_000));
        var road = _network.AddRoad();
        AddSection(road, _network.AddNode(west, 0), east, _network.AddNode(east, 0), west);
        return (west, east);
    }

    private RoadSectionId AddSection(RoadId road, RoadNodeId start, Mm2 endAt, RoadNodeId end, Mm2 startAt) =>
        _network.AddSection(new RoadSectionDraft(
            road, start, end, 0, 4000, RoadPlanMode.Straight, RoadProfileMode.FollowTerrain,
            new Stroke([new StrokePoint(startAt), new StrokePoint(endAt)], [default])));

    private PublishedRoadNetwork Publish()
    {
        var registry = new PublisherRegistry();
        registry.Register(new RoadNetworkPublisher(_network));
        registry.Publish(ContextOf(1));
        var publication = Take(registry.View);
        return publication.Shared<PublishedRoadNetwork>()[0];
    }

    // A flat screen: the pixels are the metres on the ground over the metres a pixel covers, unless a point says
    // otherwise.
    private sealed class FakeScreen(Mm2 cursor, double metresPerPixel) : IMagnetScreen
    {
        private readonly Dictionary<Mm2, double> _pixels = [];

        public double? Default { get; init; }

        public double MetresPerPixelAtCursor => metresPerPixel;

        public double this[Mm2 point]
        {
            init => _pixels[point] = value;
        }

        public double? PixelsFromCursor(Mm2 point, int? heightTenthMm)
        {
            if (_pixels.TryGetValue(point, out var pixels))
            {
                return pixels;
            }

            var (x, z) = ((double)point.X - cursor.X, (double)point.Z - cursor.Z);
            return Default ?? (Math.Sqrt((x * x) + (z * z)) / 1000 / metresPerPixel);
        }
    }
}
