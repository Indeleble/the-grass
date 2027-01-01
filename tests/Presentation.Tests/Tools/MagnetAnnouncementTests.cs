using System;
using System.Linq;
using TheGrass.Presentation.Tests.Text;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;
using Xunit;
using static TheGrass.Presentation.Tests.View.ViewFakes;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 044: what the click on the resolved point will join, before the click (rule 11).</summary>
public class MagnetAnnouncementTests
{
    private const int SpacingMm = 2000;
    private const int WidthMm = 4000;

    // An arc of 60° and a radius of about 20 m: its tangent at each end is 30° off its chord.
    private const int ArcChordMm = 20_000;
    private const int ArcSagittaMm = 2_679;

    // The line before such an arc, as the straight tool leaves it ahead of a rounded bend.
    private const int LineIntoCurveMm = 10_000;

    // A straight section from (10 m, 10 m) to (30 m, 10 m).
    private static readonly Mm2 West = new(10_000, 10_000);
    private static readonly Mm2 East = new(30_000, 10_000);

    // The centre of a road in line through it, from (40 m, 50 m) to (60 m, 50 m), and of a star.
    private static readonly Mm2 Centre = new(50_000, 50_000);

    // An oblique section, and the foot on it of a point by (55.3 m, 43.1 m): rounded, it falls a third of a micrometre
    // past the axis, seen from the south.
    private static readonly Mm2 ObliqueStart = new(50_000, 40_000);
    private static readonly Mm2 ObliqueEnd = new(80_000, 50_000);
    private static readonly Mm2 FootOnTheOblique = new(55_674, 41_891);

    private static readonly MagnetJoinRules Rules = new(TestStrokeLimits.Junctions, WidthMm);

    // On the line from (100 m, 100 m) to the bend at (120 m, 100 m), 5 m before it: the minimum radius of 3 m rounds
    // the 60° bend from 1.73 m before it, so the foot is 3.27 m from where the line meets the arc.
    private static readonly Mm2 FootNextToTheBend = new(115_000, 100_000);

    private readonly ToolPlan _plan = new(SpacingMm);
    private readonly RoadNetwork _network = new(4, 4, 32_000);
    private readonly RoadId _road;
    private readonly long _westNode;
    private readonly long _section;

    public MagnetAnnouncementTests()
    {
        _road = _network.AddRoad();
        var west = _network.AddNode(West, 0);
        var east = _network.AddNode(East, 0);
        _section = AddSection(west, West, east, East).Value;
        _westNode = west.Value;
    }

    // CA-H044-3
    [Fact]
    public void WithoutAnAnchor_ThereIsNoAnnouncement()
    {
        var free = new MagnetResult(new Mm2(70_000, 70_000), default, MagnetTarget.None) { PointIndex = -1 };

        Assert.Null(Announce(free));
    }

    // CA-H044-1 (CA-H043-4)
    [Fact]
    public void TooFarToJoin_SaysComeCloser()
    {
        var far = new MagnetResult(new Mm2(70_000, 70_000), default, MagnetTarget.None) { PointIndex = -1, MustComeCloser = true };

        var announcement = Announce(far);

        Assert.Equal(MagnetJoin.ZoomInToJoin, announcement?.Join);
        Assert.Equal(new TextKey("tools.snap.zoom_in_to_join"), announcement?.Text);
    }

    // CA-H044-1, CU-01
    [Fact]
    public void OnASection_IsAJunctionInT()
    {
        _plan.PlacePoint(20, 0);

        var announcement = Announce(OnTheSection(new Mm2(20_000, 10_000)));

        Assert.Equal(MagnetJoin.TJunction, announcement?.Join);
        Assert.Equal(new TextKey("tools.snap.t_junction"), announcement?.Text);
        Assert.Null(announcement?.Reason);
    }

    // CA-H044-2, CU-01: 15° from the section is closer than union_angulo_min_grados.
    [Fact]
    public void OnASection_TooNarrowAnAngle_CannotJoinByTheAngle()
    {
        PlaceAt(new Mm2(20_000, 10_000), degrees: 15, metres: 10);

        var announcement = Announce(OnTheSection(new Mm2(20_000, 10_000)));

        AssertCannotJoin(announcement, JunctionLimits.AngleReason);
    }

    // CA-H044-1
    [Fact]
    public void OnTheEndOfARoadOfOneBranch_ExtendsIt()
    {
        var announcement = Announce(OnTheNode(_westNode, West));

        Assert.Equal(MagnetJoin.Extend, announcement?.Join);
        Assert.Equal(new TextKey("tools.snap.extend"), announcement?.Text);
    }

    // CA-H044-1, CU-04: a node of two branches in line and a new one at 90°.
    [Fact]
    public void OnANodeOfTwoBranches_JoinsItFromTwoToThree()
    {
        var node = RoadInLineThroughTheCentre();
        PlaceAt(Centre, degrees: 90, metres: 10);

        var announcement = Announce(OnTheNode(node, Centre));

        Assert.Equal(MagnetJoin.NodeJoin, announcement?.Join);
        Assert.Equal(new TextKey("tools.snap.node_join"), announcement?.Text);
        Assert.Equal((2, 3), (announcement?.BranchesBefore, announcement?.BranchesAfter));
        Assert.Equal(2, announcement?.Arguments.Values["before"]);
        Assert.Equal(3, announcement?.Arguments.Values["after"]);
    }

    // CU-04: 45° from another branch is no less than union_angulo_min_grados; 20° is, with roads of more than 3 m.
    [Theory]
    [InlineData(45, MagnetJoin.NodeJoin)]
    [InlineData(20, MagnetJoin.CannotJoin)]
    public void OnANode_TheAngleToTheOtherBranches_DecidesWhetherItJoins(int degrees, MagnetJoin expected)
    {
        var node = RoadInLineThroughTheCentre();
        PlaceAt(Centre, degrees, metres: 10);

        var announcement = Announce(OnTheNode(node, Centre));

        Assert.Equal(expected, announcement?.Join);
        Assert.Equal(expected == MagnetJoin.CannotJoin ? ReasonKey(JunctionLimits.AngleReason) : null, announcement?.Reason);
    }

    // CA-H044-2, CU-04: a node of 5 branches and a new one: union_nodo{5→6}, more than union_ramas_max.
    [Fact]
    public void OnANodeOfAsManyBranchesAsAllowed_CannotJoinByTheBranches()
    {
        var node = StarOfFiveBranches();
        PlaceAt(Centre, degrees: 36, metres: 10);

        var announcement = Announce(OnTheNode(node, Centre));

        AssertCannotJoin(announcement, JunctionLimits.BranchesReason);
        Assert.Equal((5, 6), (announcement?.BranchesBefore, announcement?.BranchesAfter));
    }

    // CA-H044-1: the first point of the stroke in progress, with 3 nodes, closes the ring.
    [Fact]
    public void OnTheFirstPointOfTheStrokeInProgress_WithThreeNodes_ClosesTheRing()
    {
        _plan.PlacePoint(100, 100);
        _plan.PlacePoint(120, 100);
        _plan.PlacePoint(120, 120);

        var announcement = Announce(OnTheStrokeInProgress(0));

        Assert.Equal(MagnetJoin.CloseRing, announcement?.Join);
        Assert.Equal(new TextKey("tools.snap.close_ring"), announcement?.Text);
    }

    // CA-H044-2, CU-11: a ring of 2 nodes.
    [Fact]
    public void OnTheFirstPointOfTheStrokeInProgress_WithTwoNodes_CannotJoinByTheRing()
    {
        _plan.PlacePoint(100, 100);
        _plan.PlacePoint(120, 100);

        var announcement = Announce(OnTheStrokeInProgress(0));

        AssertCannotJoin(announcement, RoadPlanReasons.MinRing);
    }

    // CA-H044-1: the plan itself, as the network.
    [Fact]
    public void OnTheEndOfAFinishedStrokeOfThePlan_ExtendsIt()
    {
        var stroke = FinishedStroke((100, 100), (120, 100), (140, 100));

        Assert.Equal(MagnetJoin.Extend, Announce(OnThePlan(stroke, 2))?.Join);
    }

    [Fact]
    public void OnAMiddlePointOfAFinishedStrokeOfThePlan_JoinsItFromTwoToThree()
    {
        var stroke = FinishedStroke((100, 100), (120, 100), (140, 100));
        _plan.PlacePoint(120, 80);

        var announcement = Announce(OnThePlan(stroke, 1));

        Assert.Equal(MagnetJoin.NodeJoin, announcement?.Join);
        Assert.Equal((2, 3), (announcement?.BranchesBefore, announcement?.BranchesAfter));
    }

    [Fact]
    public void OnASpanOfAFinishedStrokeOfThePlan_IsAJunctionInT()
    {
        var stroke = FinishedStroke((100, 100), (140, 100));
        _plan.PlacePoint(120, 80);
        var foot = new MagnetResult(new Mm2(120_000, 100_000), default, MagnetTarget.PlanSpan) { Stroke = stroke, PointIndex = -1 };

        Assert.Equal(MagnetJoin.TJunction, Announce(foot)?.Join);
    }

    // CA-H044-1, CU-02: the new span crosses the section on its way to the end of a stroke of the plan.
    [Fact]
    public void TheNewSpanCrossesASection_IsACrossingInX()
    {
        var stroke = FinishedStroke((20, 15), (40, 15));
        _plan.PlacePoint(20, 5);

        var announcement = Announce(OnThePlan(stroke, 0));

        Assert.Equal(MagnetJoin.Crossing, announcement?.Join);
        Assert.Equal(new TextKey("tools.snap.crossing"), announcement?.Text);
    }

    // Previa r1044, finding 5: the foot on an oblique section is rounded to the millimetre, here a fraction of one past
    // its axis, and the straight line to it from the other side is still no crossing, in the network or in the plan.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OnAnObliqueSection_WithTheFootRoundedPastItsAxis_IsAJunctionInT(bool inThePlan)
    {
        var onIt = inThePlan ? OnAnObliqueSpanOfThePlan() : OnAnObliqueSectionOfTheNetwork();
        _plan.PlacePoint(60, 60);

        Assert.Equal(MagnetJoin.TJunction, Announce(onIt)?.Join);
    }

    // Previa r1044, finding 5: the same on the way out of such a foot.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LeavingAFootRoundedPastAnObliqueSection_IsNoCrossing(bool inThePlan)
    {
        _ = inThePlan ? OnAnObliqueSpanOfThePlan() : OnAnObliqueSectionOfTheNetwork();
        var stroke = FinishedStroke((60, 60), (70, 60));
        _plan.PlacePoint(FootOnTheOblique.X / 1000.0, FootOnTheOblique.Z / 1000.0);

        Assert.Equal(MagnetJoin.Extend, Announce(OnThePlan(stroke, 0))?.Join);
    }

    // Previa r1044, finding 5: ending a few millimetres past the oblique axis is still a crossing.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EndingJustPastAnObliqueSection_IsStillACrossingInX(bool inThePlan)
    {
        _ = inThePlan ? OnAnObliqueSpanOfThePlan() : OnAnObliqueSectionOfTheNetwork();
        var stroke = FinishedStroke((FootOnTheOblique.X / 1000.0, (FootOnTheOblique.Z - 3) / 1000.0), (55, 30));
        _plan.PlacePoint(60, 60);

        Assert.Equal(MagnetJoin.Crossing, Announce(OnThePlan(stroke, 0))?.Join);
    }

    // Previa r572 M1: a curved road leaves the node along its tangent, as the evaluator reads it (AxisBranch), not
    // along its first chord, which strays from it by up to half the angle of a chord. Branches 1° either side of
    // union_angulo_min_grados from the tangent, on the side where the chord would give the other answer.
    [Theory]
    [InlineData(29, MagnetJoin.CannotJoin)]
    [InlineData(-31, MagnetJoin.NodeJoin)]
    public void OnANodeOfACurvedRoad_TheAngleIsToItsTangent(int fromTheTangent, MagnetJoin expected)
    {
        var node = _network.AddNode(Centre, 0);
        var westAt = new Mm2(Centre.X - 20_000, Centre.Z);
        AddSection(_network.AddNode(westAt, 0), westAt, node, Centre);
        var eastAt = new Mm2(Centre.X + ArcChordMm, Centre.Z);
        AddSection(node, Centre, _network.AddNode(eastAt, 0), eastAt, ArcSagittaMm);
        PlaceAt(Centre, TangentDegrees(Centre, ArcCentre(Centre)) + fromTheTangent, metres: 10);

        Assert.Equal(expected, Announce(OnTheNode(node.Value, Centre))?.Join);
    }

    // Previa r572 M1: the two halves of a curved section at the foot leave along its tangent there.
    [Theory]
    [InlineData(29, MagnetJoin.CannotJoin)]
    [InlineData(-31, MagnetJoin.TJunction)]
    public void OnACurvedSection_TheAngleIsToItsTangentAtTheFoot(int fromTheTangent, MagnetJoin expected)
    {
        var (startAt, endAt) = (new Mm2(40_000, 80_000), new Mm2(40_000 + ArcChordMm, 80_000));
        var section = AddSection(_network.AddNode(startAt, 0), startAt, _network.AddNode(endAt, 0), endAt, ArcSagittaMm);
        var axis = Publish().Axis(section.Value).Span;
        var foot = axis[(axis.Length / 2) + 1];
        PlaceAt(foot, TangentDegrees(foot, ArcCentre(startAt)) + fromTheTangent, metres: 10);

        var onIt = new MagnetResult(foot, new Anchor(AnchorKind.Segment, section.Value), MagnetTarget.Section) { PointIndex = -1 };

        Assert.Equal(expected, Announce(onIt)?.Join);
    }

    // Previa r572 M2: a road whose stroke runs a line into an arc leaves the node along the line, where the
    // evaluator stops the branch (AxisBranch.StopsOf), not along an arc fitted through the line and the first chord
    // of the curve, which strays from it by about 1° with chords of 0.65 m. Branches half a degree either side of
    // union_angulo_min_grados from the line, on both sides.
    [Theory]
    [InlineData(29.5, MagnetJoin.CannotJoin)]
    [InlineData(30.5, MagnetJoin.NodeJoin)]
    [InlineData(-29.5, MagnetJoin.CannotJoin)]
    [InlineData(-30.5, MagnetJoin.NodeJoin)]
    public void OnANodeOfALineIntoACurve_TheAngleIsToTheLine(double fromTheLine, MagnetJoin expected)
    {
        var node = _network.AddNode(Centre, 0);
        var westAt = new Mm2(Centre.X - 20_000, Centre.Z);
        AddSection(_network.AddNode(westAt, 0), westAt, node, Centre);
        AddLineIntoACurve(node, Centre);
        PlaceAt(Centre, fromTheLine, metres: 10);

        Assert.Equal(expected, Announce(OnTheNode(node.Value, Centre))?.Join);
    }

    // Previa r572 M2: the half of the section from a foot on its line towards its curve leaves along the line.
    [Theory]
    [InlineData(29.5, MagnetJoin.CannotJoin)]
    [InlineData(30.5, MagnetJoin.TJunction)]
    [InlineData(-29.5, MagnetJoin.CannotJoin)]
    [InlineData(-30.5, MagnetJoin.TJunction)]
    public void OnTheLineOfASectionNextToItsCurve_TheAngleIsToTheLine(double fromTheLine, MagnetJoin expected)
    {
        var section = AddLineIntoACurve(_network.AddNode(Centre, 0), Centre);
        var foot = new Mm2(Centre.X + LineIntoCurveMm - 5_000, Centre.Z);
        PlaceAt(foot, fromTheLine, metres: 10);

        var onIt = new MagnetResult(foot, new Anchor(AnchorKind.Segment, section.Value), MagnetTarget.Section) { PointIndex = -1 };

        Assert.Equal(expected, Announce(onIt)?.Join);
    }

    // CA-H046b-5 (P3 of the previa r570): a T on the line of a stroke of the plan next to a bend the assembler rounds
    // with the minimum radius. The evaluator reads the branch towards the bend over the fitted stroke, which stops
    // where the line meets the arc, not over the corner as it was drawn (an arc fitted through it strays by degrees).
    // Branches half a degree either side of union_angulo_min_grados from the line, on both sides.
    [Theory]
    [InlineData(29.5, MagnetJoin.CannotJoin)]
    [InlineData(30.5, MagnetJoin.TJunction)]
    [InlineData(-29.5, MagnetJoin.CannotJoin)]
    [InlineData(-30.5, MagnetJoin.TJunction)]
    public void OnTheLineOfAStrokeOfThePlanNextToARoundedBend_TheAngleIsToTheFittedLine(double fromTheLine, MagnetJoin expected)
    {
        var stroke = FinishedStroke((100, 100), (120, 100), BendOf60DegreesFrom(120, 100));
        var foot = new MagnetResult(FootNextToTheBend, default, MagnetTarget.PlanSpan) { Stroke = stroke, PointIndex = -1 };
        // Short enough not to cross the side after the bend on the north.
        PlaceAt(FootNextToTheBend, fromTheLine, metres: 3);

        var announcement = MagnetAnnouncement.Of(foot, _plan, Publish(), Rules, WithTheClick(foot));

        Assert.Equal(expected, announcement?.Join);
    }

    // Story 079: the stroke in progress is split at its curves as well, so a T on one of its spans is read off its
    // fitted line too.
    [Theory]
    [InlineData(-29.5, MagnetJoin.CannotJoin)]
    [InlineData(-30.5, MagnetJoin.TJunction)]
    public void OnTheLineOfTheStrokeInProgressNextToARoundedBend_TheAngleIsToTheFittedLine(double fromTheLine, MagnetJoin expected)
    {
        foreach (var (x, z) in new[] { (100, 100), (120, 100), BendOf60DegreesFrom(120, 100), (170, 120) })
        {
            _plan.PlacePoint(x, z);
        }

        PlaceAt(FootNextToTheBend, fromTheLine, metres: 12);
        var foot = new MagnetResult(FootNextToTheBend, default, MagnetTarget.PlanSpan) { PointIndex = -1 };

        var announcement = MagnetAnnouncement.Of(foot, _plan, Publish(), Rules, WithTheClick(foot));

        Assert.Equal(expected, announcement?.Join);
    }

    // Story 079 (guard): with a rounded bend in the stroke in progress as well, the section the click ends starts at a
    // node of that curve, and the plan is still read as fitted.
    [Theory]
    [InlineData(-29.5, MagnetJoin.CannotJoin)]
    [InlineData(-30.5, MagnetJoin.TJunction)]
    public void AfterABendOfTheStrokeInProgress_TheAngleIsStillToTheFittedLine(double fromTheLine, MagnetJoin expected)
    {
        var stroke = FinishedStroke((100, 100), (120, 100), BendOf60DegreesFrom(120, 100));
        var foot = new MagnetResult(FootNextToTheBend, default, MagnetTarget.PlanSpan) { Stroke = stroke, PointIndex = -1 };
        _plan.PlacePoint(100, 112);
        PlaceAt(FootNextToTheBend, fromTheLine, metres: 12);

        var announcement = MagnetAnnouncement.Of(foot, _plan, Publish(), Rules, WithTheClick(foot));

        Assert.Equal(expected, announcement?.Join);
    }

    // CA-H046b-5: the new branch is read off the fitted stroke of the click as well, up to the cursor: a join to a
    // middle point of the plan still has its two branches and the new one.
    [Fact]
    public void OnAMiddlePointOfThePlan_WithTheFittedPlan_JoinsItFromTwoToThree()
    {
        var stroke = FinishedStroke((100, 100), (120, 100), (140, 100));
        _plan.PlacePoint(120, 80);
        var onIt = OnThePlan(stroke, 1);

        var announcement = MagnetAnnouncement.Of(onIt, _plan, Publish(), Rules, WithTheClick(onIt));

        Assert.Equal(MagnetJoin.NodeJoin, announcement?.Join);
        Assert.Equal((2, 3), (announcement?.BranchesBefore, announcement?.BranchesAfter));
    }

    // Previa r590 M1: a T on a span of the stroke in progress reads its branches off that stroke, not off the halves
    // of a finished stroke of the plan nearby, even when the assembler leaves the stroke in progress one section with
    // the click. The finished one runs almost along the new branch: read off it, the angle would forbid the T.
    [Fact]
    public void OnASpanOfTheStrokeInProgress_WithAFinishedStrokeNearby_IsAJunctionInTWithTheFittedPlan()
    {
        FinishedStroke((105, 160), (115, 160));
        foreach (var (x, z) in new[] { (100, 100), (140, 100), (140, 130), (110, 130) })
        {
            _plan.PlacePoint(x, z);
        }

        var foot = new MagnetResult(new Mm2(110_000, 100_000), default, MagnetTarget.PlanSpan) { PointIndex = -1 };

        var announcement = MagnetAnnouncement.Of(foot, _plan, Publish(), Rules, WithTheClick(foot));

        Assert.Equal(MagnetJoin.TJunction, announcement?.Join);
    }

    // CA-H044-4
    [Theory]
    [InlineData("tools.snap.t_junction")]
    [InlineData("tools.snap.crossing")]
    [InlineData("tools.snap.node_join")]
    [InlineData("tools.snap.extend")]
    [InlineData("tools.snap.close_ring")]
    [InlineData("tools.snap.cannot_join")]
    [InlineData("tools.snap.zoom_in_to_join")]
    public void EveryKeyOfTheAnnouncement_HasATextInEachLanguage(string key)
    {
        var data = LocaleData.Base();

        foreach (var language in new[] { "en", "es" })
        {
            var text = data.Translated[language].SingleOrDefault(entry => entry.Key == key)?.Text;

            Assert.False(string.IsNullOrWhiteSpace(text), $"'{key}' has no text in '{language}'.");
        }
    }

    // CA-H044-4: the two numbers of a join to a node are in both texts.
    [Theory]
    [InlineData("en")]
    [InlineData("es")]
    public void TheTextOfAJoinToANode_HasTheBranchesBeforeAndAfter(string language)
    {
        var text = LocaleData.Base().Translated[language].Single(entry => entry.Key == "tools.snap.node_join").Text;

        Assert.Contains("{before", text, StringComparison.Ordinal);
        Assert.Contains("{after", text, StringComparison.Ordinal);
    }

    private static TextKey ReasonKey(string code) => new($"tools.reason.{code}");

    private static void AssertCannotJoin(MagnetAnnouncement? announcement, string reason)
    {
        Assert.Equal(MagnetJoin.CannotJoin, announcement?.Join);
        Assert.Equal(new TextKey("tools.snap.cannot_join"), announcement?.Text);
        Assert.Equal(ReasonKey(reason), announcement?.Reason);
    }

    private MagnetAnnouncement? Announce(MagnetResult result) => MagnetAnnouncement.Of(result, _plan, Publish(), Rules);

    private MagnetResult OnAnObliqueSectionOfTheNetwork()
    {
        var section = AddSection(
            _network.AddNode(ObliqueStart, 0), ObliqueStart, _network.AddNode(ObliqueEnd, 0), ObliqueEnd);
        return new(FootOnTheOblique, new Anchor(AnchorKind.Segment, section.Value), MagnetTarget.Section) { PointIndex = -1 };
    }

    private MagnetResult OnAnObliqueSpanOfThePlan()
    {
        var stroke = FinishedStroke(
            (ObliqueStart.X / 1000.0, ObliqueStart.Z / 1000.0), (ObliqueEnd.X / 1000.0, ObliqueEnd.Z / 1000.0));
        return new(FootOnTheOblique, default, MagnetTarget.PlanSpan) { Stroke = stroke, PointIndex = -1 };
    }

    private MagnetResult OnTheSection(Mm2 foot) =>
        new(foot, new Anchor(AnchorKind.Segment, _section), MagnetTarget.Section) { PointIndex = -1 };

    private static MagnetResult OnTheNode(long node, Mm2 at) =>
        new(at, new Anchor(AnchorKind.Node, node), MagnetTarget.Node) { PointIndex = -1 };

    private MagnetResult OnTheStrokeInProgress(int index) =>
        new(_plan.CurrentPlanStroke!.Points[index], default, MagnetTarget.PlanPoint) { PointIndex = index };

    private static MagnetResult OnThePlan(PlanStroke stroke, int index) =>
        new(stroke.Points[index], default, MagnetTarget.PlanPoint) { Stroke = stroke, PointIndex = index };

    // The stroke in progress ends that many metres from the point, at that angle anticlockwise from the east (north is −Z).
    private void PlaceAt(Mm2 from, double degrees, int metres)
    {
        var radians = degrees * Math.PI / 180;
        _plan.PlacePoint((from.X / 1000.0) + (metres * Math.Cos(radians)), (from.Z / 1000.0) - (metres * Math.Sin(radians)));
    }

    // The plan as the click on the result leaves it, fitted by the assembler of the tool, as the ghost cuts it.
    private RoadPlan WithTheClick(MagnetResult click)
    {
        var current = _plan.CurrentPlanStroke!;
        var withTheClick = new PlanStroke(
            [.. current.Points, click.Point], [.. current.Anchors, click.Anchor], [.. current.Spans, default(PlanSpan)]);
        return new RoadPlanAssembler(WidthMm, typeId: 0, TestStrokeLimits.Dirt).Assemble([.. _plan.Strokes, withTheClick]).Plan;
    }

    // 20 m on from the point, turned 60° to the left (north, −Z) from the east.
    private static (double X, double Z) BendOf60DegreesFrom(double x, double z) =>
        (x + (20 * Math.Cos(Math.PI / 3)), z - (20 * Math.Sin(Math.PI / 3)));

    private PlanStroke FinishedStroke(params (double X, double Z)[] points)
    {
        foreach (var (x, z) in points)
        {
            _plan.PlacePoint(x, z);
        }

        _plan.FinishStroke();
        return _plan.Strokes[^1];
    }

    private long RoadInLineThroughTheCentre()
    {
        var (westAt, eastAt) = (new Mm2(40_000, 50_000), new Mm2(60_000, 50_000));
        var centre = _network.AddNode(Centre, 0);
        AddSection(_network.AddNode(westAt, 0), westAt, centre, Centre);
        AddSection(centre, Centre, _network.AddNode(eastAt, 0), eastAt);
        return centre.Value;
    }

    // Five branches of 10 m, 72° apart, starting to the east.
    private long StarOfFiveBranches()
    {
        var centre = _network.AddNode(Centre, 0);
        for (var i = 0; i < 5; i++)
        {
            var radians = i * 72 * Math.PI / 180;
            var end = new Mm2(Centre.X + (int)Math.Round(10_000 * Math.Cos(radians)), Centre.Z - (int)Math.Round(10_000 * Math.Sin(radians)));
            AddSection(centre, Centre, _network.AddNode(end, 0), end);
        }

        return centre.Value;
    }

    // The centre of the arc of ArcSagittaMm that goes east from that point, bulging to the north (−Z).
    private static (double X, double Z) ArcCentre(Mm2 start)
    {
        var (halfChord, sagitta) = (ArcChordMm / 2.0, (double)ArcSagittaMm);
        var radius = ((halfChord * halfChord) + (sagitta * sagitta)) / (2 * sagitta);
        return (start.X + halfChord, start.Z - sagitta + radius);
    }

    // The way east along the arc at a point of it, anticlockwise from the east: square to the radius there.
    private static double TangentDegrees(Mm2 at, (double X, double Z) centre) =>
        (Math.Atan2(-(at.Z - centre.Z), at.X - centre.X) * 180 / Math.PI) - 90;

    // A line east of LineIntoCurveMm from the point, then the arc of ArcChordMm that turns 60° to the left from it,
    // as the straight tool rounds a bend: its stroke has the point where they meet.
    private RoadSectionId AddLineIntoACurve(RoadNodeId start, Mm2 startAt)
    {
        var joint = new Mm2(startAt.X + LineIntoCurveMm, startAt.Z);
        var endAt = new Mm2(joint.X + (int)Math.Round(ArcChordMm * Math.Cos(Math.PI / 6)), joint.Z - (ArcChordMm / 2));
        var stroke = new Stroke(
            [new StrokePoint(startAt), new StrokePoint(joint), new StrokePoint(endAt)],
            [default, new Primitive(-ArcSagittaMm)]);
        return AddSection(start, _network.AddNode(endAt, 0), stroke);
    }

    private RoadSectionId AddSection(RoadNodeId start, Mm2 startAt, RoadNodeId end, Mm2 endAt, int sagittaMm = 0) =>
        AddSection(start, end, new Stroke([new StrokePoint(startAt), new StrokePoint(endAt)], [new Primitive(sagittaMm)]));

    private RoadSectionId AddSection(RoadNodeId start, RoadNodeId end, Stroke stroke) =>
        _network.AddSection(new RoadSectionDraft(
            _road, start, end, 0, WidthMm, RoadPlanMode.Straight, RoadProfileMode.FollowTerrain, stroke));

    private PublishedRoadNetwork Publish()
    {
        var registry = new PublisherRegistry();
        registry.Register(new RoadNetworkPublisher(_network));
        registry.Publish(ContextOf(1));
        return Take(registry.View).Shared<PublishedRoadNetwork>()[0];
    }
}
