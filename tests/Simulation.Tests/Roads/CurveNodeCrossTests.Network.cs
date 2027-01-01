using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TheGrass.Content;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Tests.Content;
using TheGrass.Simulation.Tests.Geometry;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using static TheGrass.Simulation.Tests.Roads.RoadPieceChecks;

namespace TheGrass.Simulation.Tests.Roads;

// Story 078, what the network does with the nodes of curves: building (CA-H078-1, 3, 4), joining (5), determinism (6),
// deleting and moving (8) and the heights (10).
public sealed partial class CurveNodeCrossTests
{
    private const int Wide = StrokeNodesTests.Wide;

    private static readonly string[] RejectedOnASplitPlan =
    [
        RoadPlanReasons.NodeSpacing, RoadPlanReasons.MinRadius, RoadPlanReasons.JunctionAngle, RoadPlanReasons.Overlap,
        RoadPlanReasons.MinRing,
    ];

    // CA-H078-1: the split plan of a turn of 90° builds 4 nodes and 3 sections, the arc kept as an arc; of 30°, 3 and 2.
    [Theory]
    [InlineData(90, 4, 3)]
    [InlineData(30, 3, 2)]
    public void SplitTurn_BuildsItsNodesAndSections_WithTheArcKept(int turnDegrees, int nodes, int sections)
    {
        var plan = Split(StrokeNodesTests.Round(Turning(turnDegrees)), Wide);
        var game = new CurveNodeGame();

        AssertBuildable(game.Preview(plan));
        Assert.True(game.Build(plan).Applied);

        Assert.Equal(nodes, game.Nodes.Length);
        var live = game.Live.ToList();
        Assert.Equal(sections, live.Count);
        foreach (var planned in plan.Sections.Where(section => ArcCount(section.Stroke) > 0))
        {
            Assert.Contains(live, section => Flat(section.Stroke) == Flat(planned.Stroke));
        }
    }

    // CA-H078-1, the plans of CA-H077-4: one frontier between a short and a long curve, and the chain of three turns
    // whose section with two curves is deleted with both.
    [Fact]
    public void PlansOfCAH0774_AreBuildable_AndTheSectionOfTwoCurvesGoesWithBoth()
    {
        var shortAndLong = new StrokeNodesTests.Path(60_000, 100_000, 0).Line(20_000).Arc(90).Line(Spacing - 1).Arc(20).Line(20_000).Build();
        AssertBuildable(new CurveNodeGame().Preview(Split(shortAndLong, Wide)));

        var game = new CurveNodeGame();
        var chain = Split(StrokeNodesTests.Round(StrokeNodesTests.Chain(3)), Wide);
        AssertBuildable(game.Preview(chain));
        Assert.True(game.Build(chain).Applied);
        var both = Assert.Single(game.Live, section => ArcCount(section.Stroke) == 2);

        Assert.True(game.Delete(both.Id).Applied);

        Assert.DoesNotContain(game.Live, section => ArcCount(section.Stroke) == 2);
        Assert.Equal(chain.Sections.Length - 1, game.Live.Count());
    }

    // CA-H078-3: built split, a plan has the nodes of the split and the crossings the same plan has built whole; no new
    // node closer than the spacing to a node of a curve. The plans either build rejects are left out and counted.
    [Fact]
    [Trait("Category", "Slow")]
    public void RandomPlans_BuildTheNodesOfTheSplitAndOfTheirCrossings()
    {
        var (grid, chain) = (new Random(77), new Random(177));
        var (compared, excluded) = (0, 0);
        for (var trial = 0; trial < 400; trial++)
        {
            foreach (var stroke in new[] { StrokeNodesTests.Round(GridStrokes.Next(grid)), StrokeNodesTests.Round(StrokeNodesTests.RandomChain(chain)) })
            {
                if (CompareBuilds(stroke))
                {
                    compared++;
                }
                else
                {
                    excluded++;
                }
            }
        }

        output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"compared {compared}, left out {excluded}"));
        Assert.True(compared >= 400, $"Only {compared} plans compared");
    }

    // CA-H078-3, found by the plans above (trial 195 of the grid): two sections of the plan that share a node of a curve
    // must not cross a millimetre beside it, a new node at no distance from their end. It threw in the profile.
    [Fact]
    public void SplitPlan_HasNoCrossingBesideTheNodeTwoSectionsShare()
    {
        var plan = new RoadPlan([.. new (int X, int Z, int Sagitta)[][]
        {
            [(90000, 80000, 0), (90000, 82754, 0)],
            [(90000, 82754, -1853), (95124, 84876, 0)],
            [(95124, 84876, 0), (97878, 82122, 0)],
            [(97878, 82122, 879), (102122, 82122, 0)],
            [(102122, 82122, 0), (110000, 90000, 0)],
        }.Select(points => new RoadPlanSection(
            new Stroke([new(new(points[0].X, points[0].Z)), new(new(points[1].X, points[1].Z))], [new Primitive(points[0].Sagitta)]),
            Wide))]);
        var game = new CurveNodeGame();
        PlanEvaluation? evaluation = null;

        var thrown = Record.Exception(() => evaluation = game.Preview(plan));

        Assert.Null(thrown);
        AssertBuildable(evaluation!);
        Assert.True(game.Build(plan).Applied);
        Assert.Equal(6, game.Nodes.Length);
    }

    // CA-H078-4 (CU-11): the loop of 20 × 20 m on the narrowest dirt road gives 11 nodes and 11 sections; its crossing
    // keeps four branches and does not fuse with the node of a curve 6 − r away.
    [Fact]
    public void Loop_Builds11NodesAnd11Sections()
    {
        var r = Rules.Types[0].MinCurveRadiusMm / 1_000.0;
        var crossing = Loop(0, 0);
        var near = Loop(0, -6 + r);
        var distanceSquared = StrokeNodesTests.DistanceSquared(crossing, near);
        var fusing = Rules.JunctionLimits.MinDistance.Between(Narrowest, Narrowest);
        Assert.True(
            (long)Spacing * Spacing <= distanceSquared && distanceSquared < fusing * fusing,
            $"data/ no longer leaves the node of the curve at {near} between the spacing and the fusing distance {fusing} mm");
        var game = new CurveNodeGame();

        Assert.True(game.Build(Split(Rounded(LoopClicks(), Narrowest), Narrowest)).Applied);

        Assert.Equal(11, game.Nodes.Length);
        Assert.Equal(11, game.Live.Count());
        Mm2[] expected =
        [
            Loop(-5, 0), Loop(-8, -6), crossing, Loop(20 - r, 0), Loop(20, r), Loop(20, 20 - r), Loop(20 - r, 20),
            Loop(r, 20), Loop(0, 20 - r), near, Loop(-r, -6),
        ];
        Assert.All(expected, position => Assert.Contains(game.Nodes, node => Math.Abs(node.X - position.X) <= 1 && Math.Abs(node.Z - position.Z) <= 1));
        Assert.Equal(4, game.BranchesAt(crossing));
        Assert.Equal(2, game.BranchesAt(game.Nodes.Single(node => StrokeNodesTests.DistanceSquared(node, near) <= 2)));
    }

    // CA-H078-2 on the loop (previa r612, m2): built split, it covers what the same loop covers built on an empty
    // network with its X as a junction as well, within t × perimeter. Built in one section it is a ring of one node
    // (min_ring): the reference is cut only halfway along two of its lines, where no arc is.
    [Fact]
    public void Loop_BuiltSplit_CoversWhatTheLoopCutOnItsLinesCovers()
    {
        var (splitGame, referenceGame) = (new CurveNodeGame(), new CurveNodeGame());
        Assert.True(splitGame.Build(Split(Rounded(LoopClicks(), Narrowest), Narrowest)).Applied);
        Assert.True(referenceGame.Build(LoopCutOnItsLines()).Applied);
        var (split, reference) = (splitGame.Pieces(), referenceGame.Pieces());
        Assert.Single(reference.Pieces, piece => piece.Kind == RoadPieceKind.Junction);

        var difference = Math.Abs((double)(TwiceArea(split) - TwiceArea(reference))) / 2;

        output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"differs by {difference} mm², bound {ToleranceMm * Perimeter(split)} mm²"));
        Assert.True(difference < ToleranceMm * Perimeter(split), $"The cover differs by {difference} mm²");
    }

    // The clicks of CU-11 in three strokes that meet halfway along the lines x = 20 m and x = 0 m.
    private static RoadPlan LoopCutOnItsLines()
    {
        Mm2[][] strokes =
        [
            [Loop(-5, 0), Loop(20, 0), Loop(20, 10)],
            [Loop(20, 10), Loop(20, 20), Loop(0, 20), Loop(0, 10)],
            [Loop(0, 10), Loop(0, -6), Loop(-8, -6)],
        ];

        return new([.. strokes.Select(clicks => new RoadPlanSection(Rounded(clicks, Narrowest), Narrowest))]);
    }

    // CA-H078-5: a road that ends on the node where the arc of a built turn of 90° starts makes a junction of three
    // branches with its platform, its angle measured against the tangent of the arc. [PREGUNTA: aplicada la recomendada]
    // It comes from the outer side of the curve: on the inner side any road at an angle θ under 45° from the tangent
    // crosses the arc 2 R sin θ from the node (3.1 m at 31°), a crossing of its own.
    [Fact(Skip = "CA-H078-5 a + 1°: JunctionBuilder rejects with overlap any junction under 50° on the outer side of "
        + "an arc of 90° at r = 3 m, at 1.5 m and at 4 m, with or without the cut of this story (measured on 2026-12-22): "
        + "the corner does not fit the arc of 4.7 m. The user decided on 2026-12-22 that it will be allowed: "
        + "story herramientas-de-trazado 083.")]
    public void RoadEndingOnACurveNode_OverTheMinimumAngle_IsAJunctionWithItsPlatform()
    {
        var (game, node) = TurnBuiltForAJoin();
        var plan = Joining(game, node, MinimumAngleDegrees + 1);

        AssertBuildable(game.Preview(plan));
        Assert.True(game.Build(plan).Applied);
        Assert.Equal(3, game.BranchesAt(node));
        Assert.Contains(Containing(game.Pieces(), node), piece => piece.Kind == RoadPieceKind.Junction);
    }

    [Fact]
    public void RoadEndingOnACurveNode_UnderTheMinimumAngle_IsRejectedWithItsAngle()
    {
        var (game, node) = TurnBuiltForAJoin();

        var evaluation = game.Preview(Joining(game, node, MinimumAngleDegrees - 1));

        Assert.Contains(RoadPlanReasons.JunctionAngle, CodesOf(evaluation));
    }

    // CA-H078-5, tangent against chord: the first chord of the arc lies δ/2 inside the tangent, δ the angle it spans.
    // From the outer side a road at a − δ/4 from the tangent is a + δ/4 from that chord: rejected, as the tangent says
    // (measured with the chord it would be buildable).
    [Fact]
    public void RoadEndingOnACurveNode_IsMeasuredAgainstTheTangentAndNotTheChord()
    {
        var (game, node) = TurnBuiltForAJoin();
        var arc = game.Live.Single(section => ArcCount(section.Stroke) > 0);
        var axis = RoadPlanTopology.SampleAxis(arc.Stroke);
        Assert.Equal(node, axis[0]);
        var spanDegrees = 2 * Math.Atan2(axis[1].Z - node.Z, axis[1].X - node.X) * 180 / Math.PI;

        // Measured on 2026-12-22: δ = 2.95°, so δ/4 = 0.74°, over 0.1°.
        Assert.True(spanDegrees / 4 > 0.1, $"δ/4 = {spanDegrees / 4:F3}°");
        output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"δ = {spanDegrees:F3}°"));

        var evaluation = game.Preview(Joining(game, node, MinimumAngleDegrees - (spanDegrees / 4)));

        Assert.Contains(RoadPlanReasons.JunctionAngle, CodesOf(evaluation));
    }

    // CA-H078-6 (ADR-0016 criterion 3): the four turns of CA-H077-9 give the same hashes in two builds, in the network
    // asked for at once and section by section, as planned and after a save and a load; and these golden vectors.
    // The network ones changed with version 2 of roads.network, which counts the pillars of each section.
    [Theory]
    [InlineData(90, 12957907366711039342UL, 13441327026654183516UL)]
    [InlineData(45, 4290613468028186764UL, 17277267957942026757UL)]
    [InlineData(30, 17480998000223888873UL, 2811591395328130974UL)]
    [InlineData(20, 12907866755873503309UL, 9636749444965719194UL)]
    public void BuiltTurn_HasTheSameHashesEverywhere_AndTheGoldenOnes(int turnDegrees, ulong goldenPieces, ulong goldenNetwork)
    {
        var plan = Split(StrokeNodesTests.Round(Turning(turnDegrees)), Wide);
        var (first, second) = (new CurveNodeGame(), new CurveNodeGame());
        Assert.True(first.Build(plan).Applied);
        Assert.True(second.Build(plan).Applied);

        var bySection = first.Live.Select(section => RoadPlanPieces.OfNetwork(first.Network, [section.Id], Rules)).ToArray();
        var loaded = first.SavedAndLoaded();

        Assert.Equal(first.StateHash(), second.StateHash());
        Assert.Equal(first.PiecesHash(), second.PiecesHash());
        Assert.Equal(first.PiecesHash(), Hash(bySection));
        Assert.Equal(Hash(RoadPlanPiecesTests.Of(plan)), first.PiecesHash());
        Assert.Equal(first.StateHash(), loaded.StateHash());
        Assert.Equal(first.PiecesHash(), loaded.PiecesHash());
        output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{turnDegrees}°: pieces {first.PiecesHash()}UL, network {first.StateHash()}UL"));
        Assert.Equal(goldenPieces, first.PiecesHash());
        Assert.Equal(goldenNetwork, first.StateHash());
    }

    // CA-H078-8: deleting the arc of a turn of 90° leaves both lines with their nodes.
    [Fact]
    public void DeletingTheArcOfATurn_LeavesBothLines()
    {
        var game = new CurveNodeGame();
        Assert.True(game.Build(Split(StrokeNodesTests.Round(Turning(90)), Wide)).Applied);
        var arc = game.Live.Single(section => ArcCount(section.Stroke) > 0);

        Assert.True(game.Delete(arc.Id).Applied);

        var lines = game.Live.ToList();
        Assert.Equal(2, lines.Count);
        Assert.All(lines, line => Assert.Equal(0, ArcCount(line.Stroke)));
        Assert.Equal(4, game.Nodes.Length);
    }

    // CA-H078-8: with two curves and a frontier node between them, deleting the section of one leaves the other whole.
    [Fact]
    public void DeletingOneOfTwoCurves_LeavesTheOtherWhole()
    {
        var stroke = new StrokeNodesTests.Path(80_000, 100_000, 0).Line(17_000).Arc(90).Line(Spacing - 1).Arc(-90).Line(17_000).Build();
        var plan = Split(stroke, Wide);
        var game = new CurveNodeGame();
        Assert.True(game.Build(plan).Applied);
        var withTheSecond = plan.Sections.Single(section => ArcCount(section.Stroke) == 1 && section.Stroke.Primitives[^1].SagittaMm < 0);
        var first = game.Live.Single(section => ArcCount(section.Stroke) == 1 && section.Stroke.Primitives.Length == 1 && section.Stroke.Primitives[0].SagittaMm > 0);

        Assert.True(game.Delete(first.Id).Applied);

        Assert.Contains(game.Live, section => Flat(section.Stroke) == Flat(withTheSecond.Stroke));
    }

    // CA-H078-8 (P4): moving the node where the arc of a turn of 90° ends does not redo the curve. Away from its start
    // the arc keeps its sagitta and opens; towards it, it closes under the minimum radius: rejected with min_radius
    // and nothing changes.
    [Theory]
    [InlineData(20, true)]
    [InlineData(-20, false)]
    public void MovingTheEndOfAnArc_KeepsItsSagitta_OrIsRejectedUnderTheRadius(int alongChordMm, bool isApplied)
    {
        var game = new CurveNodeGame();
        var plan = Split(StrokeNodesTests.Round(Turning(90)), Wide);
        Assert.True(game.Build(plan).Applied);
        var arc = plan.Sections[1].Stroke;
        var (start, end) = (arc.Points[0].Position, arc.Points[^1].Position);
        var chord = Math.Sqrt(StrokeNodesTests.DistanceSquared(start, end));
        var to = new Mm2(
            end.X + (int)Math.Round(alongChordMm * (end.X - start.X) / chord), end.Z + (int)Math.Round(alongChordMm * (end.Z - start.Z) / chord));
        var before = game.StateHash();

        var preview = game.PreviewMove(game.NodeAt(end), to);
        var outcome = game.Move(game.NodeAt(end), to);

        Assert.Equal(isApplied, outcome.Applied);
        if (isApplied)
        {
            var moved = game.Live.Single(section => ArcCount(section.Stroke) > 0);
            Assert.Equal(arc.Primitives[0].SagittaMm, moved.Stroke.Primitives[0].SagittaMm);
            Assert.Equal(to, moved.Stroke.Points[^1].Position);
        }
        else
        {
            Assert.Equal(EditRoadRejections.NotBuildable, outcome.Reason);
            Assert.Contains(RoadPlanReasons.MinRadius, CodesOf(preview));
            Assert.Equal(before, game.StateHash());
        }
    }

    // CA-H078-10 (ADR-0014:123): on ground that rises eastwards, the split turn of 30° and the same turn as one section
    // give the same reasons, under and over the slope of the type; built, its two sections share the node of the
    // curve, so the profile is continuous there.
    [Theory]
    [InlineData(90)]
    [InlineData(110)]
    public void SplitTurnOnASlope_HasTheReasonsOfTheWholeOne(int percentOfTheSlopeLimit)
    {
        var rise = Rules.Elevation.MaxRisePpmByType[0] * percentOfTheSlopeLimit / 100.0 / 1_000_000;
        int HeightAt(int x, int z) => (int)Math.Round(x * rise * Elevation.UnitsPerMetre / 1_000);
        var stroke = StrokeNodesTests.Round(Turning(30));
        var (split, whole) = (Split(stroke, Wide), Whole(stroke, Wide));
        var game = new CurveNodeGame(HeightAt);

        var (splitCodes, wholeCodes) = (CodesOf(game.Preview(split)), CodesOf(game.Preview(whole)));

        Assert.Equal(wholeCodes, splitCodes);
        Assert.Equal(percentOfTheSlopeLimit > 100, splitCodes.Contains(RoadPlanReasons.SlopeTooSteep));
        if (percentOfTheSlopeLimit <= 100)
        {
            Assert.True(game.Build(split).Applied);
            var sections = game.Live.OrderBy(section => section.Id.Value).ToList();
            Assert.Equal(sections[0].End, sections[1].Start);
        }
    }

    private static double MinimumAngleDegrees
    {
        get
        {
            var table = (IContentTable<RoadJunctionParameters>)DataFolderTests.LoadBaseGame().Tables[RoadJunctionBinding.Name];
            var junctions = table.Get(table.IdOf(RoadJunctionBinding.Name));

            var angle = JoinWidth <= junctions.Angles.NarrowRoadMaxWidthMm ? junctions.NarrowRoadMinAngleDeg : junctions.MinAngleDeg;

            return (double)angle.Numerator / angle.Denominator;
        }
    }

    // The width of the turn and of the road of CA-H078-5.
    private static int JoinWidth => Wide;

    // A turn of 90° built and finished, and the node where its arc starts.
    private static (CurveNodeGame Game, Mm2 Node) TurnBuiltForAJoin()
    {
        var game = new CurveNodeGame();
        var plan = Split(Rounded(Turning(90), JoinWidth), JoinWidth);
        Assert.True(game.Build(plan).Applied);
        game.FinishAll();

        return (game, plan.Sections[1].Stroke.Points[0].Position);
    }

    // A road of 20 m that ends on the node, leaving it at that angle from the tangent of the arc (east) on the outer
    // side of the curve (north, −Z).
    private static RoadPlan Joining(CurveNodeGame game, Mm2 node, double degrees)
    {
        var radians = degrees * Math.PI / 180;
        var far = new Mm2(node.X + (int)Math.Round(20_000 * Math.Cos(radians)), node.Z - (int)Math.Round(20_000 * Math.Sin(radians)));
        var stroke = new Stroke([new(far), new(node, new Anchor(AnchorKind.Node, game.NodeAt(node).Value))], [default(Primitive)]);

        return new([new RoadPlanSection(stroke, JoinWidth)]);
    }

    // Built split and built whole, each on an empty network; false when either is not buildable.
    private static bool CompareBuilds(Stroke stroke)
    {
        var (split, whole) = (Split(stroke, Wide), Whole(stroke, Wide));
        var (splitGame, wholeGame) = (new CurveNodeGame(), new CurveNodeGame());
        if (!IsBuildable(splitGame.Preview(split)) || !IsBuildable(wholeGame.Preview(whole)))
        {
            return false;
        }

        Assert.True(splitGame.Build(split).Applied);
        Assert.True(wholeGame.Build(whole).Applied);
        var curveNodes = CurveNodes(split);
        var expected = wholeGame.Nodes.Concat(curveNodes).Distinct().OrderBy(node => (node.X, node.Z));
        var label = string.Join(" → ", stroke.Points.ToArray().Select(point => point.Position));
        Assert.True(expected.SequenceEqual(splitGame.Nodes), $"Other nodes for {label}");
        foreach (var node in splitGame.Nodes.Except(curveNodes))
        {
            Assert.All(curveNodes, curve => Assert.True(
                StrokeNodesTests.DistanceSquared(node, curve) >= (long)Spacing * Spacing, $"{node} near the node of a curve {curve}: {label}"));
        }

        return true;
    }

    private static bool IsBuildable(PlanEvaluation evaluation) =>
        evaluation.Parts.All(part => part.Class != PlanPartClass.NotBuildable);

    private static void AssertBuildable(PlanEvaluation evaluation)
    {
        Assert.True(IsBuildable(evaluation), string.Join(", ", evaluation.Parts.Select(part => $"{part.Class}: {string.Join(" ", part.Reasons.Select(reason => reason.Code))}")));
        Assert.Empty(CodesOf(evaluation).Intersect(RejectedOnASplitPlan));
    }

    private static SortedSet<string> CodesOf(PlanEvaluation evaluation) =>
        new(evaluation.Parts.SelectMany(part => part.Reasons).Select(reason => reason.Code), StringComparer.Ordinal);

    private static int ArcCount(Stroke stroke) => stroke.Primitives.ToArray().Count(primitive => primitive.SagittaMm != 0);

    private static string Flat(Stroke stroke) => string.Join(" ", Enumerable.Range(0, stroke.Points.Length).Select(i =>
        i == 0
            ? $"{stroke.Points[0].Position}"
            : $"~{stroke.Primitives[i - 1].SagittaMm} {stroke.Points[i].Position}"));
}
