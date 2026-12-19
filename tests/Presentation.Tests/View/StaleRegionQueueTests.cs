using System;
using System.Collections.Generic;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Publication;
using Xunit;

namespace TheGrass.Presentation.Tests.View;

// Which region rebuilds its colour mipmaps first (render-del-terreno-y-camara 037-3).
public class StaleRegionQueueTests
{
    private static readonly LayerId Heights = new(1);
    private static readonly LayerId Substrates = new(2);
    private static readonly UploadFocus Focus = new(new(16, 16), new(0, 0), new(100_000, 100_000));

    // CA-H037-3-1
    [Fact]
    public void PickOldest_RegionsWrittenInTurn_GoesInTheOrderTheyWaited()
    {
        var queue = new StaleRegionQueue(8);
        foreach (var region in new[] { 3, 1, 2 })
        {
            queue.MarkWritten(region);
        }

        var batch = new int[2];

        Assert.Equal(2, queue.PickOldest(2, batch));
        Assert.Equal([3, 1], batch);
    }

    // CA-H037-3-1: a rewrite does not renew the wait, or a region rewritten by turns would never be the oldest.
    [Fact]
    public void PickOldest_ARegionWrittenAgainWhileWaiting_KeepsItsPlace()
    {
        var queue = new StaleRegionQueue(8);
        foreach (var region in new[] { 5, 2, 5 })
        {
            queue.MarkWritten(region);
        }

        var batch = new int[1];
        queue.PickOldest(1, batch);

        Assert.Equal(5, batch[0]);
    }

    // CA-H037-3-1
    [Fact]
    public void PickOldest_MoreRegionsAskedThanWait_FillsOnlyTheWaitingOnes()
    {
        var queue = new StaleRegionQueue(8);
        queue.MarkWritten(4);

        var batch = new int[3];

        Assert.Equal(1, queue.PickOldest(3, batch));
        Assert.Equal(4, batch[0]);
        Assert.Equal(1, queue.Count);
    }

    // CA-H037-3-1
    [Fact]
    public void PickOldest_NothingWaiting_FillsNothing()
    {
        Assert.Equal(0, new StaleRegionQueue(8).PickOldest(2, new int[2]));
    }

    // CA-H037-3-3: the refresh rebuilds the image as it is then, so it clears a wait; a later write waits afresh, behind the others.
    [Fact]
    public void MarkWritten_AfterTheRefreshOfThatRegion_WaitsAgainAfterTheOthers()
    {
        var queue = new StaleRegionQueue(8);
        queue.MarkWritten(1);
        queue.MarkWritten(2);
        queue.MarkRefreshed(1);
        Assert.False(queue.Contains(1));

        queue.MarkWritten(1);

        var batch = new int[2];
        queue.PickOldest(2, batch);
        Assert.Equal([2, 1], batch);
    }

    // CA-H037-3-3: a region is never listed before its first write.
    [Fact]
    public void PickOldest_ARegionNeverWritten_IsNeverPicked()
    {
        var queue = new StaleRegionQueue(8);
        queue.MarkWritten(6);

        var batch = new int[4];
        var count = queue.PickOldest(4, batch);

        Assert.Equal(1, count);
        Assert.False(queue.Contains(0));
    }

    [Fact]
    public void Clear_ForgetsEveryWaitingRegion()
    {
        var queue = new StaleRegionQueue(8);
        queue.MarkWritten(1);

        queue.Clear();

        Assert.Equal(0, queue.Count);
    }

    // A rebuild of the terrain clears the queue; the same queue must then take new writes in their own order.
    [Fact]
    public void Clear_ThenWrites_WaitsInTheNewOrder()
    {
        var queue = new StaleRegionQueue(8);
        queue.MarkWritten(1);
        queue.MarkWritten(2);
        queue.Clear();
        queue.MarkWritten(2);
        queue.MarkWritten(1);

        var batch = new int[3];

        Assert.Equal(2, queue.PickOldest(3, batch));
        Assert.Equal([2, 1], batch[..2]);
    }

    // CA-H037-3-5
    [Fact]
    public void PickOldestAndMark_InTheSteadyState_AllocateNothing()
    {
        var queue = new StaleRegionQueue(8);
        var batch = new int[2];
        queue.MarkWritten(0);
        queue.PickOldest(2, batch);
        queue.MarkRefreshed(0);

        var before = GC.GetAllocatedBytesForCurrentThread();
        queue.MarkWritten(3);
        queue.MarkWritten(1);
        queue.PickOldest(2, batch);
        queue.MarkRefreshed(3);

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    // CA-H037-3-2: 3 regions dirtied in turns while chunks keep waiting; none waits more than interval × ⌈R / cap⌉ frames.
    [Fact]
    public void Pump_ThreeRegionsDirtiedInTurns_NoneWaitsBeyondTheBound()
    {
        var layout = new UploadLayout(8, 8, 4, 32f);
        var limits = new UploadLimits(2, 2, 8, 1);
        var target = new RegionModel(layout, limits);
        var pump = NewPump(layout, limits, 64, target);

        for (var frame = 0; frame < 600; frame++)
        {
            target.Frame = frame;
            foreach (var chunk in ChunksOfRegion(layout, frame % 3))
            {
                pump.OnChunkApplied(Heights, chunk);
            }

            pump.UploadFrame(Focus, target);
        }

        var bound = limits.ColourMipmapIntervalFrames * ((3 + limits.ColourMipmapRegionsPerFrameMax - 1) / limits.ColourMipmapRegionsPerFrameMax);
        Assert.True(target.Refreshes > 3, "the mipmaps were never rebuilt");
        Assert.InRange(target.LongestWait, 0, bound);
    }

    // CA-H037-3-2: 4096 chunks drain in at most 147 frames: 128 of chunks at 32 each, plus one in eight for mipmaps.
    [Fact]
    public void Pump_4096ChunksAtTheDefaultLimits_DrainInAtMost147Frames()
    {
        var layout = new UploadLayout(64, 64, 8, 32f);
        var limits = new UploadLimits(2, 32, 8, 1);
        var target = new RegionModel(layout, limits);
        var pump = NewPump(layout, limits, 4096, target);
        for (var chunk = 0; chunk < 4096; chunk++)
        {
            pump.OnChunkApplied(Heights, chunk);
        }

        var frames = 0;
        var uploaded = 0;
        while (uploaded < 4096 && frames < 1000)
        {
            target.Frame = frames++;
            uploaded += pump.UploadFrame(Focus, target);
        }

        Assert.Equal(4096, uploaded);
        Assert.InRange(frames, 1, 147);
        // The bound only means something if mipmap frames were interleaved with the drain (about 18 of them).
        Assert.InRange(target.Refreshes, 1, 147);
    }

    // CA-H037-3-4: the model that guards the pump tests refuses a refresh between a write and its commit, and accepts it after.
    [Fact]
    public void RegionModel_RefreshBetweenWriteAndCommit_Throws()
    {
        var model = new RegionModel(new UploadLayout(8, 8, 4, 32f), new UploadLimits(2, 2, 8, 1));
        model.UploadChunk(0, ReadOnlySpan<int>.Empty);

        Assert.Throws<InvalidOperationException>(() => model.RefreshColourMipmaps(1));

        model.CommitUploads();
        model.RefreshColourMipmaps(1);
    }

    private static TerrainUploadPump NewPump(UploadLayout layout, UploadLimits limits, int chunkCount, RegionModel target)
    {
        var palette = new SubstratePalette(["rock"], new Dictionary<string, PaintColour> { ["rock"] = new(1, 2, 3) });
        var feed = new TerrainColourFeed(new MirrorLayer<byte>(Substrates, chunkCount), palette, target);
        return new TerrainUploadPump(new MirrorLayer<int>(Heights, chunkCount), limits, layout, feed);
    }

    private static IEnumerable<int> ChunksOfRegion(UploadLayout layout, int region)
    {
        var regionsX = layout.ChunksX / layout.RegionSideChunks;
        for (var z = 0; z < layout.RegionSideChunks; z++)
        {
            for (var x = 0; x < layout.RegionSideChunks; x++)
            {
                var chunkX = ((region % regionsX) * layout.RegionSideChunks) + x;
                var chunkZ = ((region / regionsX) * layout.RegionSideChunks) + z;
                yield return (chunkZ * layout.ChunksX) + chunkX;
            }
        }
    }

    // A terrain that models regions the way the adapter does: colour writes mark them, a refresh clears the oldest.
    private sealed class RegionModel : ITerrainUploadTarget, ITerrainColourTarget
    {
        private readonly UploadLayout _layout;
        private readonly StaleRegionQueue _queue;
        private readonly int[] _batch;
        private readonly int[] _staleSinceFrame;
        private bool _uncommittedWrites;

        public RegionModel(UploadLayout layout, UploadLimits limits)
        {
            _layout = layout;
            var regions = layout.ChunksX / layout.RegionSideChunks * (layout.ChunksZ / layout.RegionSideChunks);
            _queue = new StaleRegionQueue(regions);
            _batch = new int[limits.ColourMipmapRegionsPerFrameMax];
            _staleSinceFrame = new int[regions];
        }

        public int Frame { get; set; }

        public int Refreshes { get; private set; }

        public int LongestWait { get; private set; }

        public bool HasStaleColourMipmaps => _queue.Count > 0;

        public void UploadChunk(int chunkIndex, ReadOnlySpan<int> heights)
        {
            _uncommittedWrites = true;
        }

        public void CommitUploads()
        {
            _uncommittedWrites = false;
        }

        public void UploadColours(int chunkIndex, ReadOnlySpan<PaintColour> colours)
        {
            _uncommittedWrites = true;
            var region = RegionOf(chunkIndex);
            if (!_queue.Contains(region))
            {
                _staleSinceFrame[region] = Frame;
            }

            _queue.MarkWritten(region);
        }

        // CA-H037-3-4: the adapter refuses a refresh while writes wait for their commit; the model keeps the pump to it.
        public void RefreshColourMipmaps(int regionsMax)
        {
            if (_uncommittedWrites)
            {
                throw new InvalidOperationException("Chunks were written and not committed.");
            }

            var count = _queue.PickOldest(regionsMax, _batch);
            for (var n = 0; n < count; n++)
            {
                LongestWait = Math.Max(LongestWait, Frame - _staleSinceFrame[_batch[n]]);
                _queue.MarkRefreshed(_batch[n]);
                Refreshes++;
            }
        }

        private int RegionOf(int chunk)
        {
            var regionsX = _layout.ChunksX / _layout.RegionSideChunks;
            return ((chunk / _layout.ChunksX / _layout.RegionSideChunks) * regionsX)
                + ((chunk % _layout.ChunksX) / _layout.RegionSideChunks);
        }
    }
}
