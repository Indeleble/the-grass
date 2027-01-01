using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Content;
using TheGrass.Presentation.Tests.Hosting;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Vegetation;
using Xunit;
using static TheGrass.Presentation.Tests.View.ViewFakes;

namespace TheGrass.Presentation.Tests.View;

// Story 031: the green and the dry grass reach the terrain through a queue of their own, a capped batch per frame.
public class GreeneryFeedTests(ITestOutputHelper output)
{
    private const int ChunkSideCells = 16;
    private const float ChunkSideMetres = 32f;
    private const int StandingStep = 4;

    // A map of 2 × 2 chunks, for the tests that go through a real publication.
    private static readonly TerrainHeightLayout Small = new(32, 32, ChunkSideCells, 2f);

    private static readonly UploadFocus Focus = new(default, default, default);

    [Fact]
    public void NewMirror_ReplicatesTheTwoLayersOfGrassTheSimulationPublishes()
    {
        var mirror = ValleyTerrainFeed.NewMirror(Small, out _, out _, out var greenery);

        Assert.Equal(VegetationViewLayers.GrassGreen, greenery.Green.Id);
        Assert.Equal(VegetationViewLayers.GrassDry, greenery.Dry.Id);
        Assert.Equal(4, greenery.Green.ChunkCount);
        Assert.Equal(4, greenery.Dry.ChunkCount);
        Assert.Equal(0, mirror.ChunkVersion(VegetationViewLayers.GrassGreen, 3));
        Assert.Equal(0, mirror.ChunkVersion(VegetationViewLayers.GrassDry, 3));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void UploadFrame_AChunkOfWhichOneLayerChanged_TakesBothLayersTogether(bool onlyGreen)
    {
        var queue = new Queue(chunksPerSide: 2, new UploadLimits(2, 32, 0, 0));
        queue.Green[5] = 10;
        queue.Dry[5] = 20;
        queue.Write(chunk: 1);

        queue.Feed.OnChunkApplied(onlyGreen ? VegetationViewLayers.GrassGreen : VegetationViewLayers.GrassDry, 1);
        var uploaded = queue.Feed.UploadFrame(in Focus);

        Assert.Equal(1, uploaded);
        var upload = Assert.Single(queue.Target.Uploads);
        Assert.Equal((1, (byte)10, (byte)20), (upload.Chunk, upload.Green[5], upload.Dry[5]));
        Assert.Equal(1, queue.Target.Commits);
    }

    [Fact]
    public void UploadFrame_BothLayersOfAChunk_GoUpOnce()
    {
        var queue = new Queue(chunksPerSide: 2, new UploadLimits(2, 32, 0, 0));

        queue.Mark(2);

        Assert.Equal(1, queue.Feed.UploadFrame(in Focus));
        Assert.Equal(0, queue.Feed.UploadFrame(in Focus));
        Assert.Single(queue.Target.Uploads);
        Assert.Equal(1, queue.Target.Commits);
    }

    [Fact]
    public void UploadFrame_AChunkThatChangedAgainWhileWaiting_GoesUpOnceWithItsNewData()
    {
        var queue = new Queue(chunksPerSide: 2, new UploadLimits(1, 1, 0, 0));
        queue.Green[0] = 1;
        queue.Write(chunk: 3);
        queue.Mark(0);
        queue.Mark(3);

        // The pivot is on chunk 0, so chunk 3 waits while it changes again.
        queue.Feed.UploadFrame(in Focus);
        queue.Green[0] = 2;
        queue.Write(chunk: 3);
        queue.Mark(3);
        queue.Feed.UploadFrame(in Focus);
        queue.Feed.UploadFrame(in Focus);

        Assert.Equal([0, 3], queue.Target.Uploads.Select(upload => upload.Chunk));
        Assert.Equal(2, queue.Target.Uploads[1].Green[0]);
    }

    [Fact]
    public void OnChunkApplied_OfAnotherLayer_QueuesNothing()
    {
        var queue = new Queue(chunksPerSide: 2, new UploadLimits(2, 32, 0, 0));

        queue.Feed.OnChunkApplied(ValleyTerrainFeed.ReliefLayer, 0);

        Assert.Equal(0, queue.Feed.UploadFrame(in Focus));
        Assert.Equal(0, queue.Target.Commits);
        queue.Mark(0);
        Assert.Equal(1, queue.Feed.UploadFrame(in Focus));
    }

    [Fact]
    public void HasPendingWork_FromTheMarkUntilTheLastChunkGoesUp_IsTrue()
    {
        var queue = new Queue(chunksPerSide: 2, new UploadLimits(1, 1, 0, 0));
        Assert.False(queue.Feed.HasPendingWork);

        queue.Mark(0);
        queue.Mark(3);
        queue.Feed.UploadFrame(in Focus);
        Assert.True(queue.Feed.HasPendingWork);

        queue.Feed.UploadFrame(in Focus);
        Assert.False(queue.Feed.HasPendingWork);
    }

    // With the whole of one region pending, each frame takes what is nearest, and never more than the quota.
    [Fact]
    public void UploadFrame_EverythingPending_TakesTheNearestFirstAndNeverMoreThanTheQuota()
    {
        const int Side = 16;
        const int Quota = 10;
        var queue = new Queue(Side, new UploadLimits(2, Quota, 0, 0));
        queue.MarkAll();
        var pivot = new WorldPoint(3.5f * ChunkSideMetres, 9.5f * ChunkSideMetres);
        var focus = new UploadFocus(pivot, pivot, pivot);

        var farthestSoFar = 0f;
        var frames = 0;
        while (queue.Feed.UploadFrame(in focus) is var taken and > 0)
        {
            var batch = queue.Target.Uploads.TakeLast(taken).Select(upload => DistanceSquared(upload.Chunk, Side, pivot)).ToArray();
            Assert.True(taken <= Quota);
            Assert.True(batch.Min() >= farthestSoFar);
            farthestSoFar = batch.Max();
            frames++;
        }

        Assert.Equal((Side * Side + Quota - 1) / Quota, frames);
        Assert.Equal(Side * Side, queue.Target.Uploads.Select(upload => upload.Chunk).Distinct().Count());
        Assert.Equal((9 * Side) + 3, queue.Target.Uploads[0].Chunk);
    }

    // A map of 4 km with the quota of data/: nothing is left behind when the next day closes, even at the top speed.
    [Fact]
    public void UploadFrame_AWholeMapOfFourKilometres_DrainsWithinADayAtTheTopSpeed()
    {
        const int ChunksPerSide = 125;
        const int RegionSideChunks = 64;
        const int FramesPerSecond = 60;
        var content = BaseGameContent.LoadWithPresentation(RepositoryData.Find());
        var grass = BaseGameContent.TerrainView(content).Grass;
        var time = BaseGameContent.Time(content).Presentation;
        var topSpeed = time.Speeds.Max();
        var framesOfADay = time.DayRealSeconds.Numerator * topSpeed.Denominator * FramesPerSecond
            / (time.DayRealSeconds.Denominator * topSpeed.Numerator);
        var queue = new Queue(
            ChunksPerSide, new UploadLimits(grass.RegionsPerFrameMax, grass.UploadsPerFrameMax, 0, 0), RegionSideChunks);
        queue.MarkAll();

        var frames = 0;
        var uploaded = 0;
        while (queue.Feed.UploadFrame(in Focus) is var taken and > 0)
        {
            Assert.True(taken <= grass.UploadsPerFrameMax);
            uploaded += taken;
            frames++;
        }

        var regionsPerSide = (ChunksPerSide + RegionSideChunks - 1) / RegionSideChunks;
        var bound = ((ChunksPerSide * ChunksPerSide) + grass.UploadsPerFrameMax - 1) / grass.UploadsPerFrameMax
            + (regionsPerSide * regionsPerSide);
        Assert.Equal(ChunksPerSide * ChunksPerSide, uploaded);
        Assert.True(frames <= bound, $"{frames} frames, more than {bound}.");
        Assert.True(bound < framesOfADay, $"{bound} frames, not fewer than the {framesOfADay} of a day.");

        // Noted, not asserted: both figures follow data/.
        output.WriteLine(
            $"{frames} frames at {grass.UploadsPerFrameMax} chunks each (bound {bound}); a day lasts {framesOfADay} frames.");
    }

    [Fact]
    public void UploadFrame_MarkingAndUploadingOnceWarm_AllocatesNothing()
    {
        var target = new CountingGreenery();
        var queue = new Queue(chunksPerSide: 4, new UploadLimits(2, 4, 0, 0), target: target);
        queue.MarkAll();
        while (queue.Feed.UploadFrame(in Focus) > 0)
        {
        }

        var warmUploads = target.Uploads;
        var before = GC.GetAllocatedBytesForCurrentThread();
        queue.MarkAll();
        while (queue.Feed.UploadFrame(in Focus) > 0)
        {
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
        Assert.Equal(2 * warmUploads, target.Uploads);
    }

    [Fact]
    public void Frame_BeforeTheTerrainIsBuilt_UploadsNoGreenery()
    {
        var valley = new Valley();
        valley.Greenery.OnChunkApplied(VegetationViewLayers.GrassGreen, 0);

        valley.Feed.Frame(in Focus);

        Assert.False(valley.Feed.Built);
        Assert.Empty(valley.Log);
        Assert.Empty(valley.Target.Uploads);

        // The build takes what waits with it: nothing of it goes up again (story 032c).
        valley.PublishWhole();
        valley.Feed.Frame(in Focus);
        Assert.False(valley.Greenery.HasPendingWork);
        Assert.Empty(valley.Target.Uploads);
    }

    // The build paints the grass of the whole snapshot with the ground, so the queue has nothing to send again.
    [Fact]
    public void Frame_WithTheWholeSnapshot_LeavesNoGrassWaiting()
    {
        var valley = new Valley();
        valley.Green.Edit(3, chunk: 2, cell: 7, value: 17);
        valley.PublishWhole();

        valley.Feed.Frame(in Focus);

        Assert.Equal(["snapshot", "terrain 0"], valley.Log);
        Assert.False(valley.Greenery.HasPendingWork);
    }

    [Fact]
    public void Frame_AGrassChunkThatChangesAfterTheBuild_GoesUp()
    {
        var valley = new Valley();
        valley.PublishWhole();
        valley.Feed.Frame(in Focus);

        valley.Green.Edit(StandingStep + 1, chunk: 2, cell: 7, value: 17);
        valley.Dry.Edit(StandingStep + 1, chunk: 2, cell: 7, value: 34);
        valley.Registry.Publish(ContextOf(StandingStep + 1));
        valley.Feed.Frame(in Focus);

        var upload = Assert.Single(valley.Target.Uploads);
        Assert.Equal((2, (byte)17, (byte)34), (upload.Chunk, upload.Green[7], upload.Dry[7]));
    }

    // The relief of an excavation goes up in the frame it arrives, however much green waits.
    [Fact]
    public void Frame_AReliefChunkWithGreenStillPending_GoesUpInTheSameFrame()
    {
        var valley = new Valley(new UploadLimits(1, 1, 0, 0));
        valley.PublishWhole();
        valley.Feed.Frame(in Focus);
        for (var chunk = 0; chunk < 4; chunk++)
        {
            valley.Greenery.OnChunkApplied(VegetationViewLayers.GrassGreen, chunk);
        }

        valley.Relief.Edit(StandingStep + 1, chunk: 3, cell: 0, value: 55);
        valley.Registry.Publish(ContextOf(StandingStep + 1));
        valley.Log.Clear();
        valley.Feed.Frame(in Focus);

        Assert.Equal(["terrain 1", "greenery 1"], valley.Log);
        Assert.True(valley.Greenery.HasPendingWork);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void New_WithAReplicaOfAnotherSize_Throws(bool wrongGreen)
    {
        var right = new MirrorLayer<byte>(VegetationViewLayers.GrassGreen, 4);
        var wrong = new MirrorLayer<byte>(VegetationViewLayers.GrassDry, 9);
        var replica = wrongGreen ? new GreeneryReplica(wrong, right) : new GreeneryReplica(right, wrong);

        Assert.Throws<ArgumentException>(() => new GreeneryFeed(
            replica, new UploadLimits(2, 32, 0, 0), new UploadLayout(2, 2, 64, ChunkSideMetres), new RecordingGreenery()));
    }

    private static float DistanceSquared(int chunk, int side, WorldPoint pivot)
    {
        var x = (((chunk % side) + 0.5f) * ChunkSideMetres) - pivot.X;
        var z = (((chunk / side) + 0.5f) * ChunkSideMetres) - pivot.Z;
        return (x * x) + (z * z);
    }

    // The queue on its own, over a replica that the test writes through publications.
    private sealed class Queue
    {
        private readonly int _chunks;
        private readonly ViewMirror _mirror;
        private long _step;

        public Queue(int chunksPerSide, UploadLimits limits, int regionSideChunks = 64, IGreeneryTarget? target = null)
        {
            _chunks = chunksPerSide * chunksPerSide;
            var replica = new GreeneryReplica(
                new MirrorLayer<byte>(VegetationViewLayers.GrassGreen, _chunks),
                new MirrorLayer<byte>(VegetationViewLayers.GrassDry, _chunks));
            _mirror = new ViewMirror(replica.Green, replica.Dry);
            var layout = new UploadLayout(chunksPerSide, chunksPerSide, regionSideChunks, ChunkSideMetres);
            Feed = new GreeneryFeed(replica, limits, layout, target ?? Target);
        }

        public GreeneryFeed Feed { get; }

        public RecordingGreenery Target { get; } = new();

        /// <summary>What the next <see cref="Write"/> puts in a chunk.</summary>
        public byte[] Green { get; } = new byte[ChunkDeltaSet.ValuesPerChunk];

        public byte[] Dry { get; } = new byte[ChunkDeltaSet.ValuesPerChunk];

        /// <summary>Takes the values into the replica, without queueing anything.</summary>
        public void Write(int chunk)
        {
            var step = ++_step;
            var registry = Registry((in PublishContext context, PublicationWriter writer) =>
            {
                writer.AddChunk<byte>(VegetationViewLayers.GrassGreen, chunk, step, Green);
                writer.AddChunk<byte>(VegetationViewLayers.GrassDry, chunk, step, Dry);
            });
            registry.Publish(ContextOf(step));
            var publication = Take(registry.View);
            _mirror.Apply(publication);
            registry.View.Release(publication);
        }

        public void Mark(int chunk)
        {
            Feed.OnChunkApplied(VegetationViewLayers.GrassGreen, chunk);
            Feed.OnChunkApplied(VegetationViewLayers.GrassDry, chunk);
        }

        public void MarkAll()
        {
            for (var chunk = 0; chunk < _chunks; chunk++)
            {
                Mark(chunk);
            }
        }
    }

    // The valley with its terrain pump and its queue of green, fed by whole publications.
    private sealed class Valley : ITerrainDraw, ITerrainUploadTarget
    {
        private readonly TerrainUploadPump _pump;

        public Valley(UploadLimits? greenery = null)
        {
            var mirror = ValleyTerrainFeed.NewMirror(Small, out var relief, out _, out var replica);
            var layout = new UploadLayout(2, 2, 64, ChunkSideMetres);
            _pump = new TerrainUploadPump(relief, new UploadLimits(2, 32, 8, 1), layout);
            mirror.ChunkApplied += _pump.OnChunkApplied;
            Target = new RecordingGreenery(Log);
            Greenery = new GreeneryFeed(replica, greenery ?? new UploadLimits(2, 32, 0, 0), layout, Target);
            Registry = ViewFakes.Registry((in PublishContext context, PublicationWriter writer) =>
            {
                Relief.Publish(in context, writer);
                Green.Publish(in context, writer);
                Dry.Publish(in context, writer);
            });
            Registry.StandAt(ContextOf(StandingStep));
            Feed = new ValleyTerrainFeed(Registry.View, mirror, this, new ValleyConsumers { Greenery = Greenery });
        }

        public void Redraw(int chunk) => _pump.OnChunkApplied(ValleyTerrainFeed.ReliefLayer, chunk);

        public List<string> Log { get; } = [];

        public FakeGrid<int> Relief { get; } = new(ValleyTerrainFeed.ReliefLayer, 4);

        public FakeGrid<byte> Green { get; } = new(VegetationViewLayers.GrassGreen, 4);

        public FakeGrid<byte> Dry { get; } = new(VegetationViewLayers.GrassDry, 4);

        public PublisherRegistry Registry { get; }

        public RecordingGreenery Target { get; }

        public GreeneryFeed Greenery { get; }

        public ValleyTerrainFeed Feed { get; }

        public void PublishWhole() => Assert.True(Registry.PublishBetweenSteps());

        // The snapshot is drawn outside the cap, and takes what was queued with it.
        public void UploadSnapshot()
        {
            _pump.Clear();
            Log.Add("snapshot");
        }

        public int UploadFrame(in UploadFocus focus)
        {
            var taken = _pump.UploadFrame(in focus, this);
            Log.Add($"terrain {taken}");
            return taken;
        }

        public void UploadChunk(int chunkIndex, ReadOnlySpan<int> heights)
        {
        }

        public void CommitUploads()
        {
        }
    }

    // Keeps nothing, so that only the queue can allocate.
    private sealed class CountingGreenery : IGreeneryTarget
    {
        public int Uploads { get; private set; }

        public void UploadGreenery(int chunkIndex, ReadOnlySpan<byte> green, ReadOnlySpan<byte> dry) => Uploads++;

        public void CommitGreenery()
        {
        }
    }

    private sealed record GreeneryUpload(int Chunk, byte[] Green, byte[] Dry);

    private sealed class RecordingGreenery(List<string>? log = null) : IGreeneryTarget
    {
        private int _pending;

        public List<GreeneryUpload> Uploads { get; } = [];

        public int Commits { get; private set; }

        public void UploadGreenery(int chunkIndex, ReadOnlySpan<byte> green, ReadOnlySpan<byte> dry)
        {
            Uploads.Add(new GreeneryUpload(chunkIndex, green.ToArray(), dry.ToArray()));
            _pending++;
        }

        public void CommitGreenery()
        {
            Commits++;
            log?.Add($"greenery {_pending}");
            _pending = 0;
        }
    }
}
