using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Tests.Water;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story caminos 010c: the works of a road in the validation mode, and cancelling it.
public sealed class RoadWorkTests
{
    private const int PlantRemovalMs = 1_800_000;

    [Fact]
    public void Advance_WhileTheOrderOfTheSectionIsNotFinished_LeavesTheSurfaceUnbuilt()
    {
        var world = new World();
        var section = world.AddSection(order: WorkOrderState.ConfirmedNotStarted);

        world.Progress.Advance(section);
        Assert.Equal(RoadSectionState.ConfirmedNotStarted, world.Network.Section(section).Condition.State);

        world.Orders.States[world.Network.WorkOrderOf(section)!.Value.Value] = WorkOrderState.Started;
        world.Progress.Advance(section);
        Assert.Equal(RoadSectionState.UnderConstruction, world.Network.Section(section).Condition.State);
        Assert.Equal(0, world.Plants.Removals);
    }

    // CA-21: in each section its order ends before its surface.
    [Fact]
    public void Advance_OnceTheOrderIsFinished_BuildsTheSurface()
    {
        var world = new World();
        var section = world.AddSection(order: WorkOrderState.Started);
        world.Progress.Advance(section);

        world.Orders.States[world.Network.WorkOrderOf(section)!.Value.Value] = WorkOrderState.Finished;
        world.Progress.Advance(section);

        Assert.Equal(RoadSectionState.Built, world.Network.Section(section).Condition.State);
    }

    [Fact]
    public void Advance_ASectionWithoutOrder_IsBuiltAtOnce()
    {
        var world = new World();
        var section = world.AddSection(order: null);

        world.Progress.Advance(section);

        Assert.Equal(RoadSectionState.Built, world.Network.Section(section).Condition.State);
    }

    // CA-22: five plants outside the earthworks are removed and add 5 x the work of removing one.
    [Fact]
    public void Advance_RemovesThePlantsOfTheSurface_AndAddsTheirWork()
    {
        var world = new World { PlantsUnderSections = 5 };
        var section = world.AddSection(order: null);

        var work = world.Progress.Advance(section);

        Assert.Equal(new Duration(5L * PlantRemovalMs), work);
        Assert.Equal(1, world.Plants.Removals);
    }

    [Fact]
    public void Advance_ABuiltSection_DoesNothingMore()
    {
        var world = new World { PlantsUnderSections = 5 };
        var section = world.AddSection(order: null);
        world.Progress.Advance(section);

        var work = world.Progress.Advance(section);

        Assert.Equal(new Duration(0), work);
        Assert.Equal(1, world.Plants.Removals);
    }

    // CA-54: a plan not begun leaves nothing.
    [Fact]
    public void Cancel_ARoadNotStarted_CancelsItsSectionsAndTheirOrders()
    {
        var world = new World();
        var section = world.AddSection(order: WorkOrderState.ConfirmedNotStarted);
        var road = world.Network.Section(section).Road;

        var outcome = world.Cancel(road);

        Assert.True(outcome.Applied);
        Assert.Equal(RoadSectionState.Cancelled, world.Network.Section(section).Condition.State);
        Assert.Equal([world.Network.WorkOrderOf(section)!.Value.Value], world.Orders.Cancelled);
    }

    // CA-54: what is done stays; here a finished order of an unfinished section, and a built section.
    [Fact]
    public void Cancel_ARoadBegun_KeepsWhatIsDone()
    {
        var world = new World();
        var done = world.AddSection(order: WorkOrderState.Finished);
        var built = world.AddSection(order: null, road: world.Network.Section(done).Road);
        world.Progress.Advance(built);
        var road = world.Network.Section(done).Road;

        var outcome = world.Cancel(road);

        Assert.True(outcome.Applied);
        Assert.Equal(RoadSectionState.Built, world.Network.Section(built).Condition.State);
        Assert.Equal(RoadSectionState.Cancelled, world.Network.Section(done).Condition.State);
        Assert.False(world.Network.Section(done).Condition.HasStarted);
        Assert.Empty(world.Orders.Cancelled);
    }

    [Fact]
    public void Cancel_ARoadWhoseOrderCannotBeGivenUp_IsRejectedAndNothingChanges()
    {
        var world = new World();
        var section = world.AddSection(order: WorkOrderState.Blocked);
        var before = world.StateHash();

        var outcome = world.Cancel(world.Network.Section(section).Road);

        Assert.False(outcome.Applied);
        Assert.Equal(CancelRoadRejections.NotCancellable, outcome.Reason);
        Assert.Equal(before, world.StateHash());
    }

    [Fact]
    public void Cancel_ARoadWithNothingToCancel_IsRejected()
    {
        var world = new World();
        var section = world.AddSection(order: null);
        world.Progress.Advance(section);

        var outcome = world.Cancel(world.Network.Section(section).Road);

        Assert.Equal(CancelRoadRejections.NotCancellable, outcome.Reason);
    }

    [Fact]
    public void Codec_ReadsBackWhatItWrites()
    {
        var types = new CommandTypeRegistry();
        CancelRoads.Register(types);
        var codecs = new CommandCodecs(types);
        CancelRoadCodecs.AddTo(codecs);
        var command = new CancelRoadCommand(new RoadId(7));
        var writer = new CanonicalWriter();

        codecs.Write(in command, writer);
        var read = (CancelRoadCommand)codecs.Read(new CanonicalReader(writer.WrittenBytes.ToArray()));

        Assert.Equal(command, read);
    }

    private sealed class FakeOrders : IRoadWorkOrders
    {
        public Dictionary<long, WorkOrderState> States { get; } = [];

        public List<long> Cancelled { get; } = [];

        public WorkOrderEvaluation Evaluate(
            RoadGroupId group,
            ReadOnlySpan<TargetCell> surface,
            ImmutableArray<JunctionPlatform> platforms = default,
            ImmutableArray<RoadNodeCells> nodes = default) => throw new NotSupportedException();

        public WorkOrderId Create(
            RoadGroupId group,
            ImmutableArray<TargetCell> surface,
            ImmutableArray<JunctionPlatform> platforms = default,
            ImmutableArray<RoadNodeCells> nodes = default) => throw new NotSupportedException();

        public bool TryGetState(WorkOrderId order, out WorkOrderState state) =>
            States.TryGetValue(order.Value, out state);

        public bool TryGetFootprint(WorkOrderId order, [NotNullWhen(true)] out RoadWorkOrderFootprint? footprint) =>
            throw new NotSupportedException();

        public bool CanCancel(WorkOrderId order) =>
            States.TryGetValue(order.Value, out var state)
            && state is WorkOrderState.ConfirmedNotStarted or WorkOrderState.Started;

        public void Cancel(WorkOrderId order)
        {
            Cancelled.Add(order.Value);
            States[order.Value] = WorkOrderState.Cancelled;
        }

        public RoadOrderRequest AskedOf(WorkOrderId order, IReadOnlyCollection<CellIndex> strip) =>
            throw new NotSupportedException();

        public ReasonCode RejectionToReplace(IReadOnlyList<RoadOrderRequest> requests) =>
            throw new NotSupportedException();
    }

    private sealed class FakePlants : IRoadPlants
    {
        public int Count { get; set; }

        public int Removals { get; private set; }

        public int RemoveUnder(RoadSectionId section)
        {
            Removals++;
            return Count;
        }
    }

    private sealed class World
    {
        private readonly CommandQueue _queue;
        private long _sent;
        private long _nextOrder;

        public World()
        {
            var types = new CommandTypeRegistry();
            CancelRoads.Register(types);
            _queue = new CommandQueue(types, new EmitterTable([], []));
            _queue.RegisterHandler(new CancelRoadHandler(
                Network, Orders, SoilTestWorld.FlatTerrain(new GridShape(128, 128, chunkSideCells: 32)), RoadRulesOfData.Rules));
            var rates = new RoadWorkRates(new Duration(PlantRemovalMs), default, default, default, default);
            Progress = new RoadWorkProgress(Network, Orders, Plants, rates);
        }

        public RoadNetwork Network { get; } = new(4, 4, 64_000);

        public FakeOrders Orders { get; } = new();

        public FakePlants Plants { get; } = new();

        public RoadWorkProgress Progress { get; }

        public int PlantsUnderSections
        {
            set => Plants.Count = value;
        }

        public RoadSectionId AddSection(WorkOrderState? order, RoadId? road = null)
        {
            var id = road ?? Network.AddRoad();
            var (start, end) = (Network.AddNode(new(10_000, 10_000), 0), Network.AddNode(new(20_000, 10_000), 0));
            var section = Network.AddSection(new(
                id, start, end, 0, 4_000, RoadPlanMode.Straight, RoadProfileMode.FollowTerrain,
                new Stroke([new(new(10_000, 10_000)), new(new(20_000, 10_000))], [default(Primitive)])));
            if (order is { } state)
            {
                var work = new WorkOrderId(++_nextOrder);
                Orders.States[work.Value] = state;
                Network.RememberWorkOrder(section, work);
            }

            return section;
        }

        public CommandOutcome Cancel(RoadId road)
        {
            var ticket = new CommandTicket(CommandOrigin.Player, new EmitterId(0), ++_sent);
            _queue.Enqueue(ticket, new CancelRoadCommand(road));
            _queue.ApplyPending(_sent);
            Assert.True(_queue.Outcomes.TryGet(ticket, out var outcome));

            return outcome;
        }

        public ulong StateHash()
        {
            var writer = new CanonicalWriter();
            Network.WriteState(writer, new RoadTypesOfOne());
            foreach (var (order, state) in Orders.States)
            {
                writer.Write(order);
                writer.Write((byte)state);
            }

            return writer.ComputeHash();
        }
    }

    private sealed class RoadTypesOfOne : TheGrass.Simulation.Content.IContentTable<int>
    {
        public int Count => 1;

        public bool Contains(int id) => id == 0;

        public int IdOf(string textId) => 0;

        public int Get(int id) => id;

        public string TextIdOf(int id) => "dirt_road";

        public string OriginOf(int id) => "base";
    }
}
