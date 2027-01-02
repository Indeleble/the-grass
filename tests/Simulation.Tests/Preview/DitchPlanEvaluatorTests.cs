using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Tests.Roads;
using TheGrass.Simulation.Tests.World.Terraforming;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Preview;

/// <summary>Story obras-hidraulicas 014: the preview of a ditch plan says what the handler will say.</summary>
public sealed partial class DitchPlanEvaluatorTests
{
    private const int Side = 32;
    private const int ChunkSide = 16;
    private const int Ground = 100_000;
    private const int WidthCm = 50;
    private const int DepthUnits = 3_000;
    private const int RadiusMm = 5_000;

    private static readonly GridShape Shape = new(Side, Side, ChunkSide);
    private static readonly Ratio Slope = new(3, 1_000);
    private static readonly DitchProfile Standard = new(WidthCm, DepthUnits, false, false);

    [Fact]
    public void Capture_AFaceWithACanal_IsReadAsTheStateReadsIt()
    {
        var world = new World();
        world.Build(Straight());

        var reader = new CaptureTerrainReader(world.Capture());

        var face = Shape.EastFace(Cell(0, 5));
        Assert.True(world.Terrain.TryGetChannel(face, out var expected));
        Assert.True(reader.TryGetChannel(face, out var read));
        Assert.Equal(
            (expected.Face, expected.WidthCm, expected.BedUnits, expected.LengthMm),
            (read.Face, read.WidthCm, read.BedUnits, read.LengthMm));
        Assert.False(reader.TryGetChannel(Shape.SouthFace(Cell(0, 5)), out _));
    }

    [Fact]
    public void Capture_AFinishedWall_RaisesItsCellToItsCrown()
    {
        var world = new World();
        world.RaiseWall(Cell(2, 5));

        var reader = new CaptureTerrainReader(world.Capture());

        Assert.Equal(world.Terrain.Effective(Cell(2, 5)), reader.Effective(Cell(2, 5)));
        Assert.Equal(new Elevation(Ground), reader.Effective(Cell(3, 5)));
    }

    // The trip: evaluate, send the command of the preview, and the handler takes it.
    [Fact]
    public void Evaluate_ABuildableTrace_GivesTheCommandTheHandlerAccepts()
    {
        var world = new World();

        var preview = Assert.Single(world.Evaluate(Trace(Straight())));

        Assert.Equal(PlanPartClass.Buildable, preview.Class);
        Assert.Empty(preview.Findings);
        var command = Assert.NotNull(preview.Order);
        Assert.Equal(FacesOf(Straight()), command.Faces);
        Assert.Equal(Standard, command.Profile);
        Assert.Equal(Slope, command.Slope);
        Assert.True(world.Send(command).Applied);
    }

    // Today's data: ground and bed of each face, from the high side of the ditch (rule 29).
    [Fact]
    public void Evaluate_GivesTheGroundAndTheBedOfEachFaceFromTheHighSide()
    {
        var world = new World(height: cell => cell.Value % Side < 2 ? Ground + 1_000 : Ground);

        var preview = Assert.Single(world.Evaluate(Trace(Straight())));

        Assert.True(world.Send(preview.Order!.Value).Applied);
        Assert.Equal(FacesOf(Straight()), preview.Levels.Select(level => level.Face));
        Assert.All(preview.Levels, level =>
        {
            Assert.True(world.Terrain.TryGetChannel(level.Face, out var row));
            Assert.Equal(level.Ground.Units - row.BedUnits, level.Bed.Units);
        });
        Assert.Equal(Ground + 1_000, preview.Levels[0].Ground.Units);
        Assert.Equal(Ground, preview.Levels[1].Ground.Units);
    }

    [Fact]
    public void Evaluate_AMouthWithAHollow_IsBuildableAndKeepsTheMouth()
    {
        var world = new World(height: cell => cell == Cell(0, 5) ? Ground - 10_000 : Ground);
        var mouth = Standard with { OpensAtStart = true };

        var preview = Assert.Single(world.Evaluate(Trace(Straight(), mouth)));

        Assert.Equal(PlanPartClass.Buildable, preview.Class);
        Assert.True(preview.Order!.Value.Profile.OpensAtStart);
        Assert.True(world.Send(preview.Order.Value).Applied);
    }

    // Rule 32: the arc is opened to the radius, and what follows it moves with its end.
    [Fact]
    public void Evaluate_AnArcUnderTheRadius_IsAdjustedAndNotRefused()
    {
        var world = new World();
        var drawn = new Stroke(
            [new(new(11_000, 21_000)), new(new(15_000, 21_000)), new(new(15_000, 31_000))],
            [new Primitive(2_000), default]);

        var preview = Assert.Single(world.Evaluate(Trace(drawn)));

        Assert.Equal(PlanPartClass.Adjusted, preview.Class);
        var finding = Assert.Single(preview.Findings);
        Assert.Equal((DitchReasons.CurveTooTight, 0), (finding.Reason, finding.Segment));
        var (points, primitives) = (preview.Stroke.Points.ToArray(), preview.Stroke.Primitives.ToArray());
        Assert.True(ArcRadius.IsAtLeast(points[0].Position, points[1].Position, primitives[0].SagittaMm, RadiusMm));
        Assert.Equal(
            (points[^2].Position.X, points[^2].Position.Z + 10_000), (points[^1].Position.X, points[^1].Position.Z));
        Assert.True(world.Send(preview.Order!.Value).Applied);
    }

    [Theory]
    [InlineData(DitchReasons.FaceHasChannel)]
    [InlineData(DitchReasons.FaceOccupied)]
    [InlineData(DitchReasons.FaceUnderWorks)]
    [InlineData(DitchReasons.FaceInWall)]
    [InlineData(DitchReasons.OutsideMap)]
    [InlineData(DitchReasons.TooDeep)]
    [InlineData(DitchReasons.WidthOutOfRange)]
    [InlineData(DitchReasons.DepthOutOfRange)]
    [InlineData(DitchReasons.IntakeOutOfRange)]
    [InlineData(DitchReasons.MouthWithoutHole)]
    [InlineData(DitchReasons.RefusedByTheGround)]
    [InlineData(DitchReasons.NegativeSlope)]
    [InlineData(DitchReasons.UnknownType)]
    [InlineData(DitchReasons.WithoutFaces)]
    public void Evaluate_WhatCannotBeDug_GivesTheReasonOfTheHandler(string reason) =>
        AssertSameReason(Scenario(reason), reason);

    [Fact]
    public void Evaluate_ABuildingOnACell_GivesTheReasonOfTheHandler()
    {
        var world = new World(occupied: Cell(2, 5));

        AssertSameReason((world, Trace(Straight())), DitchReasons.FaceOccupied);
    }

    // Hydraulic works rule 3: an empty one counts too.
    [Fact]
    public void Evaluate_AStockpileOnACell_GivesTheReasonOfTheHandler()
    {
        var world = new World();
        world.PlaceStockpile(Cell(2, 5));

        AssertSameReason((world, Trace(Straight())), DitchReasons.FaceInStockpile);
    }

    [Fact]
    public void Evaluate_BesideAStockpile_IsBuildable()
    {
        var world = new World();
        world.PlaceStockpile(Cell(2, 6));

        var preview = Assert.Single(world.Evaluate(Trace(Straight())));

        Assert.Equal(PlanPartClass.Buildable, preview.Class);
        Assert.True(world.Send(preview.Order!.Value).Applied);
    }

    [Fact]
    public void Evaluate_ARoadPlannedAndNotStarted_GivesTheReasonOfTheHandler()
    {
        var world = new World();
        world.LayRoad(isBuilt: false);

        AssertSameReason((world, Trace(Straight())), DitchReasons.FaceOccupied);
    }

    // The trace stops at the batters, two metres short of the strip.
    [Theory]
    [InlineData(RoadWorks.NotStarted, DitchReasons.FaceOccupied)]
    [InlineData(RoadWorks.Started, DitchReasons.FaceOccupied)]
    [InlineData(RoadWorks.Finished, DitchReasons.FaceOccupied)]
    [InlineData(RoadWorks.CancelledAndClosing, DitchReasons.FaceUnderWorks)]
    public void Evaluate_OverTheBattersOfARoad_GivesTheReasonOfTheHandler(RoadWorks works, string reason)
    {
        var world = new World();
        world.LayRoadWithWorks(works, Cell(2, 5));

        AssertSameReason((world, Trace(Line(new(1_000, 11_000), new(5_000, 11_000)))), reason);
    }

    // Only the live section counts, not the other orders of its road.
    [Fact]
    public void Evaluate_OverTheBattersOfARoadTakenAway_IsBuildable()
    {
        var world = new World();
        world.LayRoadWithWorks(RoadWorks.FinishedAndTakenAway, Cell(2, 5));

        var preview = Assert.Single(world.Evaluate(Trace(Straight())));

        Assert.Equal(PlanPartClass.Buildable, preview.Class);
        Assert.True(world.Send(preview.Order!.Value).Applied);
    }

    // Hydraulic works rule 13: a footbridge leaves the face free.
    [Fact]
    public void Evaluate_UnderAFootbridge_IsBuildable()
    {
        var rules = FootbridgeCrossingTests.FootbridgeRulesOfData();
        var world = new World(rules: rules);
        world.LayRoad(isBuilt: true, rules.Footbridge!.TypeId);

        var preview = Assert.Single(world.Evaluate(Trace(Straight())));

        Assert.Equal(PlanPartClass.Buildable, preview.Class);
        Assert.True(world.Send(preview.Order!.Value).Applied);
    }

    [Fact]
    public void Evaluate_ATraceThatPassesAFaceTwice_SaysItHasACanal()
    {
        var points = new Mm2[]
        {
            new(1_000, 11_000), new(7_000, 11_000), new(7_000, 15_000), new(3_000, 15_000), new(3_000, 11_000),
            new(7_000, 11_000),
        };
        var looped = new Stroke([.. points.Select(point => new StrokePoint(point))], new Primitive[points.Length - 1]);

        AssertSameReason((new World(), Trace(looped)), DitchReasons.FaceHasChannel);
    }

    [Fact]
    public void Evaluate_WidthAndDepthOutOfRange_GivesBothReasons()
    {
        var wrong = new DitchProfile(10, 50_000, false, false);

        var preview = Assert.Single(new World().Evaluate(Trace(Straight(), wrong)));

        Assert.Equal(
            [DitchReasons.WidthOutOfRange, DitchReasons.DepthOutOfRange], preview.Findings.Select(f => f.Reason));
    }

    [Fact]
    public void Evaluate_TooDeep_NamesTheFirstFaceAtFault()
    {
        var (world, trace) = Scenario(DitchReasons.TooDeep);

        var finding = Assert.Single(Assert.Single(world.Evaluate(trace)).Findings);

        Assert.Equal(4, finding.Place);
        Assert.Equal(FacesOf(Straight())[4], finding.Face);
    }

    // The commands of a plan apply one after another: the faces of the first are taken for the second.
    [Fact]
    public void Evaluate_ASecondTraceOverAFaceOfTheFirst_SaysItHasACanal()
    {
        var world = new World();

        var previews = world.Evaluate(Trace(Straight()), Trace(Line(new(1_000, 11_000), new(5_000, 11_000))));

        Assert.Equal(PlanPartClass.Buildable, previews[0].Class);
        Assert.Equal(DitchReasons.FaceHasChannel, previews[1].Findings[0].Reason);
        Assert.Null(previews[1].Order);
        Assert.True(world.Send(previews[0].Order!.Value).Applied);
    }

    // Story 052, rule 27: a plan is one command.
    [Fact]
    public void Evaluate_APlanOfTwoTraces_GivesOneCommandThatBuildsBoth()
    {
        var world = new World();

        var plan = world.EvaluatePlan(Trace(Straight()), Trace(Line(new(1_000, 21_000), new(17_000, 21_000))));

        Assert.Equal(2, plan.Command!.Value.Traces.Length);
        Assert.Equal(plan.Traces[1].Order, plan.Command.Value.Traces[1]);
        Assert.True(world.Send(plan.Command.Value).Applied);
    }

    [Fact]
    public void Evaluate_APlanWithATraceThatCannotBeBuilt_GivesNoCommand()
    {
        var plan = new World().EvaluatePlan(Trace(Straight()), Trace(Straight()));

        Assert.NotNull(plan.Traces[0].Order);
        Assert.Null(plan.Command);
    }

    [Fact]
    public void Evaluate_AnEmptyPlan_GivesNoCommand() => Assert.Null(new World().EvaluatePlan().Command);

    /// <summary>How far the works of a road have got.</summary>
    public enum RoadWorks
    {
        NotStarted,
        Started,
        Finished,
        FinishedAndTakenAway,
        CancelledAndClosing,
    }

    private static void AssertSameReason((World World, DitchTrace Trace) scenario, string reason)
    {
        var (world, trace) = scenario;

        var preview = Assert.Single(world.Evaluate(trace));

        Assert.Equal(PlanPartClass.NotBuildable, preview.Class);
        Assert.Equal(reason, preview.Findings[0].Reason);
        Assert.Null(preview.Order);
        var faces = trace.Stroke.Points.ToArray().All(point => point.Position.X >= 0) ? FacesOf(trace.Stroke) : [];
        var outcome = world.Send(BuildDitches.TraceOf(
            trace.Stroke, trace.TypeId, trace.Profile, trace.Slope, PinsOf(trace), faces));
        Assert.False(outcome.Applied);
        Assert.Equal(DitchReasons.CodeOf(reason), outcome.Reason);
    }

    private static (World World, DitchTrace Trace) Scenario(string reason) =>
        OfTheGround(reason) is { } world ? (world, Trace(Straight())) : (new World(), Asked(reason));

    // The straight trace over a world that will not take it; null if the fault is in what is asked.
    private static World? OfTheGround(string reason)
    {
        var world = new World();
        switch (reason)
        {
            case DitchReasons.FaceHasChannel:
                world.Build(Straight());
                return world;
            case DitchReasons.FaceOccupied:
                world.LayRoad(isBuilt: true);
                return world;
            case DitchReasons.FaceUnderWorks:
                world.OrderWorksAt(Cell(2, 5));
                return world;
            case DitchReasons.FaceInWall:
                world.RaiseWall(Cell(2, 5));
                return world;
            case DitchReasons.TooDeep:
                // A ridge: too deep from either end.
                return new World(height: cell => cell.Value % Side is 4 or 5 ? Ground + 20_000 : Ground);
            case DitchReasons.RefusedByTheGround:
                return new World(height: cell => cell == Cell(8, 5) ? Ground + 5_000_000 : Ground);
            default:
                return null;
        }
    }

    private static DitchTrace Asked(string reason)
    {
        var straight = Trace(Straight());

        return reason switch
        {
            DitchReasons.OutsideMap => Trace(Line(new(-1_000, 11_000), new(5_000, 11_000))),
            DitchReasons.WidthOutOfRange => Trace(Straight(), Standard with { WidthCm = 110 }),
            DitchReasons.DepthOutOfRange => Trace(Straight(), Standard with { DepthUnits = 1_000 }),
            DitchReasons.IntakeOutOfRange => straight with { IntakeDepthUnits = 100 },
            DitchReasons.MouthWithoutHole => Trace(Straight(), Standard with { OpensAtStart = true }),
            DitchReasons.NegativeSlope => straight with { Slope = new Ratio(-1, 1_000) },
            DitchReasons.UnknownType => straight with { TypeId = 7 },
            DitchReasons.WithoutFaces => Trace(Line(new(1_000, 11_000), new(1_500, 11_000))),
            _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "No scenario gives it."),
        };
    }

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    private static Stroke Line(Mm2 from, Mm2 to) => new([new(from), new(to)], [default(Primitive)]);

    // East along the row of cells 5, faces 0 to 7.
    private static Stroke Straight() => Line(new(1_000, 11_000), new(17_000, 11_000));

    private static ImmutableArray<FaceIndex> FacesOf(Stroke stroke) =>
        [.. ChannelResolve.ResolveChannel(stroke, Side, Side, new Bare()).Faces.Select(face => face.Face)];

    private static DitchTrace Trace(Stroke stroke) => Trace(stroke, Standard);

    private static DitchTrace Trace(Stroke stroke, DitchProfile profile) => new(stroke, 0, profile, Slope);

    // The straight scenarios run on the flat: the shore of their first face is the ground.
    private static ImmutableArray<PinnedBed> PinsOf(DitchTrace trace) =>
        trace.IntakeDepthUnits is { } intake ? [new PinnedBed(0, new Elevation(Ground - intake))] : [];

    // A state with its handler and its publishers, and the capture mounted from what they publish.
    private sealed class World
    {
        private readonly TypeTable _types = new();
        private readonly RoadPlanRules _rules;
        private readonly RoadNetwork _network = new(4, 4, 64_000);
        private readonly WorkOrders _orders = new();
        private readonly ResourceState _resources = new(SurplusDoubles.Catalogue);
        private readonly Stockpiles _stockpiles;
        private readonly PublisherRegistry _registry = new();
        private readonly List<StandingWall> _walls = [];
        private readonly CommandQueue _queue;
        private long _step;
        private long _sent;

        public World(
            Func<CellIndex, int>? height = null, CellIndex? occupied = null, RoadPlanRules? rules = null)
        {
            _rules = rules ?? RoadRulesOfData.Rules;
            var surface = Enumerable.Range(0, Shape.CellCount)
                .Select(cell => height?.Invoke(new CellIndex(cell)) ?? Ground).ToArray();
            var occupancy = new byte[Shape.CellCount];
            if (occupied is { } building)
            {
                occupancy[building.Value] = (byte)CellOccupancy.NoBuilding;
            }

            Terrain = new TerrainGrid(new()
            {
                Shape = Shape,
                SubstrateIds = ["silt"],
                Surface = surface,
                ReferenceSurface = surface,
                TopLayerSubstrate = new byte[Shape.CellCount],
                BottomSubstrate = new byte[Shape.CellCount],
                BottomTop = surface.Select(level => level - 10_000).ToArray(),
                Occupancy = occupancy,
            });
            _stockpiles = SurplusDoubles.Empty(_resources);
            var ditches = new Ditches(_types, Terrain);
            var faces = new DitchFaceUse(
                Terrain, new RoadFootprints(_network, Orders(), Terrain, _rules), _network,
                new RoadDecksByType(_network, _rules), _orders, _stockpiles.Covers);
            var types = new CommandTypeRegistry();
            BuildDitches.Register(types);
            _queue = new CommandQueue(types, new EmitterTable([], []));
            _queue.RegisterHandler(new BuildDitchHandler(ditches, _types, Terrain, new TerrainEditor(Terrain), faces));
            _registry.Register(new RoadNetworkPublisher(_network));
            _registry.Register(new EarthworksPublisher(_orders, _stockpiles, () => []));
            _registry.Register(new DitchPublisher(ditches, Terrain));
        }

        public TerrainGrid Terrain { get; }

        public HashSet<CellIndex> Water { get; } = [];

        public List<PublishedExcavation> Excavations { get; } = [];

        public ImmutableArray<DitchTracePreview> Evaluate(params DitchTrace[] traces) =>
            EvaluatePlan(traces).Traces;

        public DitchPlanPreview EvaluatePlan(params DitchTrace[] traces) =>
            EvaluateIn(Enumerable.Range(0, Shape.ChunkCount).Select(chunk => new TerrainChunk(chunk)), traces);

        public DitchPlanPreview EvaluateAfter(DitchPlanPreview queued, params DitchTrace[] traces) =>
            new DitchPlanEvaluator(_types, _rules).Evaluate(
                new DitchPlan([.. traces]) { Queued = [.. queued.Traces.SelectMany(ditch => ditch.Levels)] },
                Capture(Enumerable.Range(0, Shape.ChunkCount).Select(chunk => new TerrainChunk(chunk))));

        public DitchPlanPreview EvaluateIn(IEnumerable<TerrainChunk> captured, params DitchTrace[] traces) =>
            new DitchPlanEvaluator(_types, _rules).Evaluate(new DitchPlan([.. traces]), Capture(captured));

        public CommandOutcome Send(DitchTraceOrder trace) => Send(BuildDitches.CommandOf(trace));

        public CommandOutcome Send(BuildDitchCommand command)
        {
            var ticket = new CommandTicket(CommandOrigin.Player, new EmitterId(0), ++_sent);
            _queue.Enqueue(ticket, command);
            _queue.ApplyPending(_sent);

            Assert.True(_queue.Outcomes.TryGet(ticket, out var outcome));
            return outcome;
        }

        public void Build(Stroke stroke) => Assert.True(
            Send(BuildDitches.TraceOf(stroke, 0, Standard, Slope, [], FacesOf(stroke))).Applied);

        public RoadSectionId LayRoad(bool isBuilt, int typeId = 0)
        {
            var (start, end) = (new Mm2(9_000, 1_000), new Mm2(9_000, 21_000));
            var id = _network.AddSection(new(
                _network.AddRoad(), _network.AddNode(start, Ground), _network.AddNode(end, Ground), typeId, 2_000,
                RoadPlanMode.Straight, RoadProfileMode.FollowTerrain, Line(start, end)));
            if (isBuilt)
            {
                _network.Transition(id, RoadSectionState.UnderConstruction);
                _network.Transition(id, RoadSectionState.Built);
            }

            return id;
        }

        // The road with an order that digs its strip and a batter beside it.
        public void LayRoadWithWorks(RoadWorks works, CellIndex batter)
        {
            var id = LayRoad(isBuilt: false);
            var strip = RoadPlanSurface.StripCells(Shape, _network.Axis(id), _network.Section(id).WidthMm);
            CellIndex[] cells = [batter, .. strip];
            var order = _orders.Create(
                [
                    new(
                        SegmentTask.Cut, new Duration(1_000),
                        [.. cells.Select(cell => new TargetCell(cell, new Elevation(Ground - 1_000)))]),
                ],
                cells, group: new RoadGroupId(_network.Section(id).Road.Value));
            _network.RememberWorkOrder(id, order);
            if (works == RoadWorks.NotStarted)
            {
                return;
            }

            Assert.True(_orders.TryMove(order, WorkOrderState.Started));
            _network.Transition(id, RoadSectionState.UnderConstruction);
            if (works == RoadWorks.CancelledAndClosing)
            {
                Assert.True(_orders.TryMove(order, WorkOrderState.Closing));
                _network.Transition(id, RoadSectionState.Cancelled);
            }
            else if (works != RoadWorks.Started)
            {
                Finish(order);
                _network.Transition(id, RoadSectionState.Built);
            }

            if (works == RoadWorks.FinishedAndTakenAway)
            {
                _network.Transition(id, RoadSectionState.Dismantled);
            }
        }

        private void Finish(WorkOrderId order)
        {
            var segment = _orders.Segments.Of(order)[0];
            Assert.True(_orders.TryMove(segment, SegmentState.InProgress));
            Assert.True(_orders.TryMove(segment, SegmentState.Finished));
            Assert.True(_orders.TryMove(order, WorkOrderState.Finished));
        }

        // Neither the validation nor the cancellation is reached: the footprints only read the orders.
        private RoadWorkOrders Orders() => new(null!, _orders, null!);

        public void OrderWorksAt(CellIndex cell) => _orders.Create(
            [new(SegmentTask.Cut, new Duration(1_000), [new(cell, new Elevation(Ground - 1_000))])], [cell]);

        public void PlaceStockpile(CellIndex cell) =>
            _stockpiles.Add([cell], new StorageSites(_resources).Create());

        // The state holds the rise of the wall; the publication, the wall.
        public void RaiseWall(CellIndex cell)
        {
            new TerrainEditor(Terrain).Apply(TerrainEdit.ObstacleRise(new CellThickness[] { new(cell, 20_000) }));
            _walls.Add(new StandingWall(
                cell, new Elevation(Ground), new Elevation(Ground + 20_000), StepDirection.West));
        }

        public void Fill(int thickness, params CellIndex[] cells) => new TerrainEditor(Terrain).Apply(TerrainEdit.Fill(
            cells.Select(cell => new CellThickness(cell, thickness)).ToArray(), substrate: 0, hasSoil: false));

        public WorldCapture Capture() =>
            Capture(Enumerable.Range(0, Shape.ChunkCount).Select(chunk => new TerrainChunk(chunk)));

        private WorldCapture Capture(IEnumerable<TerrainChunk> captured)
        {
            _registry.Publish(default(StepContext) with { Step = ++_step });
            Assert.True(_registry.View.TryTakeNext(out var publication));
            var roads = publication.Shared<PublishedRoadNetwork>()[0];
            var works = publication.Shared<PublishedEarthworks>()[0];
            var ditches = publication.Shared<PublishedDitches>()[0];
            _registry.View.Release(publication);
            var earthworks = new PublishedEarthworks(
                works.Orders, [.. _walls], works.Stockpiles, works.Storages, works.StockpileCapacityCm3)
            {
                Excavations = [.. Excavations],
            };

            return new WorldCapture(
                _step, Shape, captured.Select(ChunkOf),
                new CapturedObjects(roads, earthworks) { Ditches = ditches, Water = Water });
        }

        private CapturedChunk ChunkOf(TerrainChunk chunk)
        {
            var count = ChunkDeltaSet.ValuesPerChunk;
            var (relief, occupancy, locks) = (new int[count], new byte[count], new byte[count]);
            var (topSubstrate, topThickness, bottomSubstrate) = (new byte[count], new int[count], new byte[count]);
            var (bottomTop, fillCount, fills) = (new int[count], new ushort[count], new ColumnFill[count]);
            var (row, column) = (chunk.Value / Shape.ChunksX, chunk.Value % Shape.ChunksX);
            var first = (row * ChunkSide * Side) + (column * ChunkSide);
            for (var slot = 0; slot < count; slot++)
            {
                var cell = new CellIndex(first + ((slot / ChunkSide) * Side) + (slot % ChunkSide));
                relief[slot] = Terrain.Surface(cell).Units;
                occupancy[slot] = (byte)Terrain.Occupancy(cell);
                locks[slot] = Terrain.IsColumnLocked(cell) ? (byte)1 : (byte)0;
                var strata = Terrain.Column(cell);
                (topSubstrate[slot], topThickness[slot]) = (strata.TopLayerSubstrate, strata.TopLayerThickness);
                (bottomSubstrate[slot], bottomTop[slot]) = (strata.BottomSubstrate, strata.BottomTop.Units);
                fillCount[slot] = (ushort)strata.FillCount;
                if (strata.FillCount > 0)
                {
                    // No test fills a cell twice.
                    var fill = strata.FillFromTop(0);
                    fills[slot] = new ColumnFill(fill.Substrate, fill.HasSoil, fill.Thickness);
                }
            }

            return new CapturedChunk(
                chunk,
                new ChunkGroundLayers(relief, occupancy, locks),
                new ChunkColumnLayers(topSubstrate, topThickness, bottomSubstrate, bottomTop, fillCount, [fills]));
        }
    }

    private sealed class Bare : IFaceReader
    {
        public FaceUse UseOf(FaceIndex face) => FaceUse.Free;
    }

    private sealed class TypeTable : IContentTable<DitchType>
    {
        public int Count => 1;

        public bool Contains(int id) => id == 0;

        public int IdOf(string textId) => 0;

        public DitchType Get(int id) => new()
        {
            MinWidthCm = 20,
            MaxWidthCm = 100,
            MinDepthUnits = 2_000,
            MaxChosenDepthUnits = 10_000,
            MinIntakeDepthUnits = 500,
            WidthCm = WidthCm,
            DepthUnits = DepthUnits,
            MaxDepthUnits = 15_000,
            DefaultSlope = Slope,
            MinCurveRadiusMm = RadiusMm,
        };

        public string TextIdOf(int id) => "earth";

        public string OriginOf(int id) => "base";
    }
}
