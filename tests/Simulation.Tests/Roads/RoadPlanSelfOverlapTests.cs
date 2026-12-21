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

    public static TheoryData<string> Overlapping => ["triangle", "loop", "p"];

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
        _ => StraightStrokeTests.Turning(int.Parse(input["turn ".Length..], System.Globalization.CultureInfo.InvariantCulture)),
    };

    private static HashSet<string> Codes(RoadPlan plan)
    {
        var evaluation = new PlanEvaluation();
        new RoadPlanEvaluator(Rules).Evaluate(plan, new RoadTestWorld(new PieceTestNetwork(), TestTerrain.Flat), evaluation);

        return [.. evaluation.Parts.SelectMany(part => part.Reasons).Select(reason => reason.Code)];
    }
}
