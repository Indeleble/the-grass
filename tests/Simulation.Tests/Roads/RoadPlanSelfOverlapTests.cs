using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Tests.Geometry;
using Xunit;
using static TheGrass.Simulation.Tests.Roads.RoadPieceChecks;

namespace TheGrass.Simulation.Tests.Roads;

// Story herramientas-de-trazado 065a: a strip whose axis comes back within its width of itself, without crossing
// it, is cut square where its ring stops being simple, and the evaluator rejects it with self_overlap. Every input
// goes through StraightStroke.Round, as the tool does.
public sealed class RoadPlanSelfOverlapTests
{
    private const int Width = 4_000;
    private const int OffMapMarginMm = 100_000;

    // The vertex the stroke of story 082 (CA-2) crosses itself through.
    private static readonly Mm2 B = new(20_000, 0);

    private static RoadPlanRules Rules => RoadRulesOfData.Rules;

    private static StraightStrokeLimits Limits => new(
        new CurveLimits(Rules.Types[0].MinCurveRadiusMm, Rules.JunctionShape.ToleranceMm), Rules.JunctionLimits);

    // caminosmal4: its end passes 693 mm from the axis of its first line.
    private static Mm2[] Triangle => [new(0, 0), new(8_000, -12_000), new(16_000, -4_000), new(1_500, -1_000)];

    // Its end passes 1500 mm from its first line.
    private static Mm2[] Loop => [new(0, 0), new(20_000, 0), new(20_000, 20_000), new(0, 20_000), new(0, 1_500)];

    // Its end stays 6000 mm from its first line, more than the width.
    private static Mm2[] OpenLoop => [new(0, 0), new(20_000, 0), new(20_000, 20_000), new(0, 20_000), new(0, 6_000)];

    // Its end comes back 1500 mm from the middle of its first line, with both ends 25 m apart (previa r520, H2).
    private static Mm2[] PShape => [new(0, -20_000), new(0, 20_000), new(15_000, 20_000), new(15_000, 5_000), new(1_500, 5_000)];

    // Story 082 (cami_01): its end lies on its first line, 5 m from its start, with no node there.
    private static Mm2[] EndOnItsLine => [new(0, 0), new(20_000, 0), new(20_000, 20_000), new(0, 20_000), new(5_000, 0)];

    // Story 082 (CA-4): the smallest closed stroke, its last point its first, a ring of one node.
    private static Mm2[] ClosedTriangle => [new(0, 0), new(20_000, 0), new(10_000, 15_000), new(0, 0)];

    // Story 082 (CA-2): its fourth line, from D to E, crosses through B, a vertex of the stroke where it turns.
    private static Mm2[] ThroughAVertex => [new(0, 0), B, new(20_000, 20_000), new(10_000, 10_000), new(30_000, -10_000)];

    // Previa r667 (M1): its fourth line crosses its first at a few degrees, 3 mm before the vertex where it turns.
    private static Mm2[] GrazingCrossing =>
        [new(0, 0), new(19_860, -679), new(19_860, -20_679), new(4_850, -301), new(27_843, -880)];

    // Previa r667 (m2): the P, closed at the vertex where its first bend starts (0, 16 999 once rounded), and the same
    // 1 mm beside it: its end touches its own axis there as on a line (CA-H082-1).
    private static Mm2[] EndOnItsVertex => [.. PShape[..^1], new(0, 16_999)];

    private static Mm2[] EndBesideItsVertex => [.. PShape[..^1], new(1, 16_999)];

    public static TheoryData<string> Overlapping =>
        ["triangle", "loop", "p", "end on its line", "end on its vertex", "end beside its vertex"];

    public static TheoryData<string> NotOverlapping => ["open loop", "turn 30", "turn 45", "turn 90", "turn 135"];

    // CA-H065a-1: the premise first (one strip of one section, with no bend), then every contour simple; the parts
    // of that strip overlap on purpose (decision applied).
    [Theory]
    [MemberData(nameof(Overlapping))]
    public void StripPassingBesideItself_HasSimpleContours(string input)
    {
        var pieces = RoadPlanPiecesTests.Of(Plan(input));

        Assert.DoesNotContain(pieces.Pieces, piece => piece.Kind != RoadPieceKind.Strip);
        Assert.Single(pieces.Pieces.Select(piece => piece.Id).Distinct());
        AssertNoEdgesMeet(pieces, (first, second) => first.Id == second.Id);
    }

    // CA-H065a-2: the new reason is among the reasons (both are already rejected by node_spacing).
    [Theory]
    [MemberData(nameof(Overlapping))]
    public void StripPassingBesideItself_IsRejectedAsOverlappingItself(string input)
    {
        Assert.Contains(RoadPlanReasons.SelfOverlap, Codes(Plan(input)));
    }

    // CA-H065a-2 (previa r520, H2): with its ends far apart, nothing but self_overlap rejects the P.
    [Fact]
    public void StripComingBackBesideTheMiddleOfItself_IsRejectedOnlyAsOverlappingItself()
    {
        Assert.Equal([RoadPlanReasons.SelfOverlap], Codes(Plan("p")));
    }

    // CA-H065a-2, crossing the two detections and guarding against false positives: an end further than the width,
    // and the rounded bends of CA-H038-3, whose tangent points on a gentle bend are closer than the width.
    [Theory]
    [MemberData(nameof(NotOverlapping))]
    public void StripThatStaysAwayFromItself_IsOneStripWithoutSelfOverlap(string input)
    {
        var plan = Plan(input);

        Assert.DoesNotContain(RoadPlanReasons.SelfOverlap, Codes(plan));
        Assert.Single(RoadPlanPiecesTests.Of(plan).Pieces, piece => piece.Kind == RoadPieceKind.Strip);
    }

    // CA-H065a-2: both detections agree on every input.
    [Theory]
    [MemberData(nameof(Overlapping))]
    [MemberData(nameof(NotOverlapping))]
    public void EvaluatorAndPieces_AgreeOnWhereAStripOverlapsItself(string input)
    {
        var plan = Plan(input);

        var isCut = RoadPlanPiecesTests.Of(plan).Pieces.Count(piece => piece.Kind == RoadPieceKind.Strip) > 1;

        Assert.Equal(isCut, Codes(plan).Contains(RoadPlanReasons.SelfOverlap));
    }

    // CA-H065a-4 (a check, not a fix): a diagonal that crosses a loop twice at 30° gives a platform to both its
    // junctions of four branches, or the evaluator gives the reason of the angle. Finding of the check: neither;
    // the two crossings make a ring of two nodes (the eye between the diagonal and the loop), so the plan is
    // rejected with min_ring and, as story 067 draws rings, the crossings have no platform. It is noted in the
    // story and not fixed here; what is asserted is that the plan is rejected for one of the three reasons.
    [Fact]
    public void DiagonalCrossingALoopTwice_HasAPlatformAtEachCrossing_OrIsRejected()
    {
        Mm2[] loop = [new(0, 0), new(60_000, 0), new(60_000, 20_000), new(0, 20_000)];
        var plan = RoadPlanPiecesTests.Plan(
            new RoadPlanSection(StraightStroke.Round(OnTheMap(loop), Width, Limits)!.Stroke, Width),
            RoadPlanPiecesTests.Road(Width, OnTheMap([new(3_072, -4_000), new(51_569, 24_000)])));

        var platforms = RoadPlanPiecesTests.Of(plan).Pieces.Count(piece => piece.Kind == RoadPieceKind.Junction);
        var codes = Codes(plan);

        Assert.True(
            platforms == 2 || codes.Contains(RoadPlanReasons.JunctionAngle) || codes.Contains(RoadPlanReasons.MinRing),
            $"{platforms} platforms, reasons {string.Join(", ", codes)}");
        Assert.DoesNotContain(RoadPlanReasons.SelfOverlap, codes);
    }

    // CA-H082-1: the end on its own line is a vertex on a chord that is not next to it, at no distance.
    [Fact]
    public void EndOnItsOwnLine_IsFoundAgainstTheFirstChord()
    {
        var axis = Axis(Plan("end on its line"));

        Assert.Equal((axis.Length - 1, 0), AxisSelfOverlap.Find(axis, Width));
    }

    // Previa r667 (m2), the premise of the two inputs: once rounded, the end is within 1 mm of an interior vertex of
    // its own axis that is not next to it, so the contact is with a vertex and not with the middle of a chord.
    [Theory]
    [InlineData("end on its vertex")]
    [InlineData("end beside its vertex")]
    public void EndOnItsOwnVertex_IsWithinAMillimetreOfAnInteriorVertex(string input)
    {
        var axis = Axis(Plan(input));

        Assert.Contains(axis[1..^2], vertex => RoadPlanTopology.SquaredDistance(vertex, axis[^1]) <= 1);
    }

    // CA-H082-4 (previa r619, M2): a closed piece comes back to its own start, which is its node: min_ring, not
    // self_overlap, and it is not cut: its two strips are the two halves of a ring (067), as before the story.
    [Fact]
    public void ClosedStroke_IsARingAndNotOverlappingItself()
    {
        var plan = RoadPlanPiecesTests.Plan(
            new RoadPlanSection(StraightStroke.Round(OnTheMap(ClosedTriangle), Width, Limits)!.Stroke, Width));

        var codes = Codes(plan);

        Assert.Null(AxisSelfOverlap.Find(Axis(plan), Width));
        Assert.Equal(2, RoadPlanPiecesTests.Of(plan).Pieces.Count(piece => piece.Kind == RoadPieceKind.Strip));
        Assert.Contains(RoadPlanReasons.MinRing, codes);
        Assert.DoesNotContain(RoadPlanReasons.SelfOverlap, codes);
    }

    // CA-H082-2: a stroke crossing itself exactly through one of its vertices has a node X there, passed twice, as
    // any crossing of its own; and so does the same stroke moved 1 mm, crossing between two chords.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void StrokeCrossingItselfThroughAVertex_HasANodeXThere(int shiftMm)
    {
        Mm2[] points = [.. ThroughAVertex.Select((point, i) => i >= 3 ? new Mm2(point.X + shiftMm, point.Z) : point)];
        var plan = RoadPlanPiecesTests.Plan(RoadPlanPiecesTests.Road(Width, OnTheMap(points)));

        var stops = RoadPlanTopology.Resolve(plan, new PieceTestNetwork(), Rules).Single().Stops;

        Assert.Equal(4, stops.Length);
        Assert.Equal(stops[1].Identity, stops[2].Identity);
        Assert.InRange(RoadPlanTopology.SquaredDistance(stops[1].Position, OnTheMap([B])[0]), 0, 2);
        Assert.DoesNotContain(RoadPlanReasons.SelfOverlap, Codes(plan));
        AssertNoEdgesMeet(RoadPlanPiecesTests.Of(plan), (_, _) => true);
    }

    // CA-H082-2 (previa r667, M1): two chords crossing between their ends at a grazing angle, 3 mm short of a vertex,
    // have their crossing rounded off both of them; it is still a node X. The premise first: the rounded point is on
    // neither chord, where the test of the angles round a vertex would say they do not cross.
    [Fact]
    public void StrokeCrossingItselfAtAGrazingAngleBetweenTwoChords_HasANodeXThere()
    {
        var points = OnTheMap(GrazingCrossing);
        var plan = RoadPlanPiecesTests.Plan(RoadPlanPiecesTests.Road(Width, points));

        var stops = RoadPlanTopology.Resolve(plan, new PieceTestNetwork(), Rules).Single().Stops;

        Assert.Equal(4, stops.Length);
        Assert.NotEqual(0, Predicates.Orientation(points[0], points[1], stops[1].Position));
        Assert.NotEqual(0, Predicates.Orientation(points[3], points[4], stops[1].Position));
        Assert.Equal(stops[1].Identity, stops[2].Identity);
    }

    private static Mm2[] Axis(RoadPlan plan) => [.. plan.Sections[0].Stroke.Points.ToArray().Select(point => point.Position)];

    private static RoadPlan Plan(string input) =>
        RoadPlanPiecesTests.Plan(new RoadPlanSection(StraightStroke.Round(OnTheMap(Points(input)), Width, Limits)!.Stroke, Width));

    // The inputs of the story, moved away from the edges of the map so that off_map says nothing about them.
    private static Mm2[] OnTheMap(Mm2[] points) => [.. points.Select(point => new Mm2(point.X + OffMapMarginMm, point.Z + OffMapMarginMm))];

    private static Mm2[] Points(string input) => input switch
    {
        "triangle" => Triangle,
        "loop" => Loop,
        "p" => PShape,
        "open loop" => OpenLoop,
        "end on its line" => EndOnItsLine,
        "end on its vertex" => EndOnItsVertex,
        "end beside its vertex" => EndBesideItsVertex,
        _ => StraightStrokeTests.Turning(int.Parse(input["turn ".Length..], System.Globalization.CultureInfo.InvariantCulture)),
    };

    private static HashSet<string> Codes(RoadPlan plan)
    {
        var evaluation = new PlanEvaluation();
        new RoadPlanEvaluator(Rules).Evaluate(plan, new RoadTestWorld(new PieceTestNetwork(), TestTerrain.Flat), evaluation);

        return [.. evaluation.Parts.SelectMany(part => part.Reasons).Select(reason => reason.Code)];
    }
}
