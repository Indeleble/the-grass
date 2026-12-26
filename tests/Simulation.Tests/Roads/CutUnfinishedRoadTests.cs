using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Tests.Session;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

/// <summary>
/// Story herramientas-de-trazado 114: a road drawn across another whose works have not begun splits it, with the real
/// orders of a mounted game on a map of 64 m.
/// </summary>
public sealed class CutUnfinishedRoadTests
{
    private const int Width = 4_000;
    private const int Metre = Elevation.UnitsPerMetre;
    private const int Ground = 100_000;
    private const int AcrossZ = 32_000;
    private const int StepsToBuild = 10;

    // Off the borders and the centres of the cells, where the two strips share cells beyond the closest four.
    private const int CrossingX = 31_300;

    private static readonly Mm2 West = new(12_000, AcrossZ);
    private static readonly Mm2 East = new(52_000, AcrossZ);

    private static readonly Func<int, int, int> Flat = (_, _) => 0;

    // One in ten eastwards and one in twenty southwards: a road that follows it cuts and fills.
    private static readonly Func<int, int, int> Hillside = (x, z) => x + (z / 2);

    // One in ten eastwards only: a grade under it only cuts.
    private static readonly Func<int, int, int> Eastwards = (x, _) => x;

    // CA-H114-1: an X and a T, with an order (hillside) and without one (flat).
    [Theory]
    [InlineData(false, 50_000)]
    [InlineData(false, AcrossZ)]
    [InlineData(true, 50_000)]
    [InlineData(true, AcrossZ)]
    public void Build_AcrossARoadNotStarted_SplitsItAtTheNewNode(bool isHillside, int endZ)
    {
        var game = new Game(isHillside ? Hillside : Flat);
        var first = game.Lay(Along(West, East));
        Assert.Equal(isHillside, game.Network.WorkOrderOf(first) is not null);

        var outcome = game.MustBuild(Along(new(CrossingX, 14_000), new(CrossingX, endZ)));

        Assert.Equal(RoadSectionState.Split, game.StateOf(first));
        var parts = game.PartsOf(first);
        Assert.Equal(2, parts.Count);
        Assert.All(parts, part => Assert.Equal(RoadSectionState.ConfirmedNotStarted, part.Condition.State));
        var node = parts[0].End;
        Assert.Equal(node, parts[1].Start);
        Assert.Equal(new Mm2(CrossingX, AcrossZ), game.Network.Node(node).Position);
        var across = game.Live.Where(section => section.Road.Value == outcome.ResultValue).ToList();
        Assert.Equal(endZ == AcrossZ ? 1 : 2, across.Count);
        Assert.All(across, section => Assert.True(section.Start == node || section.End == node));
    }

    // CA-H114-2
    [Fact]
    public void Build_AcrossARoadNotStarted_GivesUpItsOrderWithoutClosingAndOrdersItsParts()
    {
        var game = new Game(Hillside);
        var first = game.Lay(Along(West, East));
        var old = Assert.NotNull(game.Network.WorkOrderOf(first));

        game.MustBuild(Along(new(CrossingX, 14_000), new(CrossingX, 50_000)));

        Assert.Equal(WorkOrderState.Cancelled, game.OrderStateOf(old));
        Assert.DoesNotContain(game.SegmentsOf(old), segment => segment.IsClosing);
        var group = new RoadGroupId(game.Network.Section(first).Road.Value);
        Assert.All(game.PartsOf(first), part =>
        {
            var order = Assert.NotNull(game.Network.WorkOrderOf(part.Id));
            Assert.NotEqual(old, order);
            Assert.Equal(group, game.Orders.RoadGroupOf(order));
        });
    }

    // CA-H114-2: the banks of the old order are not levels it was asked for, so the parts make the same banks again and
    // no wider ones. The road goes through a mound at its west end, far from the crossing.
    [Fact]
    public void Build_AcrossARoadWithBanks_AsksItsPartsForTheSameLevels()
    {
        var game = new Game((x, _) => x is > 14_000 and < 24_000 ? 5 * Metre / 2 : 0);
        var first = game.Lay(Graded(West, East, Ground - (Metre / 10)));
        var before = game.TargetsOf([Assert.NotNull(game.Network.WorkOrderOf(first))]);
        var plan = Graded(new(44_000, 14_000), new(44_000, 50_000), Ground - (Metre / 10));
        var platform = Assert.Single(game.Surface(plan).Platforms).Cells;

        game.MustBuild(plan);

        var after = game.TargetsOf(game.PartsOf(first).Select(part => game.Network.WorkOrderOf(part.Id)).OfType<WorkOrderId>());
        Assert.Contains(before, target => Math.Abs(Game.CentreOf(target.Cell).Z - AcrossZ) > Width / 2);
        Assert.Equal(
            before.Where(target => !platform.Contains(target.Cell)), after.Where(target => !platform.Contains(target.Cell)));
    }

    // CA-H114-3
    [Fact]
    public void Build_AcrossARoadNotStarted_IsBuiltInTheValidationMode()
    {
        var game = new Game(Eastwards);
        var first = game.Lay(Sloped(West, East, Ground + West.X - 1_000, Ground + East.X - 1_000));

        game.MustBuild(Graded(new(CrossingX, 14_000), new(CrossingX, 50_000), Ground + CrossingX - 1_000));
        Assert.All(
            game.Live.Select(section => game.Network.WorkOrderOf(section.Id)).OfType<WorkOrderId>(),
            order => Assert.All(game.SegmentsOf(order), segment => Assert.Equal(SegmentTask.Cut, segment.Task)));
        game.Run(StepsToBuild);

        Assert.Equal(4, game.Live.Count());
        Assert.All(game.Live, section => Assert.Equal(RoadSectionState.Built, section.Condition.State));
        Assert.All(
            game.Network.SectionIds.Select(game.Network.WorkOrderOf).OfType<WorkOrderId>(),
            order => Assert.True(game.OrderStateOf(order) is WorkOrderState.Finished or WorkOrderState.Cancelled));
        Assert.Contains(game.Network.SectionIds, id => id == first);
    }

    // CA-H114-4
    [Theory]
    [InlineData(50_000)]
    [InlineData(AcrossZ)]
    public void Preview_OverACapture_GivesTheFingerprintOfTheState(int endZ)
    {
        var game = new Game(Hillside);
        var first = game.Lay(Along(West, East));
        game.Run(1);
        Assert.Equal(RoadSectionState.ConfirmedNotStarted, game.StateOf(first));
        var plan = Along(new(CrossingX, 14_000), new(CrossingX, endZ));

        var seen = game.PreviewOverACapture(plan).Fingerprint();

        Assert.Equal(game.Preview(plan).Fingerprint(), seen);
        Assert.True(game.Send(plan, seen).Applied);
    }

    // CA-H114-5
    [Theory]
    [InlineData(RoadSectionState.UnderConstruction)]
    [InlineData(RoadSectionState.Blocked)]
    public void Build_AcrossARoadWhoseWorksAreNotToBegin_IsRejectedAndNothingChanges(RoadSectionState state)
    {
        var game = new Game(Hillside);
        var first = game.Lay(Along(West, East));
        game.Network.Transition(first, state);

        game.AssertRejected(Along(new(CrossingX, 14_000), new(CrossingX, 50_000)), BuildRoadRejections.NotBuildable, first);
    }

    // CA-H114-5: the preview only sees the state of the section, one step behind that of its order.
    [Fact]
    public void Build_AcrossARoadWhoseOrderHasBegun_IsRejectedAsChangedAndNothingChanges()
    {
        var game = new Game(Hillside);
        var first = game.Lay(Along(West, East));
        Assert.True(game.Orders.TryMove(Assert.NotNull(game.Network.WorkOrderOf(first)), WorkOrderState.Started));
        var before = game.Hash();

        var outcome = game.Build(Along(new(CrossingX, 14_000), new(CrossingX, 50_000)));

        Assert.False(outcome.Applied);
        Assert.Equal(RejectionReasons.ResultChanged, outcome.Reason);
        Assert.Equal(before, game.Hash());
    }

    // CA-H114-5: the new works of a section being replaced.
    [Fact]
    public void Build_AcrossTheReplacementOfARoad_IsRejectedAndNothingChanges()
    {
        var game = new Game(Flat);
        var first = game.Lay(Along(West, East));
        game.Network.Transition(first, RoadSectionState.UnderConstruction);
        game.Network.Transition(first, RoadSectionState.Built);
        Assert.True(game.Move(game.Network.Section(first).End, new(52_000, 44_000)).Applied);
        var replacement = Assert.NotNull(game.Network.ReplacementOf(first));

        game.AssertRejected(
            Along(new(46_000, 37_000), new(46_000, 56_000)), BuildRoadRejections.NotBuildable, replacement);
    }

    // CA-H114-6: whatever is confirmable is applied without an exception, and what is not is said by the preview. Up to
    // three roads across the same one, so that some cut its parts and each other.
    [Fact]
    public void Build_AcrossRoadsAtManyAnglesAndSlopes_AppliesWhatThePreviewAccepts()
    {
        const int Trials = 100;
        var random = new Random(114);
        var (firstCuts, laterCuts, overlapped) = (0, 0, 0);
        for (var trial = 0; trial < Trials; trial++)
        {
            var (east, south) = (random.Next(-200, 201), random.Next(-200, 201));
            var game = new Game((x, z) => (int)(((long)x * east / 100) + ((long)z * south / 100)));
            game.Lay(Along(West, East, random.Next(1_500, 4_001)));
            for (var crossing = 0; crossing < 3; crossing++)
            {
                var plan = CrossingOf(random);
                var evaluation = game.Preview(plan);
                var before = game.Hash();

                var outcome = game.Build(plan);

                var described = $"trial {trial}.{crossing}: slopes {east} and {south}, {string.Join(" ", plan.Sections[0].Stroke.Points.ToArray())}";
                Assert.True(RoadPlanLimits.IsConfirmable(evaluation) == outcome.Applied, $"{described}: {outcome.Reason.Id}");
                Assert.True(outcome.Applied || before == game.Hash(), described);
                overlapped += OverlapsAnOrder(evaluation) ? 1 : 0;
                if (outcome.Applied)
                {
                    _ = crossing == 0 ? firstCuts++ : laterCuts++;
                }
            }
        }

        // Not an empty check: most of the first crossings can be built, and some of the later ones.
        Assert.InRange(firstCuts, Trials / 2, Trials);
        Assert.InRange(laterCuts, Trials / 10, 2 * Trials);
        Assert.InRange(overlapped, 1, 3 * Trials);
    }

    // CA-H114-6: the banks of a deep trench reach the strip of the road it crosses, outside the cells of the node.
    [Fact]
    public void Build_WhoseBanksTreadOnTheOrderOfTheRoadItCrosses_IsRejectedForItsEarthworks()
    {
        var game = new Game(Flat);
        const int Trench = Ground - (3 * Metre / 2);
        game.Lay(Graded(West, East, Trench));
        var plan = Graded(new(CrossingX, 14_000), new(CrossingX, 50_000), Trench);
        var before = game.Hash();

        Assert.True(OverlapsAnOrder(game.Preview(plan)));
        Assert.Equal(BuildRoadRejections.NotBuildable, game.Build(plan).Reason);
        Assert.Equal(before, game.Hash());
    }

    // CA-H114-6, a road cut twice before it begins: the second one shares a part, and its orders, with the first.
    [Fact]
    public void Build_TwoRoadsAcrossOneNotStarted_SplitsItInThree()
    {
        var game = new Game(Hillside);
        var first = game.Lay(Along(West, East));

        game.MustBuild(Along(new(24_700, 14_000), new(24_700, 50_000)));
        game.MustBuild(Along(new(39_300, 14_000), new(39_300, 50_000)));

        Assert.Equal(3, game.PartsOf(first).Count);
        Assert.Equal(7, game.Live.Count());
    }

    // CA-H114-6: a road that cuts two not begun beside their node makes one junction of the three, and the parts of
    // each of them lay its platform over the parts of the other.
    [Fact]
    public void Build_AcrossTwoRoadsNotStartedBesideTheirNode_SplitsBoth()
    {
        var game = new Game(Hillside);
        var first = game.Lay(Along(West, East));
        var second = new RoadId(game.MustBuild(Along(new(32_000, 14_000), new(32_000, AcrossZ))).ResultValue);

        game.MustBuild(Along(new(20_000, 16_000), new(48_000, 44_000)));

        Assert.Equal(3, game.PartsOf(first).Count);
        Assert.Equal(2, game.Live.Count(section => section.Road == second));
    }

    // CA-H114-8
    [Fact]
    public void Build_AcrossARoadNotStarted_SavedLoadedAndContinued_GivesTheSameHash()
    {
        var game = new Game(Hillside);
        game.Lay(Along(West, East));
        game.MustBuild(Along(new(CrossingX, 14_000), new(CrossingX, 50_000)));

        var loaded = game.SavedAndLoaded();
        game.Run(StepsToBuild);
        loaded.Run(StepsToBuild);

        Assert.Equal(game.Hash(), loaded.Hash());
    }

    // CA-H114-9: a hollow under the crossing, so that the road is not at the level between its ends there.
    [Fact]
    public void Build_AcrossARoadThatFollowsAHollow_LeavesThePlatformOnItsPlane()
    {
        var game = new Game((x, z) => (int)((long)(x - 28_000) * (x - 28_000) / 80_000) + (z / 20));
        var first = game.Lay(Along(West, East));
        var plan = Along(new(CrossingX, 14_000), new(CrossingX, 50_000));
        var platform = Assert.Single(game.Surface(plan).Platforms);
        var middle = (game.HeightAtStart(first) + game.HeightAtEnd(first)) / 2;
        Assert.True(Math.Abs(platform.Plane.HeightAt(new(CrossingX, AcrossZ)) - middle) > Metre / 10);

        game.MustBuild(plan);
        game.Run(StepsToBuild);

        Assert.All(game.Live, section => Assert.Equal(RoadSectionState.Built, section.Condition.State));
        Assert.All(platform.Cells, cell => Assert.Equal(
            platform.Plane.HeightAt(Game.CentreOf(cell)), game.LevelOf(cell)));
    }

    private static bool OverlapsAnOrder(PlanEvaluation evaluation) => evaluation.Parts.SelectMany(part => part.Reasons).Any(
        reason => reason.Code == RoadPlanReasons.EarthworksRejected
            && reason.Parameters[0] == WorkOrderRejections.OverlapsWorkOrder.Id);

    // Through a point of the road, at 35 to 145 degrees with it, past it or up to it.
    private static RoadPlan CrossingOf(Random random)
    {
        var at = new Mm2(random.Next(26_000, 38_001), AcrossZ);
        var angle = random.Next(35, 146) * Math.PI / 180;
        Mm2 Away(double metres) => new(
            at.X + (int)Math.Round(metres * 1_000 * Math.Cos(angle)), at.Z + (int)Math.Round(metres * 1_000 * Math.Sin(angle)));

        return Along(Away(-16), random.Next(3) == 0 ? at : Away(16), random.Next(1_500, 4_001));
    }

    private static RoadPlan Along(Mm2 start, Mm2 end, int width = Width) =>
        new([new RoadPlanSection(new Stroke([new(start), new(end)], [default(Primitive)]), width)]);

    private static RoadPlan Graded(Mm2 start, Mm2 end, int height) => Sloped(start, end, height, height);

    private static RoadPlan Sloped(Mm2 start, Mm2 end, int from, int to) =>
        new([new RoadPlanSection(
            new Stroke([new(start, default, from), new(end, default, to)], [default(Primitive)]), Width,
            ProfileMode: RoadProfileMode.FixedGrade)]);

    /// <summary>A mounted game whose commands are applied at once, between two of its steps.</summary>
    private sealed class Game
    {
        public const int Side = 32;

        private readonly Func<int, int, int> _lift;
        private readonly GameSession _session;
        private readonly CommandQueue _queue;
        private readonly MoveNodeHandler _move;
        private long _sent;

        public Game(Func<int, int, int> lift)
            : this(lift, GameSession.Build(SessionFixture.RequestOverRelief(lift)))
        {
        }

        private Game(Func<int, int, int> lift, GameSession session)
        {
            (_lift, _session) = (lift, session);
            var types = new CommandTypeRegistry();
            BuildRoads.Register(types);
            EditRoads.Register(types);
            _queue = new CommandQueue(types, new EmitterTable([], []));
            _queue.RegisterHandler(new BuildRoadHandler(Network, Port, session.Terrain, Rules));
            _move = new MoveNodeHandler(Network, Port, session.Terrain, Rules);
            _queue.RegisterHandler(_move);
        }

        public RoadNetwork Network => _session.Roads.Network;

        public WorkOrders Orders => _session.Terraforming.Orders;

        public IEnumerable<RoadSection> Live => Network.SectionIds.Select(Network.Section)
            .Where(section => !RoadSectionTransitions.IsFinal(section.Condition.State));

        private IRoadWorkOrders Port => _session.Terraforming.RoadWorkOrders;

        private RoadPlanRules Rules => _session.Roads.Rules;

        public static Mm2 CentreOf(CellIndex cell) => new(
            (cell.Value % Side * GridResolve.CellSizeMm) + (GridResolve.CellSizeMm / 2),
            (cell.Value / Side * GridResolve.CellSizeMm) + (GridResolve.CellSizeMm / 2));

        /// <summary>The only section of a road built where nothing was.</summary>
        public RoadSectionId Lay(RoadPlan plan)
        {
            var outcome = MustBuild(plan);

            return Assert.Single(Network.SectionsOf(new RoadId(outcome.ResultValue)).ToArray());
        }

        public CommandOutcome MustBuild(RoadPlan plan)
        {
            var reasons = Preview(plan).Parts.SelectMany(part => part.Reasons)
                .Select(reason => $"{reason.Code}({string.Join(",", reason.Parameters)})");
            var outcome = Build(plan);
            Assert.True(outcome.Applied, $"rejected: {outcome.Reason.Id} {string.Join(" ", reasons)}");

            return outcome;
        }

        public PlanEvaluation Preview(RoadPlan plan) => Preview(plan, new RoadStateReaders(Network, _session.Terrain, Port));

        public PlanEvaluation PreviewOverACapture(RoadPlan plan) => Preview(plan, _session.RoadPlanning.ReadersOf(Capture()));

        public CommandOutcome Build(RoadPlan plan) => Send(plan, Preview(plan).Fingerprint());

        public CommandOutcome Send(RoadPlan plan, PlanFingerprint seen) =>
            Send(BuildRoads.CommandOf(plan, [.. plan.Sections.Select(_ => RoadPlanMode.Straight)], seen));

        public CommandOutcome Move(RoadNodeId node, Mm2 to) =>
            Send(new MoveNodeCommand(node, to, _move.Preview(node, to).Fingerprint()));

        public void AssertRejected(RoadPlan plan, ReasonCode reason, RoadSectionId unfinished)
        {
            var before = Hash();

            var evaluation = Preview(plan);
            var outcome = Build(plan);

            Assert.Contains(
                evaluation.Parts.SelectMany(part => part.Reasons),
                cause => cause.Code == RoadPlanReasons.UnfinishedRoad && cause.Parameters[0] == unfinished.Value);
            Assert.False(outcome.Applied);
            Assert.Equal(reason, outcome.Reason);
            Assert.Equal(before, Hash());
        }

        public RoadSectionSurface Surface(RoadPlan plan) => Assert.Single(
            new RoadPlanEvaluator(Rules).SurfacesOf(plan, new RoadStateReaders(Network, _session.Terrain, Port)));

        public RoadSectionState StateOf(RoadSectionId id) => Network.Section(id).Condition.State;

        /// <summary>What is left of the road of a split section, by ascending id.</summary>
        public List<RoadSection> PartsOf(RoadSectionId split) =>
            [.. Live.Where(section => section.Road == Network.Section(split).Road)];

        public int HeightAtStart(RoadSectionId id) => Network.Node(Network.Section(id).Start).HeightTenthMm;

        public int HeightAtEnd(RoadSectionId id) => Network.Node(Network.Section(id).End).HeightTenthMm;

        public int LevelOf(CellIndex cell) => _session.Terrain.Surface(cell).Units;

        public WorkOrderState OrderStateOf(WorkOrderId order)
        {
            Assert.True(Orders.TryGetState(order, out var state));
            return state;
        }

        public Segment[] SegmentsOf(WorkOrderId order) => [.. Orders.Segments.Of(order).ToArray().Select(id =>
        {
            Assert.True(Orders.Segments.TryGet(id, out var segment));
            return segment;
        })];

        public TargetCell[] TargetsOf(IEnumerable<WorkOrderId> orders) => [.. orders.SelectMany(order =>
        {
            Assert.True(Port.TryGetFootprint(order, out var footprint));
            return footprint.TargetLevels.ToArray();
        }).OrderBy(target => target.Cell.Value)];

        public void Run(int steps) => SessionFixture.Run(_session, steps);

        public ulong Hash() => _session.World.ComputeHash().Total;

        public Game SavedAndLoaded()
        {
            var load = SessionLoad.Load(
                new MemoryStream(SessionContinuityTests.SaveFile(_session)),
                _ => SessionFixture.RequestOverRelief(_lift),
                new ContentAliasTable([]));
            Assert.True(load.Result.Status == LoadStatus.Loaded, $"{load.Result}");

            return new(_lift, load.Session!);
        }

        private PlanEvaluation Preview(RoadPlan plan, IWorldReaders readers)
        {
            var evaluation = new PlanEvaluation();
            new RoadPlanEvaluator(Rules).Evaluate(plan, readers, evaluation);

            return evaluation;
        }

        private CommandOutcome Send<T>(T command)
            where T : struct, ICommand<RoadNetwork>
        {
            var ticket = new CommandTicket(CommandOrigin.Player, new EmitterId(0), ++_sent);
            _queue.Enqueue(ticket, command);
            _queue.ApplyPending(_sent);

            Assert.True(_queue.Outcomes.TryGet(ticket, out var outcome));
            return outcome;
        }

        // The whole map with what the last step published of the roads and the orders.
        private WorldCapture Capture()
        {
            PublishedRoadNetwork? roads = null;
            PublishedEarthworks? earthworks = null;
            while (_session.View.TryTakeNext(out var publication))
            {
                roads = Last(publication.Shared<PublishedRoadNetwork>(), roads);
                earthworks = Last(publication.Shared<PublishedEarthworks>(), earthworks);
                _session.View.Release(publication);
            }

            Assert.NotNull(roads);
            Assert.NotNull(earthworks);
            var shape = _session.Terrain.Shape;
            var chunks = Enumerable.Range(0, shape.ChunkCount).Select(chunk => ChunkOf(_session.Terrain, new(chunk)));

            return new(1, shape, [.. chunks], new CapturedObjects(roads, earthworks));
        }

        private static T? Last<T>(ReadOnlySpan<T> published, T? before)
            where T : class => published.Length == 0 ? before : published[^1];

        private static CapturedChunk ChunkOf(TerrainGrid terrain, TerrainChunk chunk)
        {
            var (shape, side) = (terrain.Shape, terrain.Shape.ChunkSideCells);
            var first = (chunk.Value / shape.ChunksX * side * shape.WidthCells) + (chunk.Value % shape.ChunksX * side);
            CellIndex[] cells = [.. Enumerable.Range(0, ChunkDeltaSet.ValuesPerChunk)
                .Select(slot => new CellIndex(first + (slot / side * shape.WidthCells) + (slot % side)))];

            return new CapturedChunk(
                chunk,
                new ChunkGroundLayers(
                    [.. cells.Select(cell => terrain.Surface(cell).Units)],
                    [.. cells.Select(cell => (byte)terrain.Occupancy(cell))],
                    [.. cells.Select(cell => terrain.IsColumnLocked(cell) ? (byte)1 : (byte)0)]),
                new ChunkColumnLayers(
                    [.. cells.Select(cell => terrain.Column(cell).TopLayerSubstrate)],
                    [.. cells.Select(cell => terrain.Column(cell).TopLayerThickness)],
                    [.. cells.Select(cell => terrain.Column(cell).BottomSubstrate)],
                    [.. cells.Select(cell => terrain.Column(cell).BottomTop.Units)],
                    new ushort[cells.Length],
                    []));
        }
    }
}
