using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using TheGrass.Presentation.Tests.View;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Tests.Preview;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using static TheGrass.Presentation.Tests.View.ViewFakes;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>A terrain tool over published flat ground at 100 m, with a fake terraforming reader.</summary>
internal sealed class TerrainHarness
{
    public const int Metre = 10_000; // units of Elevation
    public const int Ground = 100 * Metre;
    public const int ChunkSide = 16;
    private const int Cells = ChunkSide * ChunkSide;
    private const int AllChunks = 16;
    private const int Margin = 1;
    private const int FillDepths = 2;

    public static readonly GridShape Shape = new(4 * ChunkSide, 4 * ChunkSide, ChunkSide);

    public static readonly ImmutableArray<int> AllChunksRegion = [.. Enumerable.Range(0, AllChunks)];

    private readonly PublisherRegistry _registry = new();
    private long _step;

    private DeferredExecutor? _held;

    // With no batter reach by default, so that the region of a small map says which chunks the band itself takes.
    public TerrainHarness(
        bool holdTheView = false, double batterReachM = 0, int pointSpacingMm = 1000, bool fill = false,
        bool wall = false)
    {
        Plan = new ToolPlan(pointSpacingMm);
        _registry.Register(new FakePublisher(PublishTheWorld));
        _registry.Register(new RoadNetworkPublisher(new RoadNetwork(4, 4, ChunkSide * GridResolve.CellSizeMm)));
        _registry.Register(new EarthworksPublisher(
            Works,
            new Stockpiles(new ResourceSites(new NoAudit()), new NoClosures(), Parameters, 0),
            () => []));

        Selector = new ToolSelector(new ToolPlan(1000), Plan, RoadToolInputTests.Profiles());
        Selector.Select(ToolKind.Terrain);
        ChooseSubTool(SubTool.Excavate);
        Trench = new TrenchOptions(Plan, TrenchOptionsTests.Limits);
        Orders = new OrderTracker(Inbox);
        Evaluator = new TerraformingPlanEvaluator(new SubstrateCatalogue([], []));

        var asked = 0;
        var world = new TerrainToolWorld(Evaluator, capture => new Readers(this, capture), Shape, batterReachM)
        {
            // The controller asks first for the executor of the view and then for that of the revalidation.
            NewExecutor = () =>
            {
                var executor = new DeferredExecutor(held: holdTheView && asked++ == 0);
                _held ??= executor;
                return executor;
            },
        };
        var options = Selector.Options(ToolKind.Terrain);
        Fill = fill
            ? new FillOptions(Plan, FillLimits, _ => Level / (double)Elevation.UnitsPerMetre, () => options.SubTool)
            : null;
        Wall = wall ? new WallOptions(Plan, WallOptionsTests.Limits, () => options.SubTool) : null;
        var tool = new TerrainTool(Plan, Trench, options) { Fill = Fill, Wall = Wall };
        Controller = new TerrainPlanController(tool, Capture, Orders, world);
    }

    public static FillLimits FillLimits { get; } = new(HeightStepM: 0.01, MinAreaM2: 16, MinWidthM: 4);

    /// <summary>Null unless the harness was asked to mount the fill.</summary>
    public FillOptions? Fill { get; }

    /// <summary>Null unless the harness was asked to mount the wall.</summary>
    public WallOptions? Wall { get; }

    public CaptureBuilder Capture { get; } = new(Shape, Margin, FillDepths);

    /// <summary>The work orders of the owner, as they are published.</summary>
    public WorkOrders Works { get; } = new();

    public ToolPlan Plan { get; }

    public ToolSelector Selector { get; }

    public TrenchOptions Trench { get; }

    public TerraformingPlanEvaluator Evaluator { get; }

    public FakeInbox Inbox { get; } = new();

    public OrderTracker Orders { get; }

    public TerrainPlanController Controller { get; }

    public ISimulationView View => _registry.View;

    /// <summary>What the owner answers about any area.</summary>
    public WorkOrderEvaluation Order { get; set; } = Answer(ReasonCode.None);

    public bool Broken { get; set; }

    /// <summary>Cells two metres lower than the rest: a trench leaves them out and warns.</summary>
    public HashSet<(int X, int Z)> Hollow { get; } = [];

    /// <summary>Cells half a metre over the rest.</summary>
    public HashSet<(int X, int Z)> Raised { get; } = [];

    /// <summary>The level of the rest of the ground.</summary>
    public int Level { get; set; } = Ground;

    public List<CommandOutcome> Outcomes { get; } = [];

    /// <summary>The readers of the latest capture handed to a query.</summary>
    public IWorldReaders? LastReaders { get; private set; }

    /// <summary>The occupancy of every cell; a terrain plan is answered by its fake reader and never reads it.</summary>
    public byte Occupancy { get; set; } = (byte)CellOccupancy.NoBuilding;

    /// <summary>Publishes one thing more with every step.</summary>
    public void Register(IStatePublisher publisher) => _registry.Register(publisher);

    public static WorkOrderEvaluation Answer(ReasonCode reason) => new(reason, [], [], []);

    // With holdTheView: the query of the view answers now.
    public void FinishTheHeldQuery() => _held!.Finish();

    // The selector does not offer the wall until the game mounts it, so it is chosen as the selector would.
    public void ChooseSubTool(SubTool subTool)
    {
        if (subTool == SubTool.Wall)
        {
            Plan.FinishStroke();
            Selector.Options(ToolKind.Terrain).SubTool = subTool;
            return;
        }

        Assert.True(Selector.SelectSubTool(subTool == SubTool.Excavate ? 2 : 3));
    }

    /// <summary>The command a wall over that line would give over the capture last asked about.</summary>
    public ConfirmWorkOrderCommand CommandOfWall(WallOptions wall, ImmutableArray<Mm2> points)
    {
        var plan = new TerraformingPlan(
            TerraformingAction.FreeWall,
            TerraformingForm.Line,
            [new TerraformingStroke(points, GridResolve.CellSizeMm, 0)],
            wall.Material,
            wall.Height);
        var evaluation = new PlanEvaluation();
        Evaluator.Evaluate(plan, LastReaders!, evaluation);
        return Evaluator.CommandOf(plan, LastReaders!, evaluation.OrderFingerprint);
    }

    // A trench along the middle of the row of cells 20, in chunk five.
    public void Draw(double fromX = 40, double z = 41)
    {
        Plan.PlacePoint(fromX, z);
        Plan.PlacePoint(fromX + 10, z);
        Plan.FinishStroke();
    }

    // A square of 10 m; with `raise` steps of a centimetre over the level it starts with.
    public void DrawArea(double fromX = 40, double z = 41, int raise = 1, bool finish = true)
    {
        Plan.PlacePoint(fromX, z);
        Plan.PlacePoint(fromX + 10, z);
        Plan.PlacePoint(fromX + 10, z + 10);
        Plan.PlacePoint(fromX, z + 10);
        for (var step = 0; step < raise; step++)
        {
            Fill!.Raise();
        }

        if (finish)
        {
            Plan.FinishStroke();
        }
    }

    public void Publish()
    {
        _registry.View.SetInterest(new ViewInterest([], false) { ToolRegionChunks = AllChunksRegion });
        _registry.Publish(ContextOf(++_step));
        var publication = Take(_registry.View);
        Capture.Apply(publication);
        Controller.ReadOrders(publication);
        Controller.PublicationApplied(AllChunksRegion);
        _registry.View.Release(publication);
    }

    public void PublishStep() => _registry.Publish(ContextOf(++_step));

    public void PublishFull()
    {
        _registry.Publish(ContextOf(++_step));
        Assert.True(_registry.PublishBetweenSteps());
    }

    /// <summary>The command the plan would give over the capture last asked about.</summary>
    public ConfirmWorkOrderCommand CommandOf(params ImmutableArray<Mm2>[] strokes)
    {
        var plan = new TerraformingPlan(
            TerraformingAction.Excavate,
            TerraformingForm.Line,
            [.. strokes.Select(points => new TerraformingStroke(points, Trench.WidthMm, Trench.Depth))]);
        var evaluation = new PlanEvaluation();
        Evaluator.Evaluate(plan, LastReaders!, evaluation);
        return Evaluator.CommandOf(plan, LastReaders!, evaluation.OrderFingerprint);
    }

    /// <summary>The command a fill of those areas would give over the capture last asked about.</summary>
    public ConfirmWorkOrderCommand CommandOfAreas(params (ImmutableArray<Mm2> Points, int Level)[] areas)
    {
        var plan = new TerraformingPlan(
            TerraformingAction.Fill,
            TerraformingForm.Area,
            [.. areas.Select(area => new TerraformingStroke(area.Points, 0, area.Level))]);
        var evaluation = new PlanEvaluation();
        Evaluator.Evaluate(plan, LastReaders!, evaluation);
        return Evaluator.CommandOf(plan, LastReaders!, evaluation.OrderFingerprint);
    }

    public static ImmutableArray<Mm2> Square(int fromXMm = 40_000, int zMm = 41_000) =>
    [
        new Mm2(fromXMm, zMm),
        new Mm2(fromXMm + 10_000, zMm),
        new Mm2(fromXMm + 10_000, zMm + 10_000),
        new Mm2(fromXMm, zMm + 10_000),
    ];

    public static ImmutableArray<Mm2> Stroke(int fromXMm = 40_000, int zMm = 41_000) =>
        [new Mm2(fromXMm, zMm), new Mm2(fromXMm + 10_000, zMm)];

    private void PublishTheWorld(in PublishContext context, PublicationWriter writer)
    {
        foreach (var outcome in Outcomes)
        {
            writer.AddEvent(in outcome);
        }

        Outcomes.Clear();
        for (var chunk = 0; chunk < AllChunks; chunk++)
        {
            writer.AddChunk<int>(TerrainViewLayers.Relief, chunk, _step, ReliefOf(chunk));
        }

        foreach (var chunk in context.ToolRegionChunks.IsDefault ? [] : context.ToolRegionChunks)
        {
            writer.AddRegionChunk<byte>(TerrainViewLayers.Occupancy, chunk, _step, Filled(Occupancy));
            writer.AddRegionChunk<byte>(TerrainViewLayers.ColumnLock, chunk, _step, Filled<byte>(0));
            writer.AddRegionChunk<byte>(TerrainViewLayers.ColumnTopSubstrate, chunk, _step, Filled<byte>(1));
            writer.AddRegionChunk<int>(TerrainViewLayers.ColumnTopThickness, chunk, _step, Filled(7));
            writer.AddRegionChunk<byte>(TerrainViewLayers.ColumnBottomSubstrate, chunk, _step, Filled<byte>(2));
            writer.AddRegionChunk<int>(TerrainViewLayers.ColumnBottomTop, chunk, _step, Filled(50));
            writer.AddRegionChunk<ushort>(TerrainViewLayers.ColumnFillCount, chunk, _step, Filled<ushort>(0));
        }
    }

    private int[] ReliefOf(int chunk)
    {
        var (x0, z0) = (chunk % Shape.ChunksX * ChunkSide, chunk / Shape.ChunksX * ChunkSide);
        return [.. Enumerable.Range(0, Cells).Select(i =>
            Hollow.Contains((x0 + (i % ChunkSide), z0 + (i / ChunkSide))) ? Level - (2 * Metre)
            : Raised.Contains((x0 + (i % ChunkSide), z0 + (i / ChunkSide))) ? Level + (Metre / 2) : Level)];
    }

    private static T[] Filled<T>(T value) => Enumerable.Repeat(value, Cells).ToArray();

    private static TerraformingParameters Parameters => new()
    {
        SegmentSizeM = 4,
        TopLayerThicknessM = 1,
        ExcavationWorkPerM3H = new(2, 1),
        FillWorkPerM3H = new(1, 1),
        OutcropRockWorkFactor = new(6, 1),
        MassiveRockWorkFactor = new(12, 1),
        RockWorkIncreasePerM = new(1, 10),
        WallMaterials = [],
        MaxBatterWidthM = 50,
        StockpileCapacity = new(2_000_000_000),
        StockpilePreparation = new(28_800_000),
        UnderwaterMinDepthM = 0.05,
        UnderwaterHysteresisM = 0.02,
        PlantRemoval = new(3_600_000),
        ColumnFillsDepthMax = 8,
        ToolRegionMarginChunks = Margin,
    };

    private sealed class Readers(TerrainHarness harness, WorldCapture capture) : IWorldReaders
    {
        private readonly ITerrainReader _terrain = new CaptureReaders(capture).Terrain;

        public IRoadNetworkReader Roads => throw new NotSupportedException();

        public ITerrainReader Terrain
        {
            get
            {
                harness.LastReaders = this;
                return _terrain;
            }
        }

        public ITerraformingReader Terraforming => harness.Broken
            ? throw new InvalidOperationException("Broken reader.")
            : new FakeTerraformingReader(harness.Order);
    }

    // Inline, or held until the test finishes it, to see a plan that is still being calculated.
    private sealed class DeferredExecutor(bool held) : IPreviewExecutor
    {
        private readonly InlinePreviewExecutor _inline = new();
        private Func<PreviewResult>? _waiting;

        public void Start(Func<PreviewResult> job)
        {
            if (held)
            {
                _waiting = job;
            }
            else
            {
                _inline.Start(job);
            }
        }

        public void Finish() => _inline.Start(_waiting!);

        public bool TryTake([NotNullWhen(true)] out PreviewResult? result) => _inline.TryTake(out result);
    }

    internal sealed class FakeInbox : IPlayerCommandInbox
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

        /// <summary>Whether an order can still be taken back, as while the game has not stepped.</summary>
        public bool Withdrawable { get; set; }

        public bool TryWithdraw(CommandTicket ticket) => Withdrawable;
    }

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
