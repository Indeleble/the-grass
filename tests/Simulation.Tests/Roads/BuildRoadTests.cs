using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Tests.World.Terraforming;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story caminos 010b-3: roads.build.
public sealed class BuildRoadTests
{
    private const int Width = 4_000;

    // Turning left: half a circle of 20 m radius on its 40 m chord, and a quarter of one on its 28.28 m chord.
    private const int SemicircleSagittaMm = 20_000;
    private const int QuarterCircleSagittaMm = 5_858;
    private const int Side = 128;
    private const int CellMm = 2_000;
    private const int Metre = Elevation.UnitsPerMetre;
    private const int HalfWidestRoadMm = 2_000;
    private const int Ground = 200 * Metre;

    // Tenths of a millimetre of rise per millimetre eastwards on a 10 degree slope.
    private const double TenDegreeRise = 1.76327;

    // A dry river bed, a metre deep, running north to south between x = 90 m and x = 110 m.
    private static readonly Func<int, int, int> Bed = (x, _) => x is > 90_000 and < 110_000 ? -Metre : 0;

    [Fact]
    public void Build_OnFlatGround_AddsItsNodesAndSections_WithoutOrders()
    {
        var game = new Game();

        var outcome = game.Build(Plan(Along(new(40_000, 100_000), new(80_000, 100_000))));

        Assert.True(outcome.Applied);
        var id = Assert.Single(game.Network.SectionIds);
        var section = game.Network.Section(id);
        Assert.Equal(outcome.ResultValue, section.Road.Value);
        Assert.Equal(RoadSectionState.ConfirmedNotStarted, section.Condition.State);
        Assert.Equal(new Mm2(40_000, 100_000), game.Network.Node(section.Start).Position);
        Assert.Equal(new Mm2(80_000, 100_000), game.Network.Node(section.End).Position);
        Assert.Null(game.Network.WorkOrderOf(id));
        Assert.Equal(0, game.Orders.Count);
    }

    [Fact]
    public void Build_APlanThatOnlyReusesRoads_AddsNoRoad()
    {
        var game = new Game();
        var plan = Plan(Along(new(40_000, 100_000), new(80_000, 100_000)));
        game.Build(plan);
        var before = game.StateHash();

        var outcome = game.Build(plan);

        Assert.True(outcome.Applied);
        Assert.Equal(0, outcome.ResultValue);
        Assert.Equal(before, game.StateHash());
    }

    [Fact]
    public void Build_WithTheFingerprintOfAnotherState_IsRejectedAndNothingChanges()
    {
        var game = new Game();
        var plan = Plan(Along(new(40_000, 100_000), new(80_000, 100_000)));
        var seen = game.Preview(plan).Fingerprint();
        game.Build(Plan(Along(new(40_000, 103_000), new(80_000, 103_000))));
        var before = game.StateHash();

        var outcome = game.Send(plan, seen);

        Assert.False(outcome.Applied);
        Assert.Equal(RejectionReasons.ResultChanged, outcome.Reason);
        Assert.Equal(before, game.StateHash());
    }

    [Fact]
    public void Build_APlanThatIsNotBuildable_IsRejectedAndNothingChanges()
    {
        var game = new Game();
        game.Build(Plan(Along(new(40_000, 100_000), new(80_000, 100_000))));
        var before = game.StateHash();

        var outcome = game.Build(Plan(Along(new(40_000, 103_000), new(80_000, 103_000))));

        Assert.False(outcome.Applied);
        Assert.Equal(BuildRoadRejections.NotBuildable, outcome.Reason);
        Assert.Equal(before, game.StateHash());
    }

    [Fact]
    public void Build_ARoadTypeThatDoesNotExist_IsRejected()
    {
        var game = new Game();
        var plan = Plan(Along(new(40_000, 100_000), new(80_000, 100_000)) with { TypeId = 9 });

        var outcome = game.Send(plan, new PlanFingerprint(1));

        Assert.Equal(BuildRoadRejections.UnknownType, outcome.Reason);
    }

    [Theory]
    [InlineData(AnchorKind.Node)]
    [InlineData(AnchorKind.Segment)]
    public void Build_AnchoredToSomethingThatIsNotThere_IsRejectedAsChanged(AnchorKind kind)
    {
        var game = new Game();
        var stroke = new Stroke(
            [new(new(40_000, 100_000), new Anchor(kind, 7)), new(new(80_000, 100_000))], [default(Primitive)]);

        var outcome = game.Send(Plan(new RoadPlanSection(stroke, Width)), new PlanFingerprint(1));

        Assert.Equal(RejectionReasons.ResultChanged, outcome.Reason);
    }

    [Fact]
    public void Preview_APlanThatLeavesTheMap_IsNotBuildable()
    {
        var game = new Game();

        var evaluation = game.Preview(Plan(Along(new(240_000, 100_000), new(270_000, 100_000))));

        var part = Assert.Single(evaluation.Parts);
        Assert.Contains(part.Reasons, reason => reason.Code == RoadPlanReasons.OffMap);
    }

    // D78: a T or an X on a section whose works have begun or are blocked (CA-H114-7).
    [Theory]
    [InlineData(RoadSectionState.UnderConstruction, 60_000, 100_000)]
    [InlineData(RoadSectionState.Blocked, 60_000, 100_000)]
    [InlineData(RoadSectionState.UnderConstruction, 60_000, 120_000)]
    [InlineData(RoadSectionState.Blocked, 60_000, 120_000)]
    public void Build_CuttingAnUnfinishedSection_IsNotBuildable(RoadSectionState state, int x, int endZ)
    {
        var game = new Game();
        game.Build(Plan(Along(new(40_000, 100_000), new(80_000, 100_000))));
        var existing = Assert.Single(game.Network.SectionIds);
        game.MoveTo(existing, state);
        var plan = Plan(Along(new(x, 80_000), new(x, endZ)));
        var before = game.StateHash();

        var part = Assert.Single(game.Preview(plan).Parts);
        var outcome = game.Build(plan);

        Assert.Equal(PlanPartClass.NotBuildable, part.Class);
        var reason = Assert.Single(part.Reasons);
        Assert.Equal(RoadPlanReasons.UnfinishedRoad, reason.Code);
        Assert.Equal([(int)existing.Value], reason.Parameters);
        Assert.Equal(BuildRoadRejections.NotBuildable, outcome.Reason);
        Assert.Equal(before, game.StateHash());
    }

    // Story caminos 030 (CA-H030-1): a section being replaced is not a stable one to join (D78).
    [Theory]
    [InlineData(120_000)]
    [InlineData(100_000)]
    public void Build_CuttingASectionBeingReplaced_IsNotBuildableAndDoesNotSplitIt(int endZ)
    {
        var game = new Game();
        var (old, _) = game.BeingReplaced();
        var plan = Plan(Along(new(70_000, 80_000), new(70_000, endZ)));
        var before = game.StateHash();

        var part = Assert.Single(game.Preview(plan).Parts);
        var outcome = game.Build(plan);

        Assert.Equal(PlanPartClass.NotBuildable, part.Class);
        var reason = Assert.Single(part.Reasons);
        Assert.Equal(RoadPlanReasons.RoadBeingReplaced, reason.Code);
        Assert.Equal([(int)old.Value], reason.Parameters);
        Assert.Equal(BuildRoadRejections.NotBuildable, outcome.Reason);
        Assert.Equal(before, game.StateHash());
    }

    // CA-H030-2: the scenario of the review; the road across used to be left without its junction.
    [Fact]
    public void Build_AcrossASectionBeingReplaced_LeavesNoRoadWithoutItsJunctionOnceTheWorksEnd()
    {
        var game = new Game();
        var (old, replacement) = game.BeingReplaced();
        var plan = Plan(Along(new(70_000, 80_000), new(70_000, 120_000)));

        var outcome = game.Build(plan);
        game.MoveTo(replacement, RoadSectionState.Built);

        Assert.False(outcome.Applied);
        Assert.Equal(RoadSectionState.Replaced, game.Network.Section(old).Condition.State);
        Assert.Equal(2, game.Network.SectionIds.Count);
    }

    // Review M1 of 030: joining the node that goes away with the move leaves the same orphan junction, by four doors.
    [Theory]
    [InlineData(100_000, 80_000, 100_000, 100_000)] // ends at the node
    [InlineData(99_000, 80_000, 99_000, 100_000)] // a T closer than the spacing, made a junction at the node
    [InlineData(101_000, 80_000, 101_000, 120_000)] // passes by the node
    [InlineData(50_000, 100_000, 90_000, 100_000)] // runs along the section
    public void Build_JoiningTheNodeOfASectionBeingReplaced_IsNotBuildable(int fromX, int fromZ, int toX, int toZ)
    {
        var game = new Game();
        var (old, _) = game.BeingReplaced();
        var plan = Plan(Along(new(fromX, fromZ), new(toX, toZ)));
        var before = game.StateHash();

        var part = Assert.Single(game.Preview(plan).Parts);
        var outcome = game.Build(plan);

        Assert.Equal(PlanPartClass.NotBuildable, part.Class);
        Assert.Contains(part.Reasons, reason => reason.Code == RoadPlanReasons.RoadBeingReplaced
            && reason.Parameters.SequenceEqual([(int)old.Value]));
        Assert.Equal(BuildRoadRejections.NotBuildable, outcome.Reason);
        Assert.Equal(before, game.StateHash());
    }

    // The node the replacement shares and its new node keep a live section: they are still joined.
    [Theory]
    [InlineData(40_000, 80_000, 40_000, 100_000)]
    [InlineData(120_000, 60_000, 100_000, 60_000)]
    public void Build_JoiningTheNodesOfAReplacement_StaysBuildable(int fromX, int fromZ, int toX, int toZ)
    {
        var game = new Game();
        game.BeingReplacedSharingANode();

        var plan = Plan(Along(new(fromX, fromZ), new(toX, toZ)));

        Assert.NotEqual(PlanPartClass.NotBuildable, Assert.Single(game.Preview(plan).Parts).Class);
        Assert.True(game.Build(plan).Applied);
    }

    // CA-H030-3: a finished and stable section is still joined.
    [Theory]
    [InlineData(120_000)]
    [InlineData(100_000)]
    public void Build_CuttingABuiltSection_StaysBuildable(int endZ)
    {
        var game = new Game();
        game.Build(Plan(Along(new(40_000, 100_000), new(100_000, 100_000))));
        game.MoveTo(Assert.Single(game.Network.SectionIds), RoadSectionState.Built);

        var plan = Plan(Along(new(70_000, 80_000), new(70_000, endZ)));

        Assert.Empty(Assert.Single(game.Preview(plan).Parts).Reasons);
        Assert.True(game.Build(plan).Applied);
    }

    [Fact]
    public void Build_AcrossABuiltSection_SplitsBothAtOneNode()
    {
        var game = new Game();
        game.Build(Plan(Along(new(40_000, 100_000), new(80_000, 100_000))));
        var existing = Assert.Single(game.Network.SectionIds);
        game.MoveTo(existing, RoadSectionState.Built);

        var outcome = game.Build(Plan(Along(new(60_000, 80_000), new(60_000, 120_000))));

        Assert.True(outcome.Applied);
        Assert.Equal(RoadSectionState.Split, game.Network.Section(existing).Condition.State);
        var live = game.Network.SectionIds.Where(id => id != existing).Select(game.Network.Section).ToList();
        Assert.Equal(4, live.Count);
        Assert.Equal(2, live.Count(section => section.Condition.State == RoadSectionState.Built));
        var shared = live.SelectMany(section => new[] { section.Start, section.End })
            .GroupBy(node => node)
            .Single(group => group.Count() == 4);
        Assert.Equal(new Mm2(60_000, 100_000), game.Network.Node(shared.Key).Position);
    }

    // CA-H057-1: a built stroke that comes back onto itself, C→A→B→A→D or C→A→B→E→D with E between A and B, cut
    // where it passes twice, keeps every vertex in its parts: they go where the stroke walks, not where it first
    // passed.
    [Theory]
    [MemberData(nameof(TurningBackCuts))]
    public void Build_AcrossAStrokeThatTurnsBackOntoItself_KeepsEveryVertexInItsParts(Mm2[] stroke, Mm2 cut)
    {
        var game = new Game();
        var existing = game.Lay(stroke);

        game.Apply(Plan(Along(cut with { Z = cut.Z - 10_000 }, cut with { Z = cut.Z + 10_000 })));

        Assert.Equal(RoadSectionState.Split, game.Network.Section(existing).Condition.State);
        Assert.Equal([.. stroke[..2], cut, .. stroke[2..]], Joined(game.PartsOf(existing, stroke[0])));
    }

    // CA-H057-2 and CA-H057-3: what the plan reads of the road it splits (NodesAlong and the parts of the
    // junctions) is what the network keeps once it is built.
    [Theory]
    [MemberData(nameof(TurningBackCuts))]
    public void Build_AcrossAStrokeThatTurnsBackOntoItself_KeepsThePartsThePlanRead(Mm2[] stroke, Mm2 cut)
    {
        var game = new Game();
        var existing = game.Lay(stroke);
        var plan = Plan(Along(cut with { Z = cut.Z - 10_000 }, cut with { Z = cut.Z + 10_000 }));
        var read = game.PartsRead(plan, existing);

        game.Apply(plan);

        Assert.Equal(read, game.PartsOf(existing, stroke[0]).Select(axis => string.Join(" ", axis)));
    }

    // CA-H057-3 with the review of 057 (m1): a plan that starts with the magnet on a road at P, follows it to Q
    // and leaves it there reuses the road from P to Q, so the build splits it only at Q; the junctions of the plan
    // read the same two parts, and no junction at P. Before 7a605da7 they read a cut at P the network never got.
    [Fact]
    public void Build_OfAPlanThatFollowsARoadFromItsMagnetAndLeavesIt_SplitsItOnlyWhereItLeaves()
    {
        var game = new Game();
        var road = game.Lay(new(40_000, 100_000), new(160_000, 100_000));
        var onRoad = new Anchor(AnchorKind.Segment, road.Value);
        var leaving = new StrokePoint(new(110_000, 100_000), onRoad);
        var plan = Plan(
            new(new Stroke([new(new(80_000, 100_000), onRoad), leaving], [default(Primitive)]), Width),
            new(new Stroke([leaving, new(new(110_000, 130_000))], [default(Primitive)]), Width));
        var read = game.PartsRead(plan, road).ToList();
        Assert.True(RoadPlanLimits.IsConfirmable(game.Preview(plan)));

        game.Apply(plan);

        var built = game.PartsOf(road, new(40_000, 100_000)).Select(axis => string.Join(" ", axis)).ToList();
        Assert.Equal(2, built.Count);
        Assert.Equal(built, read);
    }

    // CA-H061-1, test (b): a fixed grade C→A→B→E that ends on a road X where C→A crosses it has its platform at
    // E, and the last cut of the piece lies on the plane of that platform, not on the grade.
    [Fact]
    public void Preview_OfAGradeEndingOnARoadWhereItPassedBefore_LaysItsEndOnThePlatform()
    {
        var game = new Game();
        game.Lay(new(100_000, 80_000), new(100_000, 120_000));
        Mm2[] axis = [new(80_000, 100_000), new(120_000, 100_000), new(120_000, 120_000), new(100_000, 100_000)];
        var plan = Plan(new RoadPlanSection(
            new Stroke([new(axis[0], default, Ground + (4 * Metre)), new(axis[1]), new(axis[2]), new(axis[3])], new Primitive[3]),
            Width,
            ProfileMode: RoadProfileMode.FixedGrade));
        var lengthMm = AxisWalk.LengthOf(axis);

        var end = Assert.Single(game.Ramps(plan, 0), piece => piece.To is not null).To!.Value;
        var lastCut = game.Surfaces(plan)[0].Strip
            .Select(cell => (Centre: CentreOf(cell.Cell.Value), cell.Target))
            .Where(cell => RoadPlanTopology.ClosestOn(axis, cell.Centre).LengthAlongMm > lengthMm - end.CutMm)
            .ToList();

        Assert.NotEmpty(lastCut);
        Assert.All(lastCut, cell => Assert.Equal(end.Plane.HeightAt(cell.Centre), cell.Target.Units));
    }

    // CA-H061-1, the real case (previa r528, m1): the plan of test (b) is rejected for self_overlap, so here a
    // buildable fixed grade crosses itself at E, a new node its axis passes twice, with a ring of three nodes
    // (E, N1 on R1, N2 on R2) and its turns in arcs. The piece N2→E arrives on the second pass and lays its last
    // cut on the platform at E.
    [Fact]
    public void Preview_OfAGradeCrossingItselfAtANewNode_LaysThePieceArrivingOnTheSecondPassOnThePlatform()
    {
        var game = new Game();
        game.Lay(new(120_000, 80_000), new(120_000, 110_000));
        game.Lay(new(120_000, 130_000), new(120_000, 150_000));
        var stroke = new Stroke(
            [
                new(new(60_000, 100_000), default, Ground + (4 * Metre)), new(new(140_000, 100_000)),
                new(new(140_000, 140_000)), new(new(100_000, 140_000)), new(new(80_000, 120_000)), new(new(80_000, 60_000)),
            ],
            [default, new(SemicircleSagittaMm), default, new(QuarterCircleSagittaMm), default]);
        var plan = Plan(new RoadPlanSection(stroke, Width, ProfileMode: RoadProfileMode.FixedGrade));
        var axis = RoadPlanTopology.SampleAxis(stroke);
        Mm2 crossing = new(80_000, 100_000);
        var secondPassMm = AxisWalk.LengthOf(axis.AsSpan(..^1)) + 20_000;

        Assert.True(RoadPlanLimits.IsConfirmable(game.Preview(plan)));
        var arriving = Assert.Single(
            game.Ramps(plan, 0), piece => piece.Axis.Span[0] == new Mm2(120_000, 140_000) && piece.Axis.Span[^1] == crossing);
        var end = Assert.NotNull(arriving.To);
        var lastCut = game.Surfaces(plan)[0].Strip
            .Select(cell => (Centre: CentreOf(cell.Cell.Value), cell.Target))
            .Select(cell => (cell.Centre, cell.Target, RoadPlanTopology.ClosestOn(axis, cell.Centre).LengthAlongMm))
            .Where(cell => cell.LengthAlongMm > secondPassMm - end.CutMm && cell.LengthAlongMm <= secondPassMm)
            .ToList();

        Assert.NotEmpty(lastCut);
        Assert.All(lastCut, cell => Assert.Equal(end.Plane.HeightAt(cell.Centre), cell.Target.Units));
    }

    // CA-H061-2: a plan that starts with the magnet at P on S, follows S to Q, 1.5 m on, and leaves it there reuses
    // S from P to Q. The build makes no node at P, so P is no node to keep the spacing from.
    [Fact]
    public void Preview_OfAPlanReusingARoadFromItsMagnet_KeepsTheSpacingOnlyFromTheNodesItBuilds()
    {
        var game = new Game();
        var (plan, _) = ReusingFromTheMagnet(game);

        var parts = game.Preview(plan).Parts;

        Assert.DoesNotContain(parts.SelectMany(part => part.Reasons), reason => reason.Code == RoadPlanReasons.NodeSpacing);
    }

    // CA-H061-2, the build of that plan: S is split only at Q, its single new node.
    [Fact]
    public void Build_OfAPlanReusingARoadFromItsMagnet_SplitsItOnlyAtTheNodeWhereItLeaves()
    {
        var game = new Game();
        var (plan, road) = ReusingFromTheMagnet(game);

        game.Apply(plan);

        var parts = game.PartsOf(road, new(0, 0)).ToList();
        Assert.Equal([new Mm2(0, 0), new Mm2(41_500, 0)], parts[0]);
        Assert.Equal([new Mm2(41_500, 0), new Mm2(100_000, 0)], parts[1]);
        Assert.Equal(2, parts.Count);
    }

    // CA-H061-5 (no regression): two sections of one plan that cross with no junction share a new node there,
    // in the plan and in the build.
    [Fact]
    public void Build_OfTwoSectionsOfAPlanThatCross_SharesANodeWhereTheyCross()
    {
        var game = new Game();
        var plan = Plan(Along(new(0, 10_000), new(20_000, 10_000)), Along(new(10_000, 0), new(10_000, 20_000)));
        var crossing = new Mm2(10_000, 10_000);
        var graph = new RoadPlanGraph(plan, game.Network, RoadRulesOfData.Rules);
        Assert.All(graph.Topology, section => Assert.Contains(crossing, section.Stops.Select(stop => stop.Position)));
        Assert.True(RoadPlanLimits.IsConfirmable(game.Preview(plan)));

        Assert.True(game.Build(plan).Applied);

        var ends = game.Network.SectionIds.Select(game.Network.Section)
            .SelectMany(section => new[] { section.Start, section.End })
            .GroupBy(node => node)
            .Single(group => group.Count() == 4);
        Assert.Equal(crossing, game.Network.Node(ends.Key).Position);
    }

    // CA-H061-5 (no regression): two sections of one plan in line, one over the other, are not buildable. Since
    // story 069 each end on the other one joins it (tool rule 11, «Unión de extremos»): the stretch both go along
    // joins the same two nodes twice, a ring of two, not an overlap.
    [Fact]
    public void Preview_OfTwoSectionsOfAPlanInLine_IsNotBuildable()
    {
        var game = new Game();
        var plan = Plan(Along(new(0, 10_000), new(20_000, 10_000)), Along(new(5_000, 10_000), new(30_000, 10_000)));

        var parts = game.Preview(plan).Parts;

        Assert.All(parts, part => Assert.Equal(PlanPartClass.NotBuildable, part.Class));
        Assert.All(parts, part => Assert.Contains(part.Reasons, reason => reason.Code == RoadPlanReasons.MinRing));
    }

    // S (0;0)→(100;0), and a plan from P (40;0), with the magnet on S, to Q (41.5;0), and on to (41.5;20). Q ends
    // the first section, so that the plan stops there: in a single stroke a stop closer than the spacing to its
    // end on the same road is that end.
    private static (RoadPlan Plan, RoadSectionId Road) ReusingFromTheMagnet(Game game)
    {
        var road = game.Lay(new(0, 0), new(100_000, 0));
        var p = new StrokePoint(new(40_000, 0), new Anchor(AnchorKind.Segment, road.Value));
        var q = new StrokePoint(new(41_500, 0));
        var plan = Plan(
            new(new Stroke([p, q], [default(Primitive)]), Width),
            new(new Stroke([q, new(new(41_500, 20_000))], [default(Primitive)]), Width));

        return (plan, road);
    }

    // CA-H057-3, the class of defect: strokes of 3 to 6 points of a 5 × 5 grid of 10 m, with lines that go on
    // ahead or turn back, each one laid as it is drawn and reversed, cut by a plan between two columns of the grid
    // so that no cut falls on a vertex. Built, without their cuts the parts are the stroke, vertex by vertex, in
    // integers; and where the plan can be confirmed they are what it read before.
    [Fact]
    public void Build_AcrossStrokesInLineOrTurningBack_KeepsTheStrokeAsThePlanReadIt()
    {
        var random = new Random(457);
        var compared = 0;
        for (var trial = 0; trial < 150; trial++)
        {
            var points = GridStroke(random);
            var x = 85_000 + (10_000 * random.Next(4));
            foreach (var stroke in new[] { points, [.. points.Reverse()] })
            {
                var game = new Game();
                var existing = game.Lay(stroke);
                var plan = Plan(Along(new(x, 60_000), new(x, 140_000)));
                var read = game.PartsRead(plan, existing).ToList();
                var isConfirmable = RoadPlanLimits.IsConfirmable(game.Preview(plan));

                game.Apply(plan);

                var parts = game.PartsOf(existing, stroke[0]).ToList();
                var cuts = parts.Skip(1).Select(axis => axis[0]).ToHashSet();
                var built = parts.Select(axis => string.Join(" ", axis)).ToList();
                var case_ = $"{string.Join(" → ", stroke)} cut at x = {x}: built {string.Join(" | ", built)}";
                Assert.True(stroke.SequenceEqual(Joined(parts).Where(point => !cuts.Contains(point))), case_);
                if (isConfirmable && parts.Count > 1)
                {
                    Assert.True(read.SequenceEqual(built), $"{case_}; read {string.Join(" | ", read)}");
                    compared++;
                }
            }
        }

        // Not an empty check: a good share of the strokes are cut by a plan that can be confirmed.
        Assert.InRange(compared, 30, 300);
    }

    // None equal to the one before and the ends apart, so that the stroke is a section with two nodes.
    private static Mm2[] GridStroke(Random random)
    {
        var points = new List<Mm2>();
        var count = random.Next(3, 7);
        while (points.Count < count)
        {
            var point = M(80 + (10 * random.Next(5)), 80 + (10 * random.Next(5)));
            if ((points.Count == 0 || points[^1] != point) && (points.Count < count - 1 || points[0] != point))
            {
                points.Add(point);
            }
        }

        return [.. points];
    }

    public static TheoryData<Mm2[], Mm2> TurningBackCuts => new()
    {
        { [M(80, 100), M(100, 100), M(110, 100), M(100, 100), M(100, 120)], M(105, 100) },
        { [M(80, 100), M(100, 100), M(110, 100), M(104, 100), M(104, 120)], M(107, 100) },
    };

    private static Mm2 M(double x, double z) => new((int)Math.Round(x * 1000), (int)Math.Round(z * 1000));

    // The axes of consecutive parts, each one from where the one before ends.
    private static Mm2[] Joined(IEnumerable<Mm2[]> parts) =>
        [.. parts.SelectMany((axis, i) => i == 0 ? axis : axis[1..])];

    [Fact]
    public void Build_AdjustingTheGround_AsksOneOrderOfTheRoadForEachSection()
    {
        var game = new Game(Bed);

        var outcome = game.Build(Plan(
            Graded(new(76_000, 60_000), new(124_000, 60_000), 0),
            Graded(new(76_000, 160_000), new(124_000, 160_000), 0)));

        Assert.True(outcome.Applied);
        Assert.Equal(2, game.Orders.Count);
        Assert.All(game.Network.SectionIds, id =>
        {
            var order = Assert.NotNull(game.Network.WorkOrderOf(id));
            Assert.Equal(new RoadGroupId(outcome.ResultValue), game.Orders.RoadGroupOf(order));
        });
    }

    // Story 014a-3 review, point 1: the cells of a node are those within half the widest road.
    [Fact]
    public void Build_TheOrders_CarryTheCellsWithinHalfTheWidestRoadOfTheirNodes()
    {
        var game = new Game(Bed);

        game.Build(Plan(Graded(new(76_000, 100_000), new(124_000, 100_000), 0)));

        var (nodes, _) = Assert.Single(game.Port.Created);
        Assert.Equal(2, nodes.Length);
        Assert.All(nodes, node =>
        {
            var position = game.Network.Node(new RoadNodeId(node.NodeId)).Position;
            var expected = Enumerable.Range(0, Side * Side)
                .Where(cell => SquaredDistance(CentreOf(cell), position) <= (long)HalfWidestRoadMm * HalfWidestRoadMm);
            Assert.Equal(expected, node.Cells.Select(cell => cell.Value).Order());
        });
    }

    // The 010b-1 note: joining the node of a road in works is not refused for sharing the cells of the node.
    [Fact]
    public void Build_FromTheNodeOfARoadInWorks_SharesTheCellsOfTheNode()
    {
        var game = new Game((x, _) => x is > 50_000 and < 70_000 ? -Metre : 0);
        game.Build(Plan(Graded(new(40_000, 100_000), new(100_000, 100_000), 0)));
        var first = Assert.Single(game.Network.SectionIds);
        var node = game.Network.Section(first).End;
        var spur = new Stroke(
            [new(new(100_000, 100_000), new Anchor(AnchorKind.Node, node.Value)), new(new(100_000, 130_000))],
            [default(Primitive)]);
        var plan = Plan(new RoadPlanSection(spur, Width));

        Assert.Empty(Assert.Single(game.Preview(plan).Parts).Reasons);
        Assert.True(game.Build(plan).Applied);
    }

    // CA-96 (terraforming).
    [Fact]
    public void Build_AJunctionOnATenDegreeSlope_OrdersAPlatformLevelAcrossThatFallsWithIt()
    {
        var game = new Game((x, _) => (int)Math.Round(x * TenDegreeRise));

        var outcome = game.Build(Plan(
            Along(new(60_000, 100_000), new(140_000, 100_000)), Along(new(100_000, 80_000), new(100_000, 120_000))));

        Assert.True(outcome.Applied);
        var platforms = game.Port.Created.SelectMany(order => order.Platforms).ToList();
        Assert.NotEmpty(platforms);
        Assert.All(platforms, platform =>
        {
            Assert.InRange(platform.Plane.RiseEastPpm, 174_000, 179_000);
            Assert.InRange(platform.Plane.RiseSouthPpm, -1_000, 1_000);
        });
    }

    // Story herramientas-de-trazado 071 (TD-493), CA-H071-1: the work the plan shows is the area its pieces cover,
    // each cell once, at the rate of the type, and the work of the orders it confirms. 80 m and 40 m by 4 m
    // crossing at a right angle cover 464 m², not 480; a 20 m branch off the 80 m, 392 m², not 400. At 0.5 h/m².
    [Theory]
    [InlineData(80_000, 464L)]
    [InlineData(100_000, 392L)]
    public void Preview_OfAJunction_ShowsTheAreaItsPiecesShareOnce(int branchStartZ, long areaM2)
    {
        var game = new Game();
        var plan = Plan(
            Along(new(60_000, 100_000), new(140_000, 100_000)),
            Along(new(100_000, branchStartZ), new(100_000, 120_000)));
        var shown = game.Preview(plan).Costs.Single(cost => cost.ItemId == RoadPlanCosts.Work).Amount;

        Assert.True(game.Build(plan).Applied);

        Assert.Equal((areaM2 * 1_800_000) + OrderedWork(game), shown);
    }

    // Review m2 of 071: two sections chained at a right angle share the cell at their corner, which both widths
    // cover, and it is priced once: 316 m², the union, not 320.
    [Fact]
    public void Preview_OfAnLInTwoSections_PricesTheCellAtTheCornerOnce()
    {
        var corner = new Mm2(100_000, 100_000);
        var plan = Plan(Along(new(60_000, 100_000), corner), Along(corner, new(100_000, 140_000)));

        Assert.Equal(316L, ShownAreaM2(plan));
    }

    // Review m3 of 071: the shared area is counted in whole cells under both widths. A 1.5 m path crossing a 4 m road
    // overlaps it by 6 m²: with its axis on the centres of a row it covers 2 cells of the road (8 m² off); with its
    // axis on the border between rows it covers the centre of none (nothing off). 120 m² and 160 m² before that.
    [Theory]
    [InlineData(101_000, 272L)]
    [InlineData(100_000, 280L)]
    public void Preview_OfANarrowPathCrossingARoad_DiscountsTheWholeCellsUnderBothWidths(int pathZ, long areaM2)
    {
        var plan = Plan(
            new RoadPlanSection(new Stroke([new(new(60_000, pathZ)), new(new(140_000, pathZ))], [default]), 1_500),
            Along(new(100_000, 80_000), new(100_000, 120_000)));

        Assert.Equal(areaM2, ShownAreaM2(plan));
    }

    // The surface the preview of a plan on flat ground prices, in m² at 0.5 h/m², less the work of its orders.
    private static long ShownAreaM2(RoadPlan plan)
    {
        var game = new Game();
        var shown = game.Preview(plan).Costs.Single(cost => cost.ItemId == RoadPlanCosts.Work).Amount;

        Assert.True(game.Build(plan).Applied);

        return (shown - OrderedWork(game)) / 1_800_000;
    }

    // CA-H071-3: a plan whose pieces share no cell shows the same as before.
    [Fact]
    public void Preview_OfASectionOnASlope_ShowsItsAreaAndTheWorkOfItsOrder()
    {
        var game = new Game((x, _) => (int)Math.Round(x * TenDegreeRise));
        var plan = Plan(Along(new(60_000, 100_000), new(100_000, 100_000)));
        var shown = game.Preview(plan).Costs.Single(cost => cost.ItemId == RoadPlanCosts.Work).Amount;

        Assert.True(game.Build(plan).Applied);

        Assert.Equal(1, game.Orders.Count);
        Assert.Equal((160L * 1_800_000) + OrderedWork(game), shown);
    }

    // CA-64 and CA-70: fill and cut in the river bed, and a road along it, are buildable without a warning.
    [Theory]
    [InlineData(76_000, 100_000, 124_000, 100_000, 0)]
    [InlineData(76_000, 100_000, 124_000, 100_000, -Metre)]
    [InlineData(100_000, 60_000, 100_000, 140_000, -Metre / 2)]
    [InlineData(100_000, 60_000, 100_000, 140_000, null)]
    public void Build_InTheRiverBed_IsBuildableWithoutAReason(int x, int z, int endX, int endZ, int? height)
    {
        var game = new Game(Bed);
        var (start, end) = (new Mm2(x, z), new Mm2(endX, endZ));
        var plan = Plan(height is { } level ? Graded(start, end, level) : Along(start, end));

        Assert.Empty(Assert.Single(game.Preview(plan).Parts).Reasons);
        Assert.True(game.Build(plan).Applied);
    }

    [Fact]
    public void Codec_ReadsBackWhatItWrites()
    {
        var types = new CommandTypeRegistry();
        BuildRoads.Register(types);
        var codecs = new CommandCodecs(types);
        BuildRoadCodecs.AddTo(codecs);
        var stroke = new Stroke(
            [new(new(1_000, 2_000), new Anchor(AnchorKind.Node, 3), 40), new(new(9_000, 2_000))], [new Primitive(500)]);
        var command = BuildRoads.CommandOf(
            Plan(new RoadPlanSection(stroke, Width, 1, RoadProfileMode.FixedGrade, 90_000)),
            [RoadPlanMode.Curve],
            new PlanFingerprint(42));
        var writer = new CanonicalWriter();

        codecs.Write(in command, writer);
        var read = (BuildRoadCommand)codecs.Read(new CanonicalReader(writer.WrittenBytes.ToArray()));

        var again = new CanonicalWriter();
        codecs.Write(in read, again);
        Assert.Equal(writer.WrittenBytes.ToArray(), again.WrittenBytes.ToArray());
        Assert.Equal(command.Fingerprint, read.Fingerprint);
        var section = Assert.Single(read.Sections);
        Assert.Equal(stroke.Points.ToArray(), section.Points);
        Assert.Equal(90_000, section.SlopeLimitPpm);
    }

    // Its emitter has to know which of the sections of a plan is wrong.
    [Fact]
    public void CheckShape_AMalformedSecondSection_NamesIt()
    {
        var section = Along(new(1_000, 2_000), new(9_000, 2_000));
        var command = BuildRoads.CommandOf(
            Plan(section, section), [RoadPlanMode.Straight, RoadPlanMode.Straight], new PlanFingerprint(42));
        var second = command.Sections[1];

        Assert.Null(BuildRoadCommand.CheckShape(in command));
        AssertFlaw(second with { Points = default }, "section 1: an array of it is unset");
        AssertFlaw(second with { PlanMode = (RoadPlanMode)200 }, "section 1: it has an unknown mode");
        AssertFlaw(second with { WidthMm = 0 }, "section 1: its width, type or slope limit is out of range");
        AssertFlaw(second with { Primitives = [] }, "section 1: ");

        void AssertFlaw(BuildRoadSection malformed, string flaw) => Assert.StartsWith(
            flaw,
            BuildRoadCommand.CheckShape(command with { Sections = [command.Sections[0], malformed] }),
            StringComparison.Ordinal);
    }

    private static RoadPlan Plan(params RoadPlanSection[] sections) => new([.. sections]);

    private static long OrderedWork(Game game) => game.Network.SectionIds.Select(game.Network.WorkOrderOf)
        .OfType<WorkOrderId>()
        .Sum(order => game.Orders.WorkOf(order).Milliseconds);

    private static RoadPlanSection Along(Mm2 start, Mm2 end) =>
        new(new Stroke([new(start), new(end)], [default(Primitive)]), Width);

    // The heights of a fixed grade are absolute; here they are given over the ground of the test.
    private static RoadPlanSection Graded(Mm2 start, Mm2 end, int height) => new(
        new Stroke(
            [new(start, default, Ground + height), new(end, default, Ground + height)], [default(Primitive)]),
        Width,
        ProfileMode: RoadProfileMode.FixedGrade);

    private static Mm2 CentreOf(int cell) =>
        new((cell % Side * CellMm) + (CellMm / 2), (cell / Side * CellMm) + (CellMm / 2));

    private static long SquaredDistance(Mm2 first, Mm2 second) =>
        ((long)(first.X - second.X) * (first.X - second.X)) + ((long)(first.Z - second.Z) * (first.Z - second.Z));

    // The real port, noting what each order was created with.
    private sealed class RecordingPort(RoadWorkOrders port) : IRoadWorkOrders
    {
        public List<(ImmutableArray<RoadNodeCells> Nodes, ImmutableArray<JunctionPlatform> Platforms)> Created { get; } =
            [];

        public WorkOrderEvaluation Evaluate(
            RoadGroupId group,
            ReadOnlySpan<TargetCell> surface,
            ImmutableArray<JunctionPlatform> platforms = default,
            ImmutableArray<RoadNodeCells> nodes = default) => port.Evaluate(group, surface, platforms, nodes);

        public WorkOrderId Create(
            RoadGroupId group,
            ImmutableArray<TargetCell> surface,
            ImmutableArray<JunctionPlatform> platforms = default,
            ImmutableArray<RoadNodeCells> nodes = default)
        {
            Created.Add((nodes, platforms.IsDefault ? [] : platforms));
            return port.Create(group, surface, platforms, nodes);
        }

        public bool TryGetState(WorkOrderId order, out WorkOrderState state) => port.TryGetState(order, out state);

        public bool TryGetFootprint(WorkOrderId order, [NotNullWhen(true)] out RoadWorkOrderFootprint? footprint) =>
            port.TryGetFootprint(order, out footprint);

        public bool CanCancel(WorkOrderId order) => port.CanCancel(order);

        public void Cancel(WorkOrderId order) => port.Cancel(order);

        public RoadOrderRequest AskedOf(WorkOrderId order, IReadOnlyCollection<CellIndex> strip) =>
            port.AskedOf(order, strip);

        public ReasonCode RejectionToReplace(IReadOnlyList<RoadOrderRequest> requests) =>
            port.RejectionToReplace(requests);
    }

    private sealed class Game
    {
        private static readonly IReadOnlyList<Substrate> Substrates = [Soil()];

        private readonly TerrainGrid _terrain;
        private readonly CommandQueue _queue;
        private readonly BuildRoadHandler _handler;
        private long _sent;

        public Game(Func<int, int, int>? heightAt = null)
        {
            _terrain = Terrain(heightAt ?? ((_, _) => 0));
            var resources = new ResourceState(SurplusDoubles.Catalogue);
            var stockpiles = SurplusDoubles.Empty(resources);
            var surplus = SurplusDoubles.Surplus(_terrain, Orders, stockpiles, ["silt"], Substrates, Side);
            var validation = new WorkOrderValidation(
                _terrain, Substrates, TerraformingSamples.Parameters, Orders, surplus);
            Port = new RecordingPort(new RoadWorkOrders(
                validation, Orders, SurplusDoubles.CancelHandler(_terrain, Orders, ["silt"], Substrates)));

            var types = new CommandTypeRegistry();
            BuildRoads.Register(types);
            _queue = new CommandQueue(types, new EmitterTable([], []));
            _handler = new BuildRoadHandler(Network, Port, _terrain, RoadRulesOfData.Rules);
            _queue.RegisterHandler(_handler);
        }

        public RoadNetwork Network { get; } = new(4, 4, 64_000);

        public WorkOrders Orders { get; } = new();

        public RecordingPort Port { get; }

        public PlanEvaluation Preview(RoadPlan plan)
        {
            var evaluation = new PlanEvaluation();
            new RoadPlanEvaluator(RoadRulesOfData.Rules)
                .Evaluate(plan, new RoadStateReaders(Network, _terrain, Port), evaluation);
            return evaluation;
        }

        // What a player does: look at the plan and confirm what was seen.
        public CommandOutcome Build(RoadPlan plan) => Send(plan, Preview(plan).Fingerprint());

        public CommandOutcome Send(RoadPlan plan, PlanFingerprint seen)
        {
            var modes = plan.Sections.Select(_ => RoadPlanMode.Straight).ToImmutableArray();
            var ticket = new CommandTicket(CommandOrigin.Player, new EmitterId(0), ++_sent);
            _queue.Enqueue(ticket, BuildRoads.CommandOf(plan, modes, seen));
            _queue.ApplyPending(_sent);

            Assert.True(_queue.Outcomes.TryGet(ticket, out var outcome));
            return outcome;
        }

        // What the handler does once the plan is valid, without the checks a stroke that turns back fails.
        public void Apply(RoadPlan plan)
        {
            var modes = plan.Sections.Select(_ => RoadPlanMode.Straight).ToImmutableArray();
            var command = BuildRoads.CommandOf(plan, modes, Preview(plan).Fingerprint());
            _handler.Apply(command, default);
        }

        // A built section straight between each two points, on a road of its own.
        public RoadSectionId Lay(params Mm2[] points)
        {
            var stroke = new Stroke([.. points.Select(point => new StrokePoint(point))], new Primitive[points.Length - 1]);
            var id = Network.AddSection(new(
                Network.AddRoad(), Network.AddNode(points[0], Ground), Network.AddNode(points[^1], Ground), 0, Width,
                RoadPlanMode.Straight, RoadProfileMode.FollowTerrain, stroke));
            MoveTo(id, RoadSectionState.Built);

            return id;
        }

        // The axes of the live sections of the road of a split one, from its start node on.
        public IEnumerable<Mm2[]> PartsOf(RoadSectionId split, Mm2 start)
        {
            var road = Network.Section(split).Road;
            var parts = Network.SectionIds.Select(Network.Section)
                .Where(section => section.Road == road && section.Condition.State != RoadSectionState.Split)
                .ToList();
            var at = Network.Section(split).Start;
            Assert.Equal(start, Network.Node(at).Position);
            while (parts.FirstOrDefault(part => part.Start == at) is { Id.Value: > 0 } next)
            {
                yield return Network.Axis(next.Id).ToArray();
                parts.Remove(next);
                at = next.End;
            }

            Assert.Empty(parts);
        }

        // The pieces of a section of a plan with a platform at one of their ends, as the evaluator lays them.
        public IReadOnlyList<RampedPiece> Ramps(RoadPlan plan, int section)
        {
            var rules = RoadRulesOfData.Rules;
            var graph = new RoadPlanGraph(plan, Network, rules);
            var elevation = new RoadPlanElevation(graph.Plan, graph.Topology, Network, rules, new GroundSurface(_terrain));
            var set = new PlanJunctionSet(Network, rules, graph.Stops, graph.Edges);
            var junctions = new RoadPlanJunctions(set, graph.Stops, graph.Edges, new(elevation, graph.Plan.Sections));

            return junctions.RampsOf(section);
        }

        public ImmutableArray<RoadSectionSurface> Surfaces(RoadPlan plan) =>
            new RoadPlanEvaluator(RoadRulesOfData.Rules).SurfacesOf(plan, new RoadStateReaders(Network, _terrain, Port));

        // The parts of a section of the network that the junctions of a plan read before it is built.
        public IEnumerable<string> PartsRead(RoadPlan plan, RoadSectionId existing)
        {
            var graph = new RoadPlanGraph(plan, Network, RoadRulesOfData.Rules);
            var set = new PlanJunctionSet(Network, RoadRulesOfData.Rules, graph.Stops, graph.Edges);

            return [.. set.Edges.Where(edge => edge.ExistingId == existing.Value)
                .Select(edge => string.Join(" ", edge.Axis.ToArray()))];
        }

        public void MoveTo(RoadSectionId id, RoadSectionState state)
        {
            if (state is RoadSectionState.UnderConstruction or RoadSectionState.Built)
            {
                Network.Transition(id, RoadSectionState.UnderConstruction);
            }

            if (state is RoadSectionState.Built or RoadSectionState.Blocked)
            {
                Network.Transition(id, state);
            }
        }

        // A built section that a second one, built elsewhere, is going to replace.
        public (RoadSectionId Old, RoadSectionId Replacement) BeingReplaced()
        {
            Build(Plan(Along(new(40_000, 100_000), new(100_000, 100_000))));
            var old = Assert.Single(Network.SectionIds);
            MoveTo(old, RoadSectionState.Built);
            Build(Plan(Along(new(40_000, 60_000), new(100_000, 60_000))));
            var replacement = Network.SectionIds.Single(id => id != old);
            Network.Replace(old, replacement);

            return (old, replacement);
        }

        // As a move of the end node does: the replacement keeps the start node of the old section.
        public void BeingReplacedSharingANode()
        {
            Build(Plan(Along(new(40_000, 100_000), new(100_000, 100_000))));
            var old = Assert.Single(Network.SectionIds);
            MoveTo(old, RoadSectionState.Built);
            Build(Plan(Along(new(40_000, 100_000), new(100_000, 60_000))));
            Network.Replace(old, Network.SectionIds.Single(id => id != old));
        }

        public ulong StateHash()
        {
            var writer = new CanonicalWriter();
            Network.WriteState(writer, new RoadTypes());
            Orders.WriteState(writer);
            return writer.ComputeHash();
        }

        private static TerrainGrid Terrain(Func<int, int, int> heightAt)
        {
            var shape = new GridShape(Side, Side, chunkSideCells: 32);
            var surface = Enumerable.Range(0, shape.CellCount)
                .Select(cell => Ground + heightAt(CentreOf(cell).X, CentreOf(cell).Z))
                .ToArray();

            return new TerrainGrid(new InitialTerrain
            {
                Shape = shape,
                SubstrateIds = ["silt"],
                Surface = surface,
                ReferenceSurface = surface,
                TopLayerSubstrate = new byte[shape.CellCount],
                BottomSubstrate = new byte[shape.CellCount],
                BottomTop = surface.Select(level => level - (10 * Metre)).ToArray(),
                Occupancy = new byte[shape.CellCount],
            });
        }

        private static Substrate Soil() => new()
        {
            Type = SubstrateType.Soil,
            InfiltrationMmPerDay = new(1, 1),
            RetentionMmPerM = new(1, 1),
            PercolationMmPerDay = new(1, 1),
            LateralMmPerDay = new(1, 1),
            FieldCapacityPct = new(1, 1),
            MaxBatterAngleDeg = 25,
        };
    }

    private sealed class RoadTypes : IContentTable<int>
    {
        public int Count => 2;

        public bool Contains(int id) => id is 0 or 1;

        public int IdOf(string textId) => 0;

        public int Get(int id) => id;

        public string TextIdOf(int id) => id == 0 ? "dirt_road" : "other_road";

        public string OriginOf(int id) => "base";
    }
}
