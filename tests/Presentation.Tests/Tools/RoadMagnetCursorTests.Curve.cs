using System.Numerics;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 051c: the announcement only promises what the click on that point does (rule 11).</summary>
public partial class RoadMagnetCursorTests
{
    // The radius moves the end of the arc to about (42.1 m, 35.2 m), away from the point the magnet stuck to.
    [Fact]
    public void InCurve_WithTheEndMovedByTheRadius_AnnouncesNoJoin()
    {
        FinishedStroke(41, 32.5, 41, 50);
        var cursor = CurvingTowardsEast();

        FrameAt(cursor, 41, 32.5);

        AssertRingWithoutAnnouncement(cursor);
    }

    // Right behind there is no arc, and the click places nothing.
    [Fact]
    public void InCurve_WithNoSolution_AnnouncesNoJoin()
    {
        FinishedStroke(10, 30, 10, 45);
        var cursor = CurvingTowardsEast();

        FrameAt(cursor, 10, 30);

        AssertRingWithoutAnnouncement(cursor);
    }

    // The arc from (40, 30) to (60, 50) passes by (50, 32.7); its chord passes by (50, 40).
    [Theory]
    [InlineData(28, 36, MagnetJoin.Crossing)]
    [InlineData(37, 45, MagnetJoin.Extend)]
    public void InCurve_TheCrossingIsThatOfTheArc_NotOfItsChord(double fromZ, double toZ, MagnetJoin expected)
    {
        FinishedStroke(60, 50, 60, 70);
        FinishedStroke(50, fromZ, 50, toZ);
        var cursor = CurvingTowardsEast();

        FrameAt(cursor, 60, 50);

        Assert.Equal(expected, cursor.Shown?.Announcement?.Join);
    }

    // With no control point yet, the click arms it and joins nothing.
    [Fact]
    public void InThreePoints_WithNoControl_AnnouncesNoJoin()
    {
        FinishedStroke(60, 50, 60, 70);
        var cursor = CurvingTowardsEast();
        _selector.Options(ToolKind.Roads).Gesture = CurveGesture.ThreePoints;

        FrameAt(cursor, 60, 50);

        AssertRingWithoutAnnouncement(cursor);
    }

    // The last point is 2.4 m away and the other 2.6 m: the click confirms, so it joins nothing.
    [Theory]
    [InlineData(PlanShape.Straight)]
    [InlineData(PlanShape.Curve)]
    public void WithTheCursorOnTheLastPoint_AnnouncesNoJoin(PlanShape shape)
    {
        FinishedStroke(45, 30, 45, 45);
        var cursor = CurvingTowardsEast();
        _selector.Options(ToolKind.Roads).Shape = shape;

        FrameAt(cursor, 42.4, 30);

        Assert.True(cursor.Resolved?.OnLastPoint);
        AssertRingWithoutAnnouncement(cursor);
    }

    private void FinishedStroke(double fromX, double fromZ, double toX, double toZ)
    {
        _roads.PlacePoint(fromX, fromZ);
        _roads.PlacePoint(toX, toZ);
        _roads.FinishStroke();
    }

    // A stroke in progress from (20 m, 30 m) to (40 m, 30 m), in curve mode, with the ghost of the curves of a map.
    private RoadMagnetCursor CurvingTowardsEast()
    {
        _roads.PlacePoint(20, 30);
        _roads.PlacePoint(40, 30);
        _selector.Options(ToolKind.Roads).Shape = PlanShape.Curve;
        var limits = new CurveLimits(MinRadiusMm: 3_000, ToleranceMm: 1);
        _marks = new PlanMarkModel(_roads, new PieceRules(), InlinePreviewWorker.Instance, _selector)
        {
            Curves = new RoadCurves(limits, new CurveArea(new Mm2(100_000, 100_000))),
        };
        return new RoadMagnetCursor(new RoadMagnetCursorSetup(
            Parameters, _selector, _roads, () => null, JoinRules, Resolver(), _ => _ground, _screen, _marks));
    }

    private void FrameAt(RoadMagnetCursor cursor, double x, double z)
    {
        _ground = new Vector3((float)x, 0, (float)z);
        cursor.Frame(Cursor, Camera);
    }

    private static void AssertRingWithoutAnnouncement(RoadMagnetCursor cursor)
    {
        var shown = Assert.IsType<MagnetMark>(cursor.Shown);
        Assert.NotNull(shown.RingRadiusM);
        Assert.Null(shown.Announcement);
    }
}
