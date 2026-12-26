using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Tests.Geometry;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// The plans of the story and what is asked of them.
public sealed partial class CurveNodeBesideACrossingTests
{
    private const int LastLineMm = 10_000;

    // At 35° on 1.5 m, N this far from X no longer touches B.
    private const int OutOfTouchMm = 2_700;

    // At 35° N this far from X is the spacing away from a built road, so that the piece from X to N is not taken for a
    // part of that road (RoadPlanGraph.FindReused, rule 1).
    private const int OutOfReuseMm = 3_500;

    // The least angle of two narrow roads, as data/ has it.
    private static double LeastNarrowDegrees =>
        Math.Atan2(Rules.JunctionLimits.Angles.NarrowRoadMinimum.ScaledSine, Rules.JunctionLimits.Angles.NarrowRoadMinimum.ScaledCosine)
        * 180 / Math.PI;

    private static StrokeNodesTests.Path AwayFromB(StrokeNodesTests.Path path) => path.Arc(-60).Line(LastLineMm);

    private static StrokeNodesTests.Path TowardsEast(StrokeNodesTests.Path path) => path.Arc(60).Line(LastLineMm);

    private static StrokeNodesTests.Path TowardsSouth(StrokeNodesTests.Path path) => path.Arc(60).Line(LastLineMm);

    private static StrokeNodesTests.Path PathFrom(double headingDegrees) => new(X.X, X.Z, headingDegrees);

    // B runs east through X; the trace crosses it at that angle towards the north (or is born on it, tee) and has its
    // node of a curve that far from X, the rest of it walked from N. A positive turn goes towards B.
    private static RoadPlan Crossing(
        double degrees, double nodeMm, Func<StrokeNodesTests.Path, StrokeNodesTests.Path> rounding, bool tee = false) =>
        new([RoadB(Narrowest), .. Trace(-degrees, nodeMm, rounding, tee, Narrowest)]);

    // A road square to a straight trace at that angle, born on it that far from X, away from B.
    private static RoadPlan BornPast(double degrees, int fromXMm)
    {
        var foot = At(X, Direction(-degrees), fromXMm);

        return new([Section(Narrowest, foot, At(foot, Direction(-degrees - 90), 12_000))]);
    }

    // CA-1b: the first branch east through X, rounded towards the south; the second at that angle towards the north,
    // rounded away from the first.
    private static RoadPlan BothRounded(int widthMm, double degrees, double nodeMm) => new(
    [
        .. Trace(0, nodeMm, TowardsSouth, tee: false, widthMm),
        .. Trace(-degrees, nodeMm, AwayFromB, tee: false, widthMm),
    ]);

    private static List<RoadPlanSection> Trace(
        double headingDegrees, double nodeMm, Func<StrokeNodesTests.Path, StrokeNodesTests.Path> rounding, bool tee, int widthMm)
    {
        const int Before = 15_000;
        var direction = Direction(headingDegrees);
        var node = At(X, direction, nodeMm);

        return
        [
            Section(widthMm, tee ? X : At(X, direction, -Before), node),
            .. SectionsOf(rounding(new StrokeNodesTests.Path(node.X, node.Z, headingDegrees)).Build(), widthMm),
        ];
    }

    // One section per line or arc of the path.
    private static IEnumerable<RoadPlanSection> SectionsOf(Stroke path, int widthMm) =>
        Enumerable.Range(0, path.Primitives.Length).Select(i => new RoadPlanSection(
            new Stroke([path.Points[i], path.Points[i + 1]], [path.Primitives[i]]), widthMm));

    // The path with its last point, which rounding leaves a few millimetres off, on the given one.
    private static List<RoadPlanSection> Closed(StrokeNodesTests.Path path, Mm2 end, int? widthMm = null)
    {
        var stroke = path.Build();
        Assert.True(StrokeNodesTests.DistanceSquared(stroke.Points[^1].Position, end) < 100 * 100, $"{stroke.Points[^1].Position}");

        return [.. SectionsOf(new Stroke([.. stroke.Points[..^1], new(end)], stroke.Primitives), widthMm ?? Narrowest)];
    }

    // Two T, each on a road of 8 m square to the way there: a line, an arc and a line between them.
    private static RoadPlan Joined(int lineMm, double turnDegrees)
    {
        var chain = PathFrom(-90).Line(lineMm).Arc(turnDegrees).Line(lineMm).Build();

        return new(
        [
            Across(X, -90, Narrowest), .. SectionsOf(chain, Narrowest),
            Across(chain.Points[^1].Position, -90 + turnDegrees, Narrowest),
        ]);
    }

    // A road through a point, square to a heading, 8 m long unless given.
    private static RoadPlanSection Across(Mm2 at, double headingDegrees, int widthMm, int halfMm = 4_000)
    {
        var direction = Direction(headingDegrees + 90);

        return RoadPlanPiecesTests.Road(widthMm, At(at, direction, -halfMm), at, At(at, direction, halfMm));
    }

    // CA-13: it leaves X at 60° of B, runs beside it, goes round and comes back the same way from the other side.
    private static RoadPlan Ring() => new(
    [
        RoadB(Narrowest),
        .. Closed(
            PathFrom(-60).Line(TwoMetres).Arc(60).Line(4_000).Arc(-90).Line(4_000).Arc(-90)
                .Line(2 * ((TwoMetres / 2) + (3_000 * Math.Sin(Math.PI / 3)) + 4_000))
                .Arc(-90).Line(4_000).Arc(-90).Line(4_000).Arc(60).Line(TwoMetres),
            X),
    ]);

    // CA-14: a drop that leaves X at 30° of B, turns 300° on the minimum radius and comes back at 30° of B.
    private static RoadPlan ShortRing() => new(
    [
        RoadB(Widest),
        .. Closed(PathFrom(-30).Line(1_732).Arc(-75).Arc(-75).Arc(-75).Arc(-75).Line(1_732), X, Widest),
    ]);

    // CA-12: two T joined by a line of 2 m, arcs of 60° one way and the other, and a line of 2 m.
    private static RoadPlan Snake(int nodes)
    {
        var path = PathFrom(-30).Line(Spacing);
        for (var arc = 0; arc < nodes - 1; arc++)
        {
            path = path.Arc(arc % 2 == 0 ? -60 : 60);
        }

        var chain = path.Line(Spacing).Build();
        var heading = (nodes - 1) % 2 == 0 ? -30 : -90;

        return new(
        [
            Across(X, -30, Narrowest), .. SectionsOf(chain, Narrowest),
            Across(chain.Points[^1].Position, heading, Narrowest),
        ]);
    }

    // A street with two T whose roads leave it at that angle, as far apart as they are wide but for what the grid
    // rounds: a straight one, and one that bends 45° away from it at its node.
    private static RoadPlan SideBySide(double heading, int degrees, int nodeMm, bool bentIsFirst)
    {
        var along = Direction(heading);
        var other = At(X, along, (Widest + 0.25) / Math.Sin(degrees * Math.PI / 180));
        var (straight, bent) = bentIsFirst ? (other, X) : (X, other);
        var path = new StrokeNodesTests.Path(bent.X, bent.Z, heading - degrees).Line(nodeMm).Arc(bentIsFirst ? -45 : 45).Line(LastLineMm);

        return new(
        [
            Section(Widest, At(X, along, -20_000), X), Section(Widest, X, other), Section(Widest, other, At(X, along, 25_000)),
            Section(Widest, straight, At(straight, Direction(heading - degrees), 20_000)),
            .. SectionsOf(path.Build(), Widest),
        ]);
    }

    private static RoadPlanSection RoadB(int widthMm) => Section(widthMm, new(X.X - 25_000, X.Z), new(X.X + 25_000, X.Z));

    private static RoadPlanSection Section(int widthMm, Mm2 from, Mm2 to) => RoadPlanPiecesTests.Road(widthMm, from, to);

    private static RoadPlan Backwards(RoadPlan plan) => new([.. plan.Sections.Reverse()]);

    // The same strokes drawn from their other end.
    private static RoadPlan FromItsEnd(RoadPlan plan) => new([.. plan.Sections.Reverse().Select(section => section with
    {
        Stroke = new Stroke(
            [.. section.Stroke.Points.ToArray().Reverse()],
            [.. section.Stroke.Primitives.ToArray().Reverse().Select(primitive => new Primitive(-primitive.SagittaMm))]),
    })]);

    private static (double X, double Z) Direction(double headingDegrees)
    {
        var radians = headingDegrees * Math.PI / 180;

        return (Math.Cos(radians), Math.Sin(radians));
    }

    private static Mm2 At(Mm2 from, (double X, double Z) direction, double alongMm) => new(
        from.X + (int)Math.Round(alongMm * direction.X, MidpointRounding.AwayFromZero),
        from.Z + (int)Math.Round(alongMm * direction.Z, MidpointRounding.AwayFromZero));

    private static CurveNodeGame GameWith(RoadPlan built)
    {
        var game = new CurveNodeGame();
        Assert.True(game.Build(built).Applied);
        game.FinishAll();

        return game;
    }

    private static PlanEvaluation Preview(RoadPlan plan) => new CurveNodeGame().Preview(plan);

    private static ulong Hash(RoadPlan plan) => CurveNodeCrossTests.Hash(RoadPlanPiecesTests.Of(plan));

    private static CompoundJunction[] JunctionsOf(RoadPlan plan)
    {
        var network = new PieceTestNetwork();
        var graph = new RoadPlanGraph(plan, network, Rules);

        return [.. new PlanJunctionSet(network, Rules, graph.Stops, graph.Edges).Junctions.Where(junction => junction.BranchCount > 2)];
    }

    private static int[] EdgesOfTheJunctions(RoadPlan plan) => [.. JunctionsOf(plan).Select(PiecesOf)
        .Select(pieces => pieces.Pieces.ToArray().Sum(piece => piece.Contour.Length))];

    // Every junction of the network has a platform: a command that leaves one without it leaves a hole in the map.
    internal static void AssertEveryJunctionIsDrawn(CurveNodeGame game)
    {
        var ends = game.Live.SelectMany(section => new[] { section.Start, section.End }).Distinct()
            .Select(node => new RoadStop(RoadStopKind.ExistingNode, default, node.Value, null, false)).ToList();
        var junctions = new PlanJunctionSet(game.Network, Rules, ends, []).Junctions;

        Assert.All(junctions, junction => Assert.True(junction.Pieces is not null, $"{junction.Id}: {junction.Cause}"));
    }

    private static JunctionPieces PiecesOf(CompoundJunction junction)
    {
        Assert.True(junction.Pieces is not null, $"{junction.Cause}");

        return junction.Pieces!;
    }

    // The junctions of a plan of one crossing at X with every node where it is drawn, as the build would have them if
    // no end were moved.
    private static PlanJunctionSet OnTheJunctions(RoadPlan plan)
    {
        var edges = new List<PlanEdge>();
        for (var i = 0; i < plan.Sections.Length; i++)
        {
            var section = plan.Sections[i];
            var axis = RoadPlanTopology.SampleAxis(section.Stroke);
            var goesThroughX = axis.Length == 2 && axis[0] != X && axis[1] != X
                && RoadPlanTopology.ClosestOn(axis, X).SquaredDistanceMm2 <= 2;
            foreach (var piece in goesThroughX ? new Mm2[][] { [axis[0], X], [X, axis[1]] } : [axis])
            {
                edges.Add(new(i, NewNode(piece[0]), NewNode(piece[^1]), piece, section.WidthMm, section.Stroke, section.TypeId));
            }
        }

        var stops = edges.SelectMany(edge => new[] { edge.From, edge.To }).ToList();

        return new(new PieceTestNetwork(), Rules, stops, edges);
    }

    private static RoadStop NewNode(Mm2 at) => new(RoadStopKind.NewNode, at, 0, null, false);

    private static void AssertFits(RoadPlan plan)
    {
        var set = OnTheJunctions(plan);
        var junction = Assert.Single(set.Junctions, junction => junction.BranchCount > 2);
        Assert.Null(junction.Cause);
        AssertPartitionOf(RoadPlanPieces.Of(set, plan.Sections), plan);
        Assert.Empty(ContactsOf(set));
    }

    private static bool OverlapsOnTheJunctions(RoadPlan plan)
    {
        var set = OnTheJunctions(plan);
        var causes = set.Junctions.Where(junction => junction.Cause is not null).Select(junction => junction.Cause!.Value.Reason).ToList();
        Assert.All(causes, cause => Assert.Equal(JunctionLimits.OverlapReason, cause));

        return causes.Count > 0 || ContactsOf(set).Any();
    }

    // The pairs of roads that touch with no common node, as the evaluator looks for them.
    private static IEnumerable<(long First, long Second)> ContactsOf(PlanJunctionSet set) => set.Edges
        .SelectMany((first, i) => set.Edges.Skip(i + 1).Select(second => (First: first, Second: second)))
        .Where(pair => !ShareANode(pair.First, pair.Second) && !AreInARow(set, pair.First, pair.Second))
        .Where(pair => set.Curves.Touch(pair.First, pair.Second))
        .Select(pair => (pair.First.SegmentId, pair.Second.SegmentId));

    private static bool ShareANode(JunctionEdge first, JunctionEdge second) =>
        first.From == second.From || first.From == second.To || first.To == second.From || first.To == second.To;

    // The evaluator looks at a road joined to another through nodes of curves as one axis.
    private static bool AreInARow(PlanJunctionSet set, JunctionEdge first, JunctionEdge second) => set.Edges.Any(between =>
        ShareANode(first, between) && ShareANode(between, second) && set.IsCurveNode(between.From) && set.IsCurveNode(between.To));

    // How far from X, along the last branch of the crossing, its platform ends.
    private static long CutOf(RoadPlan plan)
    {
        var junction = Assert.Single(JunctionsOf(plan));

        return PiecesOf(junction).Branches.ToArray().Max(branch => branch.Axis.GoesOn ? branch.Cut : 0);
    }

    // On the map of CurveNodeGame, 128 cells wide.
    private static Mm2 CentreOf(CellIndex cell)
    {
        const int WidthCells = 128;
        var (column, row) = (cell.Value % WidthCells, cell.Value / WidthCells);

        return new((column * GridResolve.CellSizeMm) + (GridResolve.CellSizeMm / 2), (row * GridResolve.CellSizeMm) + (GridResolve.CellSizeMm / 2));
    }

    private static void AssertPartitionOf(RoadPieces pieces, RoadPlan plan) => RoadPieceChecks.AssertPartition(
        pieces,
        [.. plan.Sections.Select(section => new DrawnRoad(RoadPlanTopology.SampleAxis(section.Stroke), section.WidthMm))]);

    private static void AssertNoOverlap(PlanEvaluation evaluation) =>
        Assert.True(!CodesOf(evaluation).Contains(RoadPlanReasons.Overlap), Describe(evaluation));

    private static void AssertOverlap(PlanEvaluation evaluation) =>
        Assert.True(CodesOf(evaluation).Contains(RoadPlanReasons.Overlap), Describe(evaluation));

    private static void AssertBuildable(PlanEvaluation evaluation) =>
        Assert.True(evaluation.Parts.All(part => part.Class != PlanPartClass.NotBuildable), Describe(evaluation));

    private static string Describe(PlanEvaluation evaluation) => string.Join(", ", evaluation.Parts.Select(part =>
        $"{part.Class}: {string.Join(" ", part.Reasons.Select(reason => $"{reason.Code}({string.Join(";", reason.Parameters)})"))}"));

    private static string Summary(PlanEvaluation evaluation) => string.Join(" | ", evaluation.Parts
        .Select(part => $"{part.Class}: {string.Join(" ", part.Reasons.Select(reason => reason.Code).Distinct().Order(StringComparer.Ordinal))}")
        .Order(StringComparer.Ordinal));

    private static SortedSet<string> CodesOf(PlanEvaluation evaluation) =>
        new(evaluation.Parts.SelectMany(part => part.Reasons).Select(reason => reason.Code), StringComparer.Ordinal);
}
