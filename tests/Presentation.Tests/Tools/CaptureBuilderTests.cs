using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Presentation.Tests.View;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using static TheGrass.Presentation.Tests.View.ViewFakes;

namespace TheGrass.Presentation.Tests.Tools;

// The capture is mounted from the replica of what was published, never from the state (ADR-0016 D7).
public class CaptureBuilderTests
{
    private const int ChunkSide = 16;
    private const int Cells = ChunkSide * ChunkSide;
    private const int ReliefOfChunk = 100;
    private const int TopThickness = 7;
    private const int FillSlot = 5;
    private const int Margin = 1;
    private const int FillDepths = 2;
    private const int Plan = 5;

    private static readonly GridShape Shape = new(4 * ChunkSide, 4 * ChunkSide, ChunkSide);
    private static readonly int[] AroundThePlan = [0, 1, 2, 4, 5, 6, 8, 9, 10];

    private readonly PublisherRegistry _registry = new();
    private readonly CaptureBuilder _builder = new(Shape, Margin, FillDepths);
    private readonly HashSet<int> _region = [];
    private readonly Dictionary<int, long> _regionVersion = [];
    private readonly Dictionary<LayerId, long> _layerVersion = [];
    private long _step;
    private ushort _fillsAtTheSlot = 1;
    private int _publisherCap = int.MaxValue;

    public CaptureBuilderTests()
    {
        _registry.Register(new FakePublisher(PublishTheWorld));
        _registry.Register(new RoadNetworkPublisher(new RoadNetwork(4, 4, ChunkSide * GridResolve.CellSizeMm)));
        _registry.Register(new EarthworksPublisher(new WorkOrders(), NewStockpiles(), () => []));
    }

    // Story obras-hidraulicas 014: a new ditch changes what a plan reads, so it changes the capture and its signature.
    [Fact]
    public void Build_WithDitchesPublished_CarriesThem_AndANewSetChangesTheSignature()
    {
        var ditches = new PublishedDitches([]);
        _registry.Register(new DitchesPublished(() => ditches));
        _builder.Declare([Plan], ViewInterest.None);
        PublishAndApply(7, AroundThePlan);
        var before = _builder.Signature([Plan]);

        var capture = _builder.Build([Plan]).Capture;

        Assert.Same(ditches, capture!.Ditches);
        Assert.Same(ditches, before.Ditches);
        ditches = new PublishedDitches([]);
        PublishAndApply(8, []);
        Assert.NotEqual(before, _builder.Signature([Plan]));
    }

    // Story obras-hidraulicas 041: the ground meant for water comes from the seed, so it is worked out once.
    [Fact]
    public void Build_AfterTenMovesOfTheCursor_AsksForTheWaterOnce()
    {
        var asked = 0;
        var builder = new CaptureBuilder(Shape, Margin, FillDepths)
        {
            Water = () =>
            {
                asked++;
                return new InitialStaticWater
                {
                    Channel = [new CellIndex(1)],
                    Wadis = [new CellIndex(2)],
                    Meanders = [new CellIndex(3)],
                    Pond = [new CellIndex(4)],
                };
            },
        };
        builder.Declare([Plan], ViewInterest.None);
        _region.UnionWith(AroundThePlan);
        _registry.View.SetInterest(new ViewInterest([], false) { ToolRegionChunks = builder.Region });
        _registry.Publish(ContextOf(7));
        builder.Apply(Take(_registry.View));

        var captures = Enumerable.Range(0, 10).Select(_ => builder.Build([Plan]).Capture!).ToList();

        Assert.Equal(1, asked);
        Assert.All(captures, capture => Assert.Equal(
            [1, 2, 3, 4], capture.Water.Select(cell => cell.Value).Order()));
    }

    [Fact]
    public void Declare_ThePlanChunks_AddsTheMarginAndKeepsTheRestOfTheInterest()
    {
        var valley = new ViewInterest([new LayerId(9)], NeedsFullSnapshot: true);

        var declared = _builder.Declare([Plan], valley);

        Assert.Equal(AroundThePlan, declared.ToolRegionChunks);
        Assert.Equal(valley.ActiveLayers, declared.ActiveLayers);
        Assert.True(declared.NeedsFullSnapshot);
        Assert.Equal(AroundThePlan, _builder.Region);
    }

    // CA-H032-1
    [Fact]
    public void Declare_TheSameRegionAgain_GivesBackTheInterestItReceived_AndAnotherRegionANewOne()
    {
        var first = _builder.Declare([Plan], ViewInterest.None);

        var again = _builder.Declare([Plan], first);
        var other = _builder.Declare([3], again);

        Assert.Same(first, again);
        Assert.NotSame(again, other);
        Assert.Equal([2, 3, 6, 7], other.ToolRegionChunks);
    }

    // CA-H032-2: the host may declare every frame; a paused game must not publish again for it.
    [Fact]
    public void Declare_EveryFrameWithThePlanStill_PublishesBetweenStepsOnlyTheFirstTime()
    {
        _step = 10;
        _registry.Publish(ContextOf(10));
        ApplyView();
        var interest = ViewInterest.None;
        var published = new List<bool>();

        for (var frame = 0; frame < 4; frame++)
        {
            interest = _builder.Declare([Plan], interest);
            _registry.View.SetInterest(interest);
            published.Add(_registry.PublishBetweenSteps());
            ApplyView();
        }

        Assert.Equal([true, false, false, false], published);
    }

    // CA-H032-5: the cost is measured in bytes, not in milliseconds.
    [Fact]
    public void Declare_TheSameStrokeAgain_ReservesNoMemory()
    {
        int[] plan = [Plan];
        var interest = _builder.Declare(plan, ViewInterest.None);
        interest = _builder.Declare(plan, interest);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 100; frame++)
        {
            interest = _builder.Declare(plan, interest);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    // CA-H032-3
    [Fact]
    public void Signature_ChangesWhenAChunkArrivesOrIsEdited_AndNotWhenNothingChanged()
    {
        _builder.Declare([Plan], ViewInterest.None);
        PublishAndApply(7, AroundThePlan.Where(chunk => chunk != 6));
        var withoutChunkSix = _builder.Signature([Plan]);

        PublishAndApply(8, [6]);
        var arrived = _builder.Signature([Plan]);
        PublishAndApply(9, []);
        var nothingNew = _builder.Signature([Plan]);
        PublishAndApply(10, [Plan]);
        var edited = _builder.Signature([Plan]);

        Assert.NotEqual(withoutChunkSix, arrived);
        Assert.Equal(arrived, nothingNew);
        Assert.NotEqual(nothingNew, edited);
    }

    [Fact]
    public void Declare_AtTheEdgeOfTheMap_DoesNotGoOutsideIt()
    {
        var declared = _builder.Declare([3], ViewInterest.None);

        Assert.Equal([2, 3, 6, 7], declared.ToolRegionChunks);
    }

    [Fact]
    public void Close_WithNoToolOpen_LeavesTheRegionEmpty()
    {
        _builder.Declare([Plan], ViewInterest.None);

        var closed = _builder.Close(new ViewInterest([], false));

        Assert.Empty(closed.ToolRegionChunks);
        Assert.Empty(_builder.Region);
    }

    [Fact]
    public void Build_WithEverythingArrived_HoldsTheChunksOfTheRegionTheStepAndTheObjectsByReference()
    {
        _builder.Declare([Plan], ViewInterest.None);
        var published = PublishAndApply(7, AroundThePlan);

        var outcome = _builder.Build([Plan]);

        Assert.Null(outcome.Error);
        var capture = outcome.Capture!;
        Assert.Equal(7, capture.Step);
        Assert.Equal(AroundThePlan, capture.Chunks.Select(chunk => chunk.Chunk.Value));
        Assert.Same(published.Roads, capture.Roads);
        Assert.Same(published.Earthworks, capture.Earthworks);
        var chunk = capture.Chunk(new TerrainChunk(Plan));
        Assert.Equal(ReliefOfChunk + Plan, chunk.Surface(0).Units);
        Assert.Equal(TopThickness, chunk.Column(0, new CellIndex(0)).TopLayerThickness);
        Assert.Equal(1, chunk.Column(FillSlot, new CellIndex(0)).FillCount);
        Assert.Equal((CellOccupancy)2, chunk.Occupancy(0));
        Assert.True(chunk.IsColumnLocked(0));
        Assert.False(chunk.IsColumnLocked(1));
    }

    [Fact]
    public void Build_AChunkThePlanNeedsThatHasNotArrived_IsAQueryErrorAndNoCapture()
    {
        _builder.Declare([Plan], ViewInterest.None);
        PublishAndApply(7, AroundThePlan.Where(chunk => chunk != 6));

        var outcome = _builder.Build([Plan]);

        Assert.Null(outcome.Capture);
        Assert.Contains("6", outcome.Error, StringComparison.Ordinal);
    }

    // CA-H031-3
    [Fact]
    public void Build_AColumnDeeperThanTheReplica_IsAQueryErrorNamingTheChunk_AndNeverThrows()
    {
        _fillsAtTheSlot = FillDepths + 1;
        _builder.Declare([Plan], ViewInterest.None);
        PublishAndApply(7, AroundThePlan);

        var outcome = _builder.Build([Plan]);

        Assert.Null(outcome.Capture);
        Assert.Contains("deeper than 2 fills", outcome.Error, StringComparison.Ordinal);
        Assert.Contains("0, 1, 2, 4, 5, 6, 8, 9, 10", outcome.Error, StringComparison.Ordinal);
    }

    // CA-H031-3: a column exactly at the cap is still captured.
    [Fact]
    public void Build_AColumnAsDeepAsTheReplica_IsCaptured()
    {
        _fillsAtTheSlot = FillDepths;
        _builder.Declare([Plan], ViewInterest.None);
        PublishAndApply(7, AroundThePlan);

        var outcome = _builder.Build([Plan]);

        Assert.Null(outcome.Error);
        Assert.Equal(
            FillDepths, outcome.Capture!.Chunk(new TerrainChunk(Plan)).Column(FillSlot, new CellIndex(0)).FillCount);
    }

    // CA-H035-1: a replica deeper than the publisher must not evaluate layers the publisher never sent.
    [Fact]
    public void Build_AColumnAboveTheCapOfThePublisher_IsTooDeepEvenIfTheReplicaHasRoomForIt()
    {
        var deeperReplica = new CaptureBuilder(Shape, Margin, FillDepths + 2);
        _publisherCap = FillDepths;
        _fillsAtTheSlot = FillDepths + 1;
        deeperReplica.Declare([Plan], ViewInterest.None);
        _region.UnionWith(AroundThePlan);
        _registry.View.SetInterest(new ViewInterest([], false) { ToolRegionChunks = deeperReplica.Region });
        _registry.Publish(ContextOf(7));
        var publication = Take(_registry.View);
        deeperReplica.Apply(publication);
        _registry.View.Release(publication);

        var outcome = deeperReplica.Build([Plan]);

        Assert.Null(outcome.Capture);
        Assert.Contains("deeper than", outcome.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_BeforeTheRoadsAndTheEarthworksHaveArrived_IsAQueryErrorAndNoCapture()
    {
        _builder.Declare([Plan], ViewInterest.None);

        var outcome = _builder.Build([Plan]);

        Assert.Null(outcome.Capture);
        Assert.NotNull(outcome.Error);
    }

    [Fact]
    public void Build_AfterOnlyOneChunkChanged_ReusesTheOthersAndCopiesThatOne()
    {
        _builder.Declare([Plan], ViewInterest.None);
        PublishAndApply(7, AroundThePlan);
        var before = _builder.Build([Plan]).Capture!;

        PublishAndApply(8, [Plan]);
        var after = _builder.Build([Plan]).Capture!;

        Assert.Equal(8, after.Step);
        Assert.Same(before.Chunk(new TerrainChunk(4)), after.Chunk(new TerrainChunk(4)));
        Assert.NotSame(before.Chunk(new TerrainChunk(Plan)), after.Chunk(new TerrainChunk(Plan)));
    }

    [Fact]
    public void Build_TheRegionClosedAndReopenedBeforeTheNextPublication_StillHasTheColumnOfTheChunk()
    {
        _builder.Declare([3], ViewInterest.None);
        PublishAndApply(7, [2, 3, 6, 7]);

        _builder.Declare([], ViewInterest.None);
        _builder.Declare([3], ViewInterest.None);
        var outcome = _builder.Build([3]);

        Assert.Null(outcome.Error);
        var chunk = outcome.Capture!.Chunk(new TerrainChunk(3));
        Assert.Equal(TopThickness, chunk.Column(0, new CellIndex(0)).TopLayerThickness);
        Assert.Equal((CellOccupancy)2, chunk.Occupancy(0));
        Assert.True(chunk.IsColumnLocked(0));
    }

    [Fact]
    public void Build_ARegionPublishedWithoutTheChunk_ForgetsItAndGetsItAgainWithNewData()
    {
        DeclareAndPublish(7, [3], [2, 3, 6, 7]);
        DeclareAndPublish(8, [], []);

        var forgotten = _builder.Build([3]);

        Assert.Null(forgotten.Capture);
        Assert.Contains("have not arrived", forgotten.Error, StringComparison.Ordinal);

        DeclareAndPublish(9, [3], [2, 3, 6, 7]);
        var again = _builder.Build([3]);

        Assert.Null(again.Error);
        Assert.Equal(9, again.Capture!.Step);
    }

    [Fact]
    public void Build_TheRegionClosedAndReopenedBeforeTheNextPublication_KeepsTheChunkWhenThePublicationCarriesIt()
    {
        DeclareAndPublish(7, [3], [2, 3, 6, 7]);
        _builder.Declare([], ViewInterest.None);
        DeclareAndPublish(8, [3], []);

        var outcome = _builder.Build([3]);

        Assert.Null(outcome.Error);
    }

    [Fact]
    public void Build_AChunkClosedAndEditedMeanwhile_NeverGivesTheOldColumn()
    {
        DeclareAndPublish(7, [3], [2, 3, 6, 7]);
        DeclareAndPublish(8, [], []);
        _builder.Declare([3], ViewInterest.None);
        _registry.View.SetInterest(new ViewInterest([], false) { ToolRegionChunks = _builder.Region });
        _step = 9;
        _region.Clear();
        _registry.Publish(ContextOf(9));
        var publication = Take(_registry.View);
        _builder.Apply(publication);
        _registry.View.Release(publication);

        var outcome = _builder.Build([3]);

        Assert.Null(outcome.Capture);
        Assert.Contains("have not arrived", outcome.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_RegionChunksWithAVersionAtOrBeforeTheSnapshotOrigin_HaveArrived()
    {
        const int NeverEdited = 5;
        const int EditedBeforeTheOrigin = 6;
        var declared = _builder.Declare([Plan], ViewInterest.None) with { NeedsFullSnapshot = true };
        _region.UnionWith(AroundThePlan);
        _step = 10;
        _registry.StandAt(ContextOf(10));
        _registry.View.SetInterest(declared);
        Assert.True(_registry.PublishBetweenSteps());
        ApplyView();
        _regionVersion[NeverEdited] = 0;
        _regionVersion[EditedBeforeTheOrigin] = 5;

        PublishAndApply(12, AroundThePlan);
        var outcome = _builder.Build([Plan]);

        Assert.Null(outcome.Error);
        Assert.NotNull(outcome.Capture);
    }

    [Fact]
    public void Build_PausedWithTheRegionPublishedInTheSameCallAsTheSnapshot_HasTheRegion()
    {
        var declared = _builder.Declare([Plan], ViewInterest.None) with { NeedsFullSnapshot = true };
        _region.UnionWith(AroundThePlan);
        _step = 10;
        _registry.Publish(ContextOf(10));
        _registry.View.SetInterest(declared);
        Assert.True(_registry.PublishBetweenSteps());
        ApplyView();

        var outcome = _builder.Build([Plan]);

        Assert.Null(outcome.Error);
        Assert.NotNull(outcome.Capture);
    }

    // CA-H035-3: with no tool open nothing is held and nothing is reserved per publication.
    [Fact]
    public void Apply_WithNoToolOpen_ReservesNoMemory()
    {
        _registry.Publish(ContextOf(7));
        var publication = Take(_registry.View);
        _builder.Apply(publication);
        _builder.Apply(publication);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var call = 0; call < 100; call++)
        {
            _builder.Apply(publication);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        _registry.View.Release(publication);
    }

    // CA-H035-4: each layer of a chunk is copied once, not once to read it and again to own it.
    [Fact]
    public void Build_CopiesEachLayerOfTheChunksOnce()
    {
        _builder.Declare([Plan], ViewInterest.None);
        PublishAndApply(7, AroundThePlan);
        _builder.Build([Plan]);
        PublishAndApply(8, AroundThePlan);

        // Relief, occupancy, lock, top substrate, top thickness, bottom substrate, bottom top, fill count and one
        // fill layer.
        var payloadPerChunk =
            Cells * (4 + 1 + 1 + 1 + 4 + 1 + 4 + 2 + System.Runtime.CompilerServices.Unsafe.SizeOf<ColumnFill>());

        var before = GC.GetAllocatedBytesForCurrentThread();
        var outcome = _builder.Build([Plan]);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Null(outcome.Error);
        var copied = (long)payloadPerChunk * AroundThePlan.Length;
        Assert.InRange(allocated, copied, copied * 3 / 2);
    }

    // CA-H018b1a-2 (finding 16): asking again with nothing changed does not copy the fill counts to check depth,
    // nor reserve lists for the missing and too-deep chunks.
    [Fact]
    public void Build_NothingChanged_ReservesNoCopyOfAnyLayer()
    {
        _builder.Declare([Plan], ViewInterest.None);
        PublishAndApply(7, AroundThePlan);
        _builder.Build([Plan]);
        var fillCountOfAChunk = Cells * sizeof(ushort);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var outcome = _builder.Build([Plan]);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Null(outcome.Error);
        // What is left is the capture itself (its list and enumerators): 1600 bytes measured, with a margin of about
        // 100. Tight on purpose: the delegates and iterators of the old Where/ToArray in Build (about 250 bytes) must
        // fail it.
        const int CaptureItselfBound = 1700;
        Assert.True(
            allocated < CaptureItselfBound,
            $"Reserved {allocated} bytes, one copy of a fill count is {fillCountOfAChunk}.");
    }

    // CA-H035-4
    [Fact]
    public void Build_NothingChanged_GivesTheSameChunks_AndAnyOfTheFourVersionsChangingGivesAnother()
    {
        var layers = new[] { Relief, FillCount, Occupancy, ColumnLock };
        _regionVersion[Plan] = 1;
        _layerVersion[Relief] = 1;
        _builder.Declare([Plan], ViewInterest.None);
        PublishAndApply(7, AroundThePlan);
        var first = _builder.Build([Plan]).Capture!.Chunk(new TerrainChunk(Plan));
        PublishAndApply(8, AroundThePlan);
        Assert.Same(first, _builder.Build([Plan]).Capture!.Chunk(new TerrainChunk(Plan)));

        var version = 1;
        foreach (var layer in layers)
        {
            var before = _builder.Build([Plan]).Capture!.Chunk(new TerrainChunk(Plan));
            _layerVersion[layer] = ++version;
            PublishAndApply(8 + version, AroundThePlan);

            var after = _builder.Build([Plan]).Capture!.Chunk(new TerrainChunk(Plan));

            Assert.NotSame(before, after);
            Assert.Same(after, _builder.Build([Plan]).Capture!.Chunk(new TerrainChunk(Plan)));
        }
    }

    // CA-H035-5: merged publications (the view held every buffer) leave the replica as the publisher left it.
    [Fact]
    public void Apply_MergedPublications_ForgetsByTheRegionOfTheLastOne()
    {
        var held = new List<StepPublication>();
        _builder.Declare([3], ViewInterest.None);
        for (var step = 1; step <= 7; step++)
        {
            PublishOnly(step, [2, 3, 6, 7]);
        }

        while (_registry.View.TryTakeNext(out var next))
        {
            held.Add(next);
        }

        PublishOnly(8, [2, 3, 6, 7]);
        PublishOnly(9, []);
        foreach (var publication in held)
        {
            _registry.View.Release(publication);
        }

        PublishOnly(10, []);
        ApplyView();

        // What the first steps sent was forgotten by the region of the last one, as the publisher did.
        var outcome = _builder.Build([3]);
        Assert.Null(outcome.Capture);
        Assert.Contains("have not arrived", outcome.Error, StringComparison.Ordinal);
    }

    private void PublishOnly(long step, int[] region)
    {
        _step = step;
        _region.Clear();
        _region.UnionWith(region);
        _registry.View.SetInterest(new ViewInterest([], false) { ToolRegionChunks = [.. region] });
        _registry.Publish(ContextOf(step));
    }

    // The view declares the plan, and the simulation publishes the given chunks for the region it read.
    private void DeclareAndPublish(long step, int[] plan, IEnumerable<int> chunks)
    {
        _builder.Declare(plan, ViewInterest.None);
        PublishAndApply(step, chunks);
    }

    private void ApplyView()
    {
        while (_registry.View.TryTakeNext(out var publication))
        {
            _builder.Apply(publication);
            _registry.View.Release(publication);
        }
    }

    private PublishedObjects PublishAndApply(long step, IEnumerable<int> chunks)
    {
        _step = step;
        _region.Clear();
        _region.UnionWith(chunks);
        _registry.View.SetInterest(new ViewInterest([], false) { ToolRegionChunks = _builder.Region });
        _registry.Publish(ContextOf(step));
        var publication = Take(_registry.View);
        _builder.Apply(publication);
        var objects = new PublishedObjects(
            publication.Shared<PublishedRoadNetwork>()[0], publication.Shared<PublishedEarthworks>()[0]);
        _registry.View.Release(publication);

        return objects;
    }

    // Every chunk of the region is sent again, with a new version, only for the chunks of the step.
    private void PublishTheWorld(in PublishContext context, PublicationWriter writer)
    {
        foreach (var chunk in _region)
        {
            writer.AddChunk<int>(
                Relief, chunk, _layerVersion.GetValueOrDefault(Relief, _step), Filled(ReliefOfChunk + chunk));
            var version = _regionVersion.GetValueOrDefault(chunk, _step);
            writer.AddRegionChunk<byte>(
                Occupancy, chunk, _layerVersion.GetValueOrDefault(Occupancy, version), Filled<byte>(2));
            writer.AddRegionChunk<byte>(
                ColumnLock, chunk, _layerVersion.GetValueOrDefault(ColumnLock, version), ColumnLockOf());
            writer.AddRegionChunk<byte>(TopSubstrate, chunk, version, Filled<byte>(1));
            writer.AddRegionChunk<int>(TopThicknessLayer, chunk, version, Filled(TopThickness));
            writer.AddRegionChunk<byte>(BottomSubstrate, chunk, version, Filled<byte>(2));
            writer.AddRegionChunk<int>(BottomTop, chunk, version, Filled(50));
            writer.AddRegionChunk<ushort>(
                FillCount, chunk, _layerVersion.GetValueOrDefault(FillCount, version), FillCountOf());

            // As the publisher does: as many fill layers as the deepest pile, up to its cap.
            for (var depth = 0; depth < Math.Min(Math.Max(_fillsAtTheSlot, (ushort)1), _publisherCap); depth++)
            {
                writer.AddRegionChunk<ColumnFill>(
                    TerrainViewLayers.ColumnFillAt(depth), chunk, version, Filled(new ColumnFill(1, true, 40)));
            }
        }
    }

    private static T[] Filled<T>(T value) => Enumerable.Repeat(value, Cells).ToArray();

    private static byte[] ColumnLockOf() => [1, .. new byte[Cells - 1]];

    private ushort[] FillCountOf()
    {
        var counts = new ushort[Cells];
        counts[FillSlot] = _fillsAtTheSlot;
        return counts;
    }

    private sealed class DitchesPublished(Func<PublishedDitches> current) : IStatePublisher
    {
        public string PublisherId => "test.ditches";

        public void Publish(in PublishContext context, PublicationWriter writer) => writer.Share(current());
    }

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
        UnderwaterHysteresisM = 0.02,
        PlantRemoval = new Duration(3_600_000),
        // The values of the base game (data/world/terraforming/terraforming.jsonc).
        ColumnFillsDepthMax = 8,
        ToolRegionMarginChunks = 1,
    };

    private static LayerId Relief => TerrainViewLayers.Relief;

    private static LayerId Occupancy => TerrainViewLayers.Occupancy;

    private static LayerId ColumnLock => TerrainViewLayers.ColumnLock;

    private static LayerId TopSubstrate => TerrainViewLayers.ColumnTopSubstrate;

    private static LayerId TopThicknessLayer => TerrainViewLayers.ColumnTopThickness;

    private static LayerId BottomSubstrate => TerrainViewLayers.ColumnBottomSubstrate;

    private static LayerId BottomTop => TerrainViewLayers.ColumnBottomTop;

    private static LayerId FillCount => TerrainViewLayers.ColumnFillCount;

    private static LayerId FillAt0 => TerrainViewLayers.ColumnFillAt(0);

    private sealed record PublishedObjects(PublishedRoadNetwork Roads, PublishedEarthworks Earthworks);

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
