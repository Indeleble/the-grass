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
        game.Build(Plan(Along(new(60_000, 80_000), new(60_000, 120_000))));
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

    // D78: a T or an X on a section whose works are not over.
    [Theory]
    [InlineData(RoadSectionState.ConfirmedNotStarted, 60_000, 100_000)]
    [InlineData(RoadSectionState.UnderConstruction, 60_000, 100_000)]
    [InlineData(RoadSectionState.Blocked, 60_000, 100_000)]
    [InlineData(RoadSectionState.ConfirmedNotStarted, 60_000, 120_000)]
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

    private static RoadPlan Plan(params RoadPlanSection[] sections) => new([.. sections]);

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
    }

    private sealed class Game
    {
        private static readonly IReadOnlyList<Substrate> Substrates = [Soil()];

        private readonly TerrainGrid _terrain;
        private readonly CommandQueue _queue;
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
            _queue.RegisterHandler(new BuildRoadHandler(Network, Port, _terrain, RoadRulesOfData.Rules));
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
