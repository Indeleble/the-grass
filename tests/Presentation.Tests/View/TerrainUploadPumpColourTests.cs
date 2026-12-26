using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Tests.Support;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Publication;
using Xunit;
using static TheGrass.Presentation.Tests.View.ViewFakes;

namespace TheGrass.Presentation.Tests.View;

// What of the substrate replica reaches the drawn terrain, with its chunk (render-del-terreno-y-camara 028a).
public class TerrainUploadPumpColourTests
{
    private const int ChunkCount = 16;

    private static readonly LayerId Heights = new(1);
    private static readonly LayerId Substrates = new(2);
    private static readonly UploadLayout Layout = new(4, 4, 4, 32f);
    private static readonly UploadLimits Limits = new(2, 2, 8, 1);
    private static readonly UploadFocus Focus = new(new(16, 16), new(0, 0), new(100_000, 100_000));

    private static readonly PaintColour Grey = new(1, 2, 3);
    private static readonly PaintColour Ochre = new(4, 5, 6);
    private static readonly PaintColour Red = new(7, 8, 9);

    private readonly FakeGrid<int> _heights = new(Heights, ChunkCount);
    private readonly FakeGrid<byte> _substrates = new(Substrates, ChunkCount);
    private readonly MirrorLayer<int> _relief = new(Heights, ChunkCount);
    private readonly MirrorLayer<byte> _substrate = new(Substrates, ChunkCount);
    private readonly ViewMirror _mirror;
    private readonly RecordingTarget _target = new();
    private readonly TerrainUploadPump _pump;
    private long _step;

    public TerrainUploadPumpColourTests()
    {
        var palette = new SubstratePalette(
            ["rock", "sand", "clay"],
            new Dictionary<string, PaintColour> { ["rock"] = Grey, ["sand"] = Ochre, ["clay"] = Red });
        _mirror = new ViewMirror(_relief, _substrate);
        _pump = new TerrainUploadPump(_relief, Limits, Layout, new TerrainColourFeed(_substrate, palette, _target));
        _mirror.ChunkApplied += _pump.OnChunkApplied;
    }

    // CA-H028a-3
    [Fact]
    public void UploadFrame_ASubstrateChunkWithoutAReliefChange_UploadsThatChunk()
    {
        _substrates.Edit(NextStep(), chunk: 5, cell: 0, value: 1);
        Publish(_substrates.Publish);

        _pump.UploadFrame(Focus, _target);

        Assert.Equal([5], _target.Heights);
    }

    // CA-H028a-3
    [Fact]
    public void UploadFrame_BothLayersOfTwoChunksInOneStep_CountsEachChunkOnceAgainstTheCap()
    {
        var step = NextStep();
        foreach (var chunk in new[] { 0, 1 })
        {
            _heights.Edit(step, chunk, cell: 0, value: 7);
            _substrates.Edit(step, chunk, cell: 0, value: 1);
        }

        Publish((in PublishContext context, PublicationWriter writer) =>
        {
            _heights.Publish(in context, writer);
            _substrates.Publish(in context, writer);
        });

        Assert.Equal(2, _pump.UploadFrame(Focus, _target));
        Assert.Equal(0, _pump.UploadFrame(Focus, _target));
    }

    // CA-H028a-4
    [Fact]
    public void UploadFrame_AChunk_DeliversItsColoursRowByRow()
    {
        var step = NextStep();
        _substrates.Edit(step, chunk: 3, cell: 1, value: 1);
        _substrates.Edit(step, chunk: 3, cell: 16, value: 2);
        _substrates.Edit(step, chunk: 3, cell: 255, value: 1);
        Publish(_substrates.Publish);

        _pump.UploadFrame(Focus, _target);

        var expected = Enumerable.Repeat(Grey, 16 * 16).ToArray();
        (expected[1], expected[16], expected[255]) = (Ochre, Red, Ochre);
        var delivered = Assert.Single(_target.Colours);
        Assert.Equal(3, delivered.Chunk);
        Assert.Equal(expected, delivered.Colours);
    }

    // CA-H028a-4
    [Fact]
    public void UploadFrame_AChunkDirtiedByReliefOnly_DeliversItsColoursToo()
    {
        _heights.Edit(NextStep(), chunk: 6, cell: 0, value: 7);
        Publish(_heights.Publish);

        _pump.UploadFrame(Focus, _target);

        Assert.Equal([6], _target.Colours.Select(upload => upload.Chunk));
    }

    // CA-H028a-4
    [Fact]
    public void UploadFrame_AChunkThatWaited_GoesUpWithItsNewestColours()
    {
        _substrates.Edit(NextStep(), chunk: 7, cell: 0, value: 1);
        Publish(_substrates.Publish);
        _substrates.Edit(NextStep(), chunk: 7, cell: 0, value: 2);
        Publish(_substrates.Publish);

        _pump.UploadFrame(Focus, _target);

        Assert.Equal(Red, Assert.Single(_target.Colours).Colours[0]);
    }

    // CA-H028a-4
    [Fact]
    public void UploadFrame_WithChunks_WritesTheColoursBeforeTheCommit()
    {
        _substrates.Edit(NextStep(), chunk: 5, cell: 0, value: 1);
        Publish(_substrates.Publish);

        _pump.UploadFrame(Focus, _target);

        Assert.Equal(["heights", "colours", "commit"], _target.Calls);
    }

    // CA-H028a-4: without a feed the pump is the one of the 017.
    [Fact]
    public void UploadFrame_WithoutAColourFeed_IgnoresTheSubstrateLayer()
    {
        var pump = new TerrainUploadPump(_relief, Limits, Layout);

        pump.OnChunkApplied(Substrates, 5);

        Assert.Equal(0, pump.UploadFrame(Focus, _target));
    }

    // CA-H028a-4: the colours of a chunk are read into a buffer of the pump, not into a new one per frame.
    [Fact]
    public void UploadFrame_InTheSteadyState_AllocatesNothing()
    {
        Assert.Equal(0, AllocationWindows.Smallest(() => new TerrainUploadPumpColourTests().BytesOfASteadyFrame()));
    }

    [Fact]
    public void Constructor_ASubstrateLayerThatDoesNotMatchTheLayout_Throws()
    {
        var feed = new TerrainColourFeed(
            new MirrorLayer<byte>(Substrates, 4), new SubstratePalette([], new Dictionary<string, PaintColour>()), _target);

        Assert.Throws<ArgumentException>(() => new TerrainUploadPump(_relief, Limits, Layout, feed));
    }

    // CA-H037-2-2 (b) and (a): the eighth frame in a row with mipmaps pending is theirs, and uploads no chunk.
    [Fact]
    public void UploadFrame_MipmapsStaleForSevenChunkFrames_SpendsTheEighthOnMipmapsOnly()
    {
        MarkAllDirty();
        var uploaded = new List<int>();

        for (var frame = 0; frame < 8; frame++)
        {
            uploaded.Add(_pump.UploadFrame(Focus, _target));
        }

        Assert.Equal([2, 2, 2, 2, 2, 2, 2, 0], uploaded);
        Assert.Single(_target.RefreshRequests);
    }

    // CA-H037-2-2 (c): with no chunk left, the mipmaps go until none is stale; then there is no work.
    [Fact]
    public void UploadFrame_ChunkQueueEmptyAndMipmapsStale_RefreshesUntilNoneIsStale()
    {
        _target.Silent = false;
        _pump.OnChunkApplied(Heights, 0);
        _pump.UploadFrame(Focus, _target);
        _target.StaleRegions = 3;
        Assert.True(_pump.HasPendingWork);

        for (var frame = 0; frame < 3; frame++)
        {
            Assert.Equal(0, _pump.UploadFrame(Focus, _target));
        }

        Assert.Equal(3, _target.RefreshRequests.Count);
        Assert.False(_pump.HasPendingWork);
    }

    // CA-H037-2-2 (d): a mipmap frame asks for no more regions than the limit.
    [Fact]
    public void UploadFrame_MipmapFrames_AskForAtMostTheRegionLimit()
    {
        _pump.OnChunkApplied(Heights, 0);
        _pump.UploadFrame(Focus, _target);
        _target.StaleRegions = 3;

        while (_pump.HasPendingWork)
        {
            _pump.UploadFrame(Focus, _target);
        }

        Assert.NotEmpty(_target.RefreshRequests);
        Assert.All(_target.RefreshRequests, requested => Assert.Equal(Limits.ColourMipmapRegionsPerFrameMax, requested));
    }

    // CA-H037-2-2 (e): without a colour feed there is no mipmap frame.
    [Fact]
    public void UploadFrame_WithoutAColourFeed_NeverSpendsAFrameOnMipmaps()
    {
        var pump = new TerrainUploadPump(_relief, Limits, Layout);
        _target.StaleRegions = 2;
        pump.OnChunkApplied(Heights, 0);

        pump.UploadFrame(Focus, _target);
        pump.UploadFrame(Focus, _target);

        Assert.Empty(_target.RefreshRequests);
        Assert.False(pump.HasPendingWork);
    }

    // CA-H037-2-3: the chunks go up in the same order whether or not mipmap frames sit between them.
    [Fact]
    public void UploadFrame_WithMipmapFrames_UploadsChunksInTheOrderOfAPumpWithoutColours()
    {
        var plain = new TerrainUploadPump(_relief, Limits, Layout);
        var plainTarget = new RecordingTarget();
        foreach (var chunk in Enumerable.Range(0, ChunkCount))
        {
            _pump.OnChunkApplied(Heights, chunk);
            plain.OnChunkApplied(Heights, chunk);
        }

        for (var frame = 0; frame < 10; frame++)
        {
            _pump.UploadFrame(Focus, _target);
            plain.UploadFrame(Focus, plainTarget);
        }

        Assert.Equal(plainTarget.Heights, _target.Heights);
    }

    // CA-H037-2-7: chunk frames and mipmap frames alike reserve nothing.
    [Fact]
    public void UploadFrame_WithMipmapFramesAmongTheChunkFrames_AllocatesNothingOver600Frames()
    {
        Assert.Equal(0, AllocationWindows.Smallest(() => new TerrainUploadPumpColourTests().BytesOfMixedFrames()));
    }

    private long BytesOfASteadyFrame()
    {
        _target.Silent = true;
        for (var frame = 0; frame < 3; frame++)
        {
            _pump.OnChunkApplied(Substrates, 0);
            _pump.UploadFrame(Focus, _target);
        }

        _pump.OnChunkApplied(Substrates, 0);
        var before = GC.GetAllocatedBytesForCurrentThread();
        var uploaded = _pump.UploadFrame(Focus, _target);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(1, uploaded);
        return allocated;
    }

    private long BytesOfMixedFrames()
    {
        _target.Silent = true;
        for (var warm = 0; warm < 20; warm++)
        {
            _pump.OnChunkApplied(Heights, warm % ChunkCount);
            _pump.UploadFrame(Focus, _target);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 600; frame++)
        {
            _pump.OnChunkApplied(Heights, frame % ChunkCount);
            _pump.UploadFrame(Focus, _target);
        }

        return GC.GetAllocatedBytesForCurrentThread() - before;
    }

    private void MarkAllDirty()
    {
        foreach (var chunk in Enumerable.Range(0, ChunkCount))
        {
            _pump.OnChunkApplied(Heights, chunk);
        }
    }

    private long NextStep() => ++_step;

    private void Publish(PublishAction body)
    {
        var registry = Registry(body);
        registry.Publish(ContextOf(_step));
        _mirror.Apply(Take(registry.View));
    }

    private sealed class RecordingTarget : ITerrainUploadTarget, ITerrainColourTarget
    {
        public bool Silent { get; set; }

        public List<string> Calls { get; } = [];

        public List<int> Heights { get; } = [];

        public List<(int Chunk, PaintColour[] Colours)> Colours { get; } = [];

        public void UploadChunk(int chunkIndex, ReadOnlySpan<int> heights)
        {
            if (!Silent)
            {
                Calls.Add("heights");
                Heights.Add(chunkIndex);
            }
        }

        public void UploadColours(int chunkIndex, ReadOnlySpan<PaintColour> colours)
        {
            StaleRegions = Math.Max(StaleRegions, 1);
            if (!Silent)
            {
                Calls.Add("colours");
                Colours.Add((chunkIndex, colours.ToArray()));
            }
        }

        public void CommitUploads()
        {
            if (!Silent)
            {
                Calls.Add("commit");
            }
        }

        // Regions with colour written whose mipmaps are not rebuilt: one for any colour upload, more if a test sets it.
        public int StaleRegions { get; set; }

        public List<int> RefreshRequests { get; } = [];

        public bool HasStaleColourMipmaps => StaleRegions > 0;

        public void RefreshColourMipmaps(int regionsMax)
        {
            StaleRegions = Math.Max(0, StaleRegions - regionsMax);
            if (!Silent)
            {
                RefreshRequests.Add(regionsMax);
            }
        }
    }
}
