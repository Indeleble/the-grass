using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using TheGrass.ModApi.Numerics;
using TheGrass.Presentation.Tests.View;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using static TheGrass.Presentation.Tests.View.ViewFakes;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 025: the controller joins the rules, the capture, the query and the confirmation.</summary>
public class RoadPlanControllerTests
{
    private const int ChunkSide = 16;
    private const int Cells = ChunkSide * ChunkSide;
    private const int Margin = 1;
    private const int FillDepths = 2;
    private const int AllChunks = 16;
    private const double InsideChunkFive = 40;

    private static readonly GridShape Shape = new(4 * ChunkSide, 4 * ChunkSide, ChunkSide);

    // The region every publication of these tests is built for: the fake publishes every chunk.
    private static readonly ImmutableArray<int> AllChunksRegion = [.. Enumerable.Range(0, AllChunks)];

    private readonly PublisherRegistry _registry = new();
    private CaptureBuilder _capture = new(Shape, Margin, FillDepths);
    private readonly ToolPlan _plan = new(minPointSpacingMm: 1000);
    private readonly ScriptedEvaluator _evaluator = new();
    private readonly FakeInbox _inbox = new();
    private readonly List<DeferredExecutor> _executors = [];
    private readonly RoadPlanController _controller;
    private readonly RoadNetwork _network = new(4, 4, ChunkSide * GridResolve.CellSizeMm);
    private long _step;
    private ushort _fillCount;
    private HashSet<int>? _sent;

    public RoadPlanControllerTests()
    {
        _registry.Register(new FakePublisher(PublishTheWorld));
        _registry.Register(new RoadNetworkPublisher(_network));
        _registry.Register(new EarthworksPublisher(new WorkOrders(), NewStockpiles(), () => []));
        _controller = NewController(new TestRules());
    }

    // CA-H025-2
    [Fact]
    public void ThePlanThatChanges_IsAskedWithTheLatestPublication_AndTheViewGetsItsAnswer()
    {
        Publish(7);
        Publish(9);

        Draw();
        _controller.Frame();

        var view = _controller.View!;
        Assert.Equal((_plan.Version, 9L, true), (view.Version, view.CaptureStep, view.Succeeded));
        Assert.Equal([9L], _evaluator.StepsRead);
    }

    // Story 039, CA-H039-5: the controller rounds the plan it asks about with the radius of the type.
    [Fact]
    public void TheAskedPlan_HasItsKinksRoundedWithTheRadiusOfTheType()
    {
        Publish(7);
        _plan.PlacePoint(InsideChunkFive, InsideChunkFive);
        _plan.PlacePoint(InsideChunkFive + 10, InsideChunkFive);
        _plan.PlacePoint(InsideChunkFive + 10, InsideChunkFive + 10);
        _plan.FinishStroke();

        _controller.Frame();

        // The arc is a section of its own (story 079).
        var arc = Assert.Single(
            Assert.Single(_evaluator.PlansAsked).Sections, section => section.Stroke.Primitives[0].SagittaMm != 0).Stroke;
        Assert.True(ArcRadius.IsAtLeast(
            arc.Points[0].Position, arc.Points[1].Position, arc.Primitives[0].SagittaMm, TestStrokeLimits.MinRadiusMm));
    }

    // Story 110: the query and the confirmation send the footbridge with the type of the rules.
    [Fact]
    public void AFootbridgeStroke_IsAskedAndConfirmedWithTheTypeOfTheFootbridges()
    {
        var rules = new TestRules
        {
            Types =
            [
                new RoadTypeLimits(TestStrokeLimits.MinRadiusMm, 1500, 4000),
                new RoadTypeLimits(TestStrokeLimits.MinRadiusMm, 1200, 4000, IsFootbridge: true),
            ],
            Footbridge = new RoadFootbridgeRules(1, 8_000, 4_000, 2_000, new(default, default, default, default, default)),
        };
        var controller = NewController(rules);
        _plan.LayFootbridges(new FootbridgeDrawing(() => true, 500, _ => 100));
        Publish(7);
        Draw();

        controller.PublicationApplied(AllChunksRegion);
        controller.Frame();
        controller.Confirm();
        controller.Frame();

        var asked = Assert.Single(_evaluator.PlansAsked[0].Sections);
        Assert.Equal((1, 1200, 5_100), (asked.TypeId, asked.WidthMm, asked.Stroke.Points[0].HeightTenthMm ?? 0));
        var sent = Assert.Single(Assert.IsType<BuildRoadCommand>(Assert.Single(_inbox.Submitted)).Sections);
        Assert.Equal((1, 1200), (sent.TypeId, sent.WidthMm));
    }

    // CA-H025-2: a stroke being drawn is part of what the view evaluates (debt of the review of 016).
    [Fact]
    public void TheStrokeInProgress_EntersTheEvaluatedPlan()
    {
        Publish(7);
        _plan.PlacePoint(InsideChunkFive, InsideChunkFive);
        _plan.PlacePoint(InsideChunkFive + 10, InsideChunkFive);

        _controller.Frame();

        Assert.Equal([1], _evaluator.SectionsAsked);
        Assert.NotNull(_controller.View);
    }

    // CA-H025-2: a new publication asks again, even if the plan did not change.
    [Fact]
    public void ANewPublication_AsksAgainWithItsStep()
    {
        Publish(7);
        Draw();
        _controller.Frame();

        Publish(8);
        _controller.PublicationApplied(AllChunksRegion);
        _controller.Frame();

        Assert.Equal([7L, 8L], _evaluator.StepsRead);
        Assert.Equal(8, _controller.View!.CaptureStep);
    }

    // CA-H032-4: what the plan reads did not change, so nothing is asked.
    [Fact]
    public void APublicationThatChangesNothingThePlanReads_AsksNothing()
    {
        Publish(7);
        Draw();
        _controller.Frame();

        Publish(8, sent: []);
        _controller.PublicationApplied(AllChunksRegion);
        _controller.Frame();

        Assert.Equal([7L], _evaluator.StepsRead);
    }

    // CA-H032-4: the chunk that was missing arrives later, and that is a change.
    [Fact]
    public void AChunkThatArrivesAfterAFailedQuery_AsksAgain()
    {
        var withoutChunkSix = Enumerable.Range(0, AllChunks).Where(chunk => chunk != 6).ToHashSet();
        Publish(7, withoutChunkSix);
        Draw();
        _controller.Frame();
        Assert.False(_controller.View!.Succeeded);

        Publish(8, sent: [6]);
        _controller.PublicationApplied(AllChunksRegion);
        _controller.Frame();

        Assert.True(_controller.View!.Succeeded);
        Assert.Equal(8, _controller.View.CaptureStep);
    }

    // CA-H025-3
    [Fact]
    public void TheResultOfAnOlderVersion_IsNotDelivered()
    {
        var slow = NewController(new TestRules(), holdTheView: true);
        var theView = _executors[^2];
        Publish(7);
        Draw();
        slow.Frame();
        var first = _plan.Version;
        _plan.PlacePoint(InsideChunkFive + 20, InsideChunkFive);
        slow.Frame();

        theView.Finish();
        slow.Frame();

        Assert.Null(slow.View);

        theView.Finish();
        slow.Frame();

        Assert.Equal(_plan.Version, slow.View!.Version);
        Assert.NotEqual(first, slow.View.Version);
    }

    // CA-H025-4
    [Fact]
    public void Confirm_RevalidatesWithTheLatestPublication_AndSendsTheOrder()
    {
        Publish(7);
        Draw();
        _controller.Frame();
        Publish(9);

        _controller.Confirm();
        _controller.Frame();

        Assert.Equal([7L, 9L], _evaluator.StepsRead);
        Assert.Equal(ConfirmationResult.Sent, _controller.Outcome!.Result);
        Assert.Single(_inbox.Submitted);
    }

    // CA-H025-4
    [Fact]
    public void Confirm_WithNoRules_IsAFailedQuery_AndSendsNothing()
    {
        var withoutRules = NewController(rules: null);
        Publish(7);
        Draw();

        withoutRules.Frame();
        withoutRules.Confirm();
        withoutRules.Frame();

        Assert.Equal(ConfirmationResult.QueryFailed, withoutRules.Outcome!.Result);
        Assert.Empty(_inbox.Submitted);
        Assert.Null(withoutRules.View);
        Assert.False(withoutRules.HasSections);
    }

    // CA-H033-3
    [Fact]
    public void WithNoRoadTypes_TheControllerHasNoTool_LikeWithNoRules()
    {
        var withoutTypes = NewController(new TestRules { Types = [] });
        Publish(7);
        Draw();

        withoutTypes.Frame();
        withoutTypes.Confirm();
        withoutTypes.Frame();

        Assert.Null(withoutTypes.View);
        Assert.Equal(ConfirmationResult.QueryFailed, withoutTypes.Outcome!.Result);
        Assert.Empty(_inbox.Submitted);
    }

    // CA-H025-4
    [Fact]
    public void Confirm_WithNoCapturePossible_IsAFailedQuery_AndSendsNothing()
    {
        Draw();
        _controller.Frame();

        _controller.Confirm();
        _controller.Frame();

        Assert.Equal(ConfirmationResult.QueryFailed, _controller.Outcome!.Result);
        Assert.Empty(_inbox.Submitted);
        Assert.False(_controller.View!.Succeeded);
    }

    // CA-H031-4
    [Fact]
    public void AColumnDeeperThanTheReplica_IsAFailedQueryInTheView_AndNeverThrows()
    {
        _fillCount = FillDepths + 1;
        Publish(7);
        Draw();

        _controller.Frame();
        _controller.Confirm();
        _controller.Frame();

        Assert.False(_controller.View!.Succeeded);
        Assert.Equal(ConfirmationResult.QueryFailed, _controller.Outcome!.Result);
        Assert.Empty(_inbox.Submitted);
    }

    // CA-H035-2: a stroke in progress far from the finished ones is declared, and the confirmation captures the same.
    [Fact]
    public void Confirm_WithAStrokeInProgressInOtherChunks_CapturesWhatWasDeclared()
    {
        Draw();
        _plan.PlacePoint(InsideChunkFive + 100, InsideChunkFive + 100);
        _plan.PlacePoint(InsideChunkFive + 110, InsideChunkFive + 100);
        var declared = _controller.Declare(ViewInterest.None).ToolRegionChunks;
        Publish(7, [.. declared]);
        _controller.PublicationApplied(AllChunksRegion);
        _controller.Frame();

        _controller.Confirm();
        _controller.Frame();

        Assert.Equal(ConfirmationResult.Sent, _controller.Outcome!.Result);
        Assert.Equal([7L, 7L], _evaluator.StepsRead);
    }

    // CA-H025-5
    [Fact]
    public void AFrameWithNothingNew_AllocatesNothing()
    {
        Publish(7);
        Draw();
        _controller.Frame();
        _controller.Frame();

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 100; frame++)
        {
            _controller.Frame();
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void Declare_AsksTheReplicaForTheChunksOfThePlanAndItsMargin()
    {
        Draw();

        var interest = _controller.Declare(ViewInterest.None);

        Assert.Equal([0, 1, 2, 4, 5, 6, 8, 9, 10], interest.ToolRegionChunks);
    }

    // CA-H105-3: a bank of 40 m beside a road two metres from the border of its chunk reads ground two chunks away,
    // beyond the margin of the region.
    [Fact]
    public void ALongBankBesideTheRoad_IsReadFromTheCapture()
    {
        var reading = new BankReader(new Mm2(45_000, 102_000));
        var world = new RoadToolWorld(new TestRules(), capture => new CaptureReaders(capture), Shape, 40)
        {
            NewExecutor = () => new DeferredExecutor(held: false),
            EvaluatorFor = _ => reading,
        };
        var controller = new RoadPlanController(_plan, _capture, new OrderTracker(_inbox), world);
        Publish(7);
        _plan.PlacePoint(InsideChunkFive, 62);
        _plan.PlacePoint(InsideChunkFive + 10, 62);
        _plan.FinishStroke();

        controller.Frame();

        Assert.Null(controller.View!.Error);
    }

    // CA-H105-3: the region also holds the bank beside the middle of a long segment, not only its ends.
    [Fact]
    public void Declare_HoldsTheLongestBankAlongTheWholeRoad()
    {
        var world = new RoadToolWorld(new TestRules(), capture => new StepReaders(capture.Step), Shape, 40)
        {
            NewExecutor = () => new InlinePreviewExecutor(),
        };
        var controller = new RoadPlanController(_plan, _capture, new OrderTracker(_inbox), world);
        _plan.PlacePoint(2, 62);
        _plan.PlacePoint(126, 62);
        _plan.FinishStroke();

        var interest = controller.Declare(ViewInterest.None);

        // Rows 0 to 3 of chunks: the road runs in row 1, its banks reach row 3 and the margin holds row 0.
        Assert.Equal(AllChunksRegion.AsEnumerable(), interest.ToolRegionChunks.AsEnumerable());
    }

    // CA-H051-5: the arc runs into a row of chunks that its chord, however wide its banks, does not reach.
    [Fact]
    public void Declare_HoldsTheChunksAnArcRunsThrough()
    {
        const int beyondTheChord = 13;
        var controller = WithNoMargin(new TestRules(), maxBatterM: 0);
        _plan.PlacePoint(34, 86);
        _plan.PlaceArc(62, 86, new PlanSpan(new Primitive(-14_000)));
        _plan.FinishStroke();

        var interest = controller.Declare(ViewInterest.None);

        Assert.Contains(beyondTheChord, interest.ToolRegionChunks);
    }

    // CA-H105-3: joining a road that follows the ground rebuilds its whole profile, also far beyond the plan.
    [Fact]
    public void ABranchFromALongRoad_ReadsTheWholeRoadFromTheCapture()
    {
        AddBuiltRoad(new Mm2(8_000, 40_000), new Mm2(120_000, 40_000));
        var rules = new TestRules { Heights = new RoadElevationRules(8_000, 500, 8_000, [267_950]) };
        var world = new RoadToolWorld(rules, capture => new CaptureReaders(capture, [], Parameters), Shape, 0)
        {
            NewExecutor = () => new DeferredExecutor(held: false),
        };
        var controller = new RoadPlanController(_plan, _capture, new OrderTracker(_inbox), world);
        Publish(7);
        _plan.PlacePoint(18, 40);
        _plan.PlacePoint(18, 56);
        _plan.FinishStroke();

        var interest = controller.Declare(ViewInterest.None);
        controller.PublicationApplied(AllChunksRegion);
        controller.Frame();

        Assert.Null(controller.View!.Error);
        // Chunk 7 holds the far end of the road, three chunks from the branch.
        Assert.Contains(7, interest.ToolRegionChunks);
    }

    // The platform of a T sticks out of the stroke along the joined road, and its banks reach as far as any other.
    [Fact]
    public void Declare_HoldsTheBanksOfThePlatformOfAJunction()
    {
        AddBuiltRoad(new Mm2(40_000, 40_000), new Mm2(70_000, 40_000));
        var controller = WithNoMargin(new TestRules(), maxBatterM: 40);
        _plan.PlacePoint(52, 40);
        _plan.PlacePoint(52, 56);
        _plan.FinishStroke();

        var interest = controller.Declare(ViewInterest.None);

        // The stroke and its own banks stop 1.25 m short of chunk 7; the platform does not.
        Assert.Contains(7, interest.ToolRegionChunks);
    }

    // The same between two strokes of one plan, with no road of the network.
    [Fact]
    public void Declare_HoldsTheBanksOfThePlatformBetweenTwoStrokes()
    {
        var controller = WithNoMargin(new TestRules(), maxBatterM: 40);
        _plan.PlacePoint(48, 40);
        _plan.PlacePoint(53, 40);
        _plan.FinishStroke();
        _plan.PlacePoint(52, 40);
        _plan.PlacePoint(52, 56);
        _plan.FinishStroke();

        var interest = controller.Declare(ViewInterest.None);

        Assert.Contains(7, interest.ToolRegionChunks);
    }

    // Junctions that are close fuse in chain with a new one, into one platform that reaches past the farthest.
    [Fact]
    public void Declare_HoldsThePlatformOfAChainOfJunctionsThatMayFuse()
    {
        RoadNodeId[] road =
        [
            AddBuiltNode(new Mm2(2_000, 40_000)), AddBuiltNode(new Mm2(30_000, 40_000)),
            AddBuiltNode(new Mm2(60_000, 40_000)), AddBuiltNode(new Mm2(90_000, 40_000)),
        ];
        for (var i = 1; i < road.Length; i++)
        {
            AddBuiltRoad(road[i - 1], road[i]);
            AddBuiltRoad(road[i], AddBuiltNode(new Mm2(_network.Node(road[i]).Position.X, 20_000)));
        }

        // The road goes on, so that the last node is a junction too.
        AddBuiltRoad(road[^1], AddBuiltNode(new Mm2(120_000, 40_000)));

        var controller = WithNoMargin(new TestRules(), maxBatterM: 0);
        _plan.PlacePoint(10, 40);
        _plan.PlacePoint(10, 56);
        _plan.FinishStroke();

        var interest = controller.Declare(ViewInterest.None);

        // Chunk 7 is beside the last junction, 80 m from the stroke.
        Assert.Contains(7, interest.ToolRegionChunks);
    }

    // A mod may fuse junctions farther apart than their drawn cores, and the platform then spans from one to the
    // other. The distances reach the maximum of the curve (1000 m) or pass that of the spacing (10 m): the whole map.
    [Theory]
    [InlineData(2_000, 1_000_000)]
    [InlineData(1_000_000, 8_000)]
    public void Declare_HoldsTheWholePlatformOfJunctionsFusedByTheDistancesOfTheData(int spacingMm, int middleDistanceMm)
    {
        var limits = TestStrokeLimits.Junctions with
        {
            MinNodeSpacingMm = spacingMm,
            // The widest distance is neither the first nor the last point of the curve.
            MinDistance = new JunctionDistanceCurve(
            [
                new JunctionDistancePoint(1_000, 8_000), new JunctionDistancePoint(1_500, middleDistanceMm),
                new JunctionDistancePoint(4_000, 8_000),
            ]),
        };
        var junction = AddBuiltNode(new Mm2(112_000, 112_000));
        AddBuiltRoad(AddBuiltNode(new Mm2(2_000, 2_000)), junction, RoadProfileMode.FixedGrade);
        AddBuiltRoad(junction, AddBuiltNode(new Mm2(124_000, 124_000)), RoadProfileMode.FixedGrade);
        AddBuiltRoad(junction, AddBuiltNode(new Mm2(124_000, 100_000)), RoadProfileMode.FixedGrade);
        var controller = WithNoMargin(new TestRules { JunctionLimits = limits }, maxBatterM: 0);
        _plan.PlacePoint(20, 20);
        _plan.PlacePoint(36, 8);
        _plan.FinishStroke();

        var interest = controller.Declare(ViewInterest.None);

        // The far junction, and the two chunks beside the diagonal that neither end reaches.
        Assert.Contains(15, interest.ToolRegionChunks);
        Assert.Contains(6, interest.ToolRegionChunks);
        Assert.Contains(9, interest.ToolRegionChunks);
    }

    // A corner between roads of two fused nodes may lie behind them as far as they are apart, so far from both.
    [Fact]
    public void Declare_HoldsTheCornersFarFromJunctionsFusedByTheDistancesOfTheData()
    {
        AddBuiltJunction(AddBuiltNode(new Mm2(20_000, 20_000)));
        var controller = WithNoMargin(FusingAt(60_000), maxBatterM: 0);
        _plan.PlacePoint(24, 24);
        _plan.PlacePoint(40, 24);
        _plan.FinishStroke();

        var interest = controller.Declare(ViewInterest.None);

        // The opposite corner of the map, more than the fusion distance from the junction.
        Assert.Contains(15, interest.ToolRegionChunks);
    }

    // The ends of a chain are farther apart than one fusion, and so is the corner between their roads.
    [Fact]
    public void Declare_HoldsTheCornersFarFromAChainOfJunctionsFusedByTheDistancesOfTheData()
    {
        var (first, middle, last) = (
            AddBuiltNode(new Mm2(4_000, 4_000)), AddBuiltNode(new Mm2(40_000, 4_000)),
            AddBuiltNode(new Mm2(76_000, 4_000)));
        AddBuiltRoad(first, middle, RoadProfileMode.FixedGrade);
        AddBuiltRoad(middle, last, RoadProfileMode.FixedGrade);
        AddBuiltRoad(first, AddBuiltNode(new Mm2(4_000, 16_000)), RoadProfileMode.FixedGrade);
        AddBuiltRoad(first, AddBuiltNode(new Mm2(2_000, 2_000)), RoadProfileMode.FixedGrade);
        AddBuiltRoad(middle, AddBuiltNode(new Mm2(40_000, 16_000)), RoadProfileMode.FixedGrade);
        AddBuiltRoad(last, AddBuiltNode(new Mm2(76_000, 16_000)), RoadProfileMode.FixedGrade);
        AddBuiltRoad(last, AddBuiltNode(new Mm2(88_000, 4_000)), RoadProfileMode.FixedGrade);
        var controller = WithNoMargin(FusingAt(40_000), maxBatterM: 0);
        _plan.PlacePoint(6, 8);
        _plan.PlacePoint(12, 12);
        _plan.FinishStroke();

        var interest = controller.Declare(ViewInterest.None);

        // The last row of chunks, more than the fusion distance from every junction.
        Assert.Contains(12, interest.ToolRegionChunks);
    }

    private void AddBuiltJunction(RoadNodeId node)
    {
        var at = _network.Node(node).Position;
        AddBuiltRoad(node, AddBuiltNode(new Mm2(at.X - 12_000, at.Z)), RoadProfileMode.FixedGrade);
        AddBuiltRoad(node, AddBuiltNode(new Mm2(at.X, at.Z - 12_000)), RoadProfileMode.FixedGrade);
        AddBuiltRoad(node, AddBuiltNode(new Mm2(at.X, at.Z + 12_000)), RoadProfileMode.FixedGrade);
    }

    // As a mod may: farther apart than the drawn cores.
    private static TestRules FusingAt(int distanceMm) => new()
    {
        JunctionLimits = TestStrokeLimits.Junctions with
        {
            MinDistance = new JunctionDistanceCurve([new JunctionDistancePoint(1_000, distanceMm)]),
        },
    };

    // Every distance of the rules has to be told apart here: a new one fails until the region is known to cover it.
    [Fact]
    public void TheDistancesOfTheRules_AreAllKnownToTheRegion()
    {
        string[] known =
        [
            // The axis of each stroke and of each joined road is declared whole, and heights blend along it.
            "Elevation.JunctionRampMm",
            "Elevation.SmoothingLengthMm",
            // Heights, not distances on the map.
            "Elevation.MaxTerrainAdjustmentMm",
            "Footbridge.MaxPierHeightMm",
            "Footbridge.MinClearanceMm",
            "Wading.MaxWadeableDepthMm",
            "Wading.VisibleMinDepthMm",
            // Pillars stand along the axis of their stroke.
            "Footbridge.MaxPierSpacingMm",
            // Fusion and search: see RoadPlanController and ChunkBoxes.PlatformReach.
            "JunctionLimits.MinDistance",
            "JunctionLimits.MinNodeSpacingMm",
            "MinNodeSpacingMm",
            "MaxRoadWidthMm",
            "JunctionShape.MaxTangentMm",
            "Types.MaxWidthMm",
            "Types.MinWidthMm",
            // Shapes of a corner, of an arc or of a test of angles, all within the platform or the axis.
            "JunctionShape.CornerRadiusMm",
            "JunctionShape.ToleranceMm",
            "JunctionLimits.Angles.NarrowRoadMaxWidthMm",
            "JunctionLimits.Angles.ToleranceMm",
            "Types.MinCurveRadiusMm",
        ];

        var found = DistancesOf(typeof(IRoadRulesReader), "").ToList();

        Assert.Equal(known.Order(StringComparer.Ordinal), found.Order(StringComparer.Ordinal));
    }

    private static IEnumerable<string> DistancesOf(Type type, string path)
    {
        foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            var inner = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
            if (inner.IsGenericType && inner.GetGenericTypeDefinition() == typeof(ImmutableArray<>))
            {
                inner = inner.GetGenericArguments()[0];
            }

            var name = path + property.Name;
            if (property.Name.EndsWith("Mm", StringComparison.Ordinal) || inner == typeof(JunctionDistanceCurve))
            {
                yield return name;
            }
            else if (inner.Assembly == typeof(IRoadRulesReader).Assembly && !inner.IsEnum)
            {
                foreach (var nested in DistancesOf(inner, name + "."))
                {
                    yield return nested;
                }
            }
        }
    }

    // A crossing halfway between two samples of a diagonal is 11.3 m from both, and the nodes may be close.
    [Fact]
    public void Declare_FindsACrossingBetweenTwoSamplesOfADiagonal()
    {
        AddBuiltRoad(new Mm2(36_000, 124_000), new Mm2(124_000, 36_000));
        var controller = WithNoMargin(new TestRules { MinNodeSpacingMm = 500 }, maxBatterM: 0);
        _plan.PlacePoint(56, 56);
        _plan.PlacePoint(120, 120);
        _plan.FinishStroke();

        var interest = controller.Declare(ViewInterest.None);

        // The far ends of the road, in chunks the stroke does not reach.
        Assert.Contains(7, interest.ToolRegionChunks);
        Assert.Contains(13, interest.ToolRegionChunks);
    }

    // The margin of the region would hide what the reach itself has to declare.
    private RoadPlanController WithNoMargin(IRoadRulesReader rules, double maxBatterM)
    {
        _capture = new CaptureBuilder(Shape, marginChunks: 0, FillDepths);
        Publish(7);
        var world = new RoadToolWorld(rules, capture => new StepReaders(capture.Step), Shape, maxBatterM)
        {
            NewExecutor = () => new InlinePreviewExecutor(),
        };

        return new RoadPlanController(_plan, _capture, new OrderTracker(_inbox), world);
    }

    private void AddBuiltRoad(Mm2 from, Mm2 to) => AddBuiltRoad(AddBuiltNode(from), AddBuiltNode(to));

    private RoadNodeId AddBuiltNode(Mm2 at) => _network.AddNode(at, 100);

    private void AddBuiltRoad(
        RoadNodeId start, RoadNodeId end, RoadProfileMode profile = RoadProfileMode.FollowTerrain)
    {
        var (from, to) = (_network.Node(start).Position, _network.Node(end).Position);
        var stroke = new Stroke([new StrokePoint(from), new StrokePoint(to)], [default(Primitive)]);
        var section = _network.AddSection(new(
            _network.AddRoad(), start, end, 0, 1500,
            RoadPlanMode.Straight, profile, stroke));
        _network.Transition(section, RoadSectionState.UnderConstruction);
        _network.Transition(section, RoadSectionState.Built);
    }

    // The margin of the region already holds one chunk around the plan: the reach is not added on top of it.
    [Fact]
    public void Declare_DoesNotAddTheMarginToTheReachOfTheBanks()
    {
        var world = new RoadToolWorld(new TestRules(), capture => new StepReaders(capture.Step), Shape, 40)
        {
            NewExecutor = () => new InlinePreviewExecutor(),
        };
        var controller = new RoadPlanController(_plan, _capture, new OrderTracker(_inbox), world);
        _plan.PlacePoint(2, 40);
        _plan.PlacePoint(126, 40);
        _plan.FinishStroke();

        var interest = controller.Declare(ViewInterest.None);

        // The banks reach 42.75 m, to row 2 of chunks: row 3 would hold nothing a query reads.
        Assert.Equal(Enumerable.Range(0, 12), interest.ToolRegionChunks);
    }

    // An arc leaves its chord far behind: the region follows the arc.
    [Fact]
    public void Declare_HoldsTheChunksUnderAnArc()
    {
        var (from, to) = (new Mm2(2_000, 8_000), new Mm2(122_000, 8_000));
        var sagitta = MiddleOfArc(from, to, 60_000).Z > from.Z ? 60_000 : -60_000;
        _plan.PlacePoint(2, 8);
        _plan.PlaceArc(122, 8, new PlanSpan(new Primitive(sagitta)));
        _plan.FinishStroke();

        var interest = _controller.Declare(ViewInterest.None);

        var middle = Shape.ChunkOf(Shape.CellContaining(MiddleOfArc(from, to, sagitta)));
        Assert.Contains(middle.Value, interest.ToolRegionChunks);
    }

    private static Mm2 MiddleOfArc(Mm2 from, Mm2 to, int sagittaMm)
    {
        var vertices = new Mm2[ArcSampling.ChordCount(from, to, sagittaMm) + 1];
        ArcSampling.WriteVertices(from, to, sagittaMm, vertices);
        return vertices[vertices.Length / 2];
    }

    // CA-H106-2: a world with rules says where its queries run; no thread is taken by default.
    [Fact]
    public void AWorldWithRoadTypesAndNoExecutor_IsRefused()
    {
        var world = new RoadToolWorld(new TestRules(), capture => new StepReaders(capture.Step), Shape, 40);

        var refused = Assert.Throws<ArgumentException>(
            () => new RoadPlanController(_plan, _capture, new OrderTracker(_inbox), world));

        Assert.Equal("world", refused.ParamName);
    }

    // CA-H106-2: with no rules nothing is asked, so no executor is needed.
    [Fact]
    public void AWorldWithNoRulesAndNoExecutor_IsTaken()
    {
        var world = new RoadToolWorld(null, capture => new StepReaders(capture.Step), Shape, 40);

        var controller = new RoadPlanController(_plan, _capture, new OrderTracker(_inbox), world);

        Assert.False(controller.HasSections);
    }

    // The controller asks first for the executor of the view and then for that of the revalidation.
    private RoadPlanController NewController(IRoadRulesReader? rules, bool holdTheView = false)
    {
        var asked = 0;
        var world = new RoadToolWorld(rules, capture => new StepReaders(capture.Step), Shape, 0)
        {
            NewExecutor = () =>
            {
                var executor = new DeferredExecutor(held: holdTheView && asked++ == 0);
                _executors.Add(executor);
                return executor;
            },
            EvaluatorFor = _ => _evaluator,
        };

        return new RoadPlanController(_plan, _capture, new OrderTracker(_inbox), world);
    }

    private void Draw()
    {
        _plan.PlacePoint(InsideChunkFive, InsideChunkFive);
        _plan.PlacePoint(InsideChunkFive + 10, InsideChunkFive);
        _plan.FinishStroke();
    }

    // Only the chunks of `sent` go in the publication (all of them by default).
    private void Publish(long step, HashSet<int>? sent = null)
    {
        (_step, _sent) = (step, sent);

        // The fake publishes every chunk, so the interest declares them all: the replica forgets what the region lacks.
        _registry.View.SetInterest(new ViewInterest([], false) { ToolRegionChunks = AllChunksRegion });
        _registry.Publish(ContextOf(step));
        var publication = Take(_registry.View);
        _capture.Apply(publication);
        _registry.View.Release(publication);
    }

    private void PublishTheWorld(in PublishContext context, PublicationWriter writer)
    {
        for (var chunk = 0; chunk < AllChunks; chunk++)
        {
            if (_sent is not null && !_sent.Contains(chunk))
            {
                continue;
            }

            writer.AddChunk<int>(TerrainViewLayers.Relief, chunk, _step, Filled(100));
            writer.AddRegionChunk<byte>(TerrainViewLayers.Occupancy, chunk, _step, Filled<byte>(2));
            writer.AddRegionChunk<byte>(TerrainViewLayers.ColumnLock, chunk, _step, Filled<byte>(0));
            writer.AddRegionChunk<byte>(TerrainViewLayers.ColumnTopSubstrate, chunk, _step, Filled<byte>(1));
            writer.AddRegionChunk<int>(TerrainViewLayers.ColumnTopThickness, chunk, _step, Filled(7));
            writer.AddRegionChunk<byte>(TerrainViewLayers.ColumnBottomSubstrate, chunk, _step, Filled<byte>(2));
            writer.AddRegionChunk<int>(TerrainViewLayers.ColumnBottomTop, chunk, _step, Filled(50));
            writer.AddRegionChunk<ushort>(TerrainViewLayers.ColumnFillCount, chunk, _step, Filled(_fillCount));
            writer.AddRegionChunk<ColumnFill>(
                TerrainViewLayers.ColumnFillAt(0), chunk, _step, Filled(new ColumnFill(1, true, 40)));
        }
    }

    private static T[] Filled<T>(T value) => Enumerable.Repeat(value, Cells).ToArray();

    private static Stockpiles NewStockpiles() => new(new ResourceSites(new NoAudit()), new NoClosures(), Parameters, 0);

    private static TerraformingParameters Parameters => new()
    {
        SegmentSizeM = 4,
        TopLayerThicknessM = 1,
        ExcavationWorkPerM3H = new Ratio(2, 1),
        FillWorkPerM3H = new Ratio(1, 1),
        OutcropRockWorkFactor = new Ratio(6, 1),
        MassiveRockWorkFactor = new Ratio(12, 1),
        RockWorkIncreasePerM = new Ratio(1, 10),
        WallMaterials = [],
        MaxBatterWidthM = 50,
        StockpileCapacity = new Volume(2_000_000_000),
        StockpilePreparation = new Duration(28_800_000),
        UnderwaterMinDepthM = 0.05,
        UnderwaterHysteresisM = 0.02,
        PlantRemoval = new Duration(3_600_000),
        // The values of the base game (data/world/terraforming/terraforming.jsonc).
        ColumnFillsDepthMax = 8,
        ToolRegionMarginChunks = 1,
    };

    // Inline, or held until the test finishes it, to see answers that arrive late.
    private sealed class DeferredExecutor(bool held) : IPreviewExecutor
    {
        private readonly InlinePreviewExecutor _inline = new();
        private Func<PreviewResult>? _held;

        public void Start(Func<PreviewResult> job)
        {
            if (held)
            {
                _held = job;
                return;
            }

            _inline.Start(job);
        }

        public bool TryTake([NotNullWhen(true)] out PreviewResult? result) => _inline.TryTake(out result);

        public void Finish()
        {
            if (_held is { } job)
            {
                _held = null;
                _inline.Start(job);
            }
        }
    }

    private sealed class StepReaders(long step) : IWorldReaders
    {
        public long Step { get; } = step;

        public IRoadNetworkReader Roads => throw new NotSupportedException();

        public ITerrainReader Terrain => throw new NotSupportedException();
    }

    // Reads one cell of the ground, as the evaluator does at the end of a bank.
    private sealed class BankReader(Mm2 end) : IPlanEvaluator<RoadPlan>
    {
        public void Evaluate(in RoadPlan plan, IWorldReaders world, PlanEvaluation result)
        {
            _ = world.Terrain.Surface(world.Terrain.Shape.CellContaining(end));
            result.AddPart(PlanPartClass.Buildable);
        }
    }

    private sealed class ScriptedEvaluator : IPlanEvaluator<RoadPlan>
    {
        public List<long> StepsRead { get; } = [];

        public List<int> SectionsAsked { get; } = [];

        public List<RoadPlan> PlansAsked { get; } = [];

        public void Evaluate(in RoadPlan plan, IWorldReaders world, PlanEvaluation result)
        {
            StepsRead.Add(((StepReaders)world).Step);
            SectionsAsked.Add(plan.Sections.Length);
            PlansAsked.Add(plan);
            result.AddPart(PlanPartClass.Buildable);
        }
    }

    private sealed class TestRules : IRoadRulesReader
    {
        public int MinNodeSpacingMm { get; init; } = 1000;

        public int MaxRoadWidthMm => 4000;

        public JunctionShape JunctionShape => new(1_000, 4_000, TestStrokeLimits.ToleranceMm);

        public JunctionLimits JunctionLimits { get; init; } = TestStrokeLimits.Junctions;

        public RoadElevationRules? Heights { get; init; }

        public RoadElevationRules Elevation => Heights ?? throw new NotSupportedException();

        public ImmutableArray<RoadTypeLimits> Types { get; init; } = [new RoadTypeLimits(TestStrokeLimits.MinRadiusMm, 1500, 4000)];

        public ImmutableArray<Duration> SurfaceWorkPerM2 => [new(1_800_000)];

        public RoadFootbridgeRules? Footbridge { get; init; }
    }

    private sealed class FakeInbox : IPlayerCommandInbox
    {
        public List<object> Submitted { get; } = [];

        public int QueuedCount => Submitted.Count;

        public CommandTicket Submit<TCommand>(in TCommand command)
            where TCommand : struct
        {
            Submitted.Add(command);
            return new CommandTicket(CommandOrigin.Player, default, Submitted.Count);
        }

        public IPlayerCommandBatch BeginBatch() => throw new NotSupportedException();

        public bool TryWithdraw(CommandTicket ticket) => true;
    }

    // Nothing here is loaded.
    private sealed class NoClosures : ILoadedWalkingClosures
    {
        public void CloseToWalkingOnLoad(ReadOnlySpan<CellIndex> cells)
        {
        }
    }

    private sealed class NoAudit : IResourceAudit
    {
        public void Entered(LotVariant variant, long quantity)
        {
        }

        public void Left(LotVariant variant, long quantity)
        {
        }

        public void Restart(IEnumerable<Lot> held)
        {
        }

        public IReadOnlyList<ConservationViolation> Check(ResourceSites sites) => [];
    }
}
