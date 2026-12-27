using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Tests.Support;
using TheGrass.Presentation.Tests.View;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Publication;
using Xunit;
using static TheGrass.Presentation.Tests.View.ViewFakes;

namespace TheGrass.Presentation.Tests.Terrain;

// What of the relief replica reaches the drawn terrain in each frame (ADR-0017 D3).
public class TerrainUploadPumpTests
{
    private const int ChunksPerSide = 24;
    private const int ChunkCount = ChunksPerSide * ChunksPerSide;
    private const int RegionSide = 8;

    private static readonly LayerId Heights = new(1);
    private static readonly LayerId Other = new(2);
    private static readonly UploadLayout Layout = new(ChunksPerSide, ChunksPerSide, RegionSide, 32f);
    private static readonly UploadLimits Limits = new(2, 32, 8, 1);
    private static readonly UploadFocus Focus = new(new(16, 16), new(0, 0), new(100_000, 100_000));

    private readonly FakeGrid<int> _grid = new(Heights, ChunkCount);
    private readonly FakeGrid<int> _other = new(Other, ChunkCount);
    private readonly MirrorLayer<int> _relief = new(Heights, ChunkCount);
    private readonly ViewMirror _mirror;
    private readonly TerrainUploadPump _queue;
    private readonly RecordingTarget _target = new();
    private long _step;

    public TerrainUploadPumpTests()
    {
        _mirror = new ViewMirror(_relief, new MirrorLayer<int>(Other, ChunkCount));
        _queue = new TerrainUploadPump(_relief, Limits, Layout);
        _mirror.ChunkApplied += _queue.OnChunkApplied;
    }

    [Fact]
    public void UploadFrame_DirtyChunksInFiveRegions_TouchesTwoRegions()
    {
        Publish(_grid, [.. Enumerable.Range(0, 5).Select(FirstChunkOfRegion)], value: 7);

        _queue.UploadFrame(Focus, _target);

        Assert.Equal(2, _target.Uploads.Select(upload => RegionOf(upload.Chunk)).Distinct().Count());
    }

    [Fact]
    public void UploadFrame_AWholeRegionDirty_UploadsTheCapOfChunks()
    {
        Publish(_grid, ChunksOfRegion(0), value: 7);

        var uploaded = _queue.UploadFrame(Focus, _target);

        Assert.Equal(32, uploaded);
        Assert.Equal(32, _target.Uploads.Count);
    }

    [Fact]
    public void UploadFrame_OverManyFrames_UploadsEveryDirtyChunkExactlyOnce()
    {
        Publish(_grid, [.. Enumerable.Range(0, ChunkCount)], value: 7);

        while (_queue.UploadFrame(Focus, _target) > 0)
        {
        }

        Assert.Equal(Enumerable.Range(0, ChunkCount), _target.Uploads.Select(upload => upload.Chunk).Order());
    }

    [Fact]
    public void UploadFrame_WithChunks_CommitsOnceAfterTheLastOfThem()
    {
        Publish(_grid, [0, 1, 2], value: 7);

        _queue.UploadFrame(Focus, _target);

        Assert.Equal(["upload", "upload", "upload", "commit"], _target.Calls);
    }

    [Fact]
    public void UploadFrame_WithNothingDirty_DoesNotCommit()
    {
        var uploaded = _queue.UploadFrame(Focus, _target);

        Assert.Equal(0, uploaded);
        Assert.Empty(_target.Calls);
    }

    [Fact]
    public void UploadFrame_AChunkEditedAgainWhileItWaits_UploadsItOnceWithTheNewestHeights()
    {
        Publish(_grid, [5], value: 7);
        Publish(_grid, [5], value: 9);

        _queue.UploadFrame(Focus, _target);

        Assert.Equal([(5, 9)], _target.Uploads);
    }

    [Fact]
    public void UploadFrame_AChunkOfAnotherLayer_IsNotUploaded()
    {
        Publish(_other, [5], value: 7);

        _queue.UploadFrame(Focus, _target);

        Assert.Empty(_target.Calls);
    }

    [Fact]
    public void Clear_AfterTheWholeReplicaWasBuilt_LeavesNothingToUpload()
    {
        Publish(_grid, [.. Enumerable.Range(0, ChunkCount)], value: 7);

        _queue.Clear();

        Assert.Equal(0, _queue.UploadFrame(Focus, _target));
    }

    [Fact]
    public void Clear_ThenANewEdit_UploadsOnlyThatChunk()
    {
        Publish(_grid, [.. Enumerable.Range(0, ChunkCount)], value: 7);
        _queue.Clear();

        Publish(_grid, [40], value: 9);
        _queue.UploadFrame(Focus, _target);

        Assert.Equal([(40, 9)], _target.Uploads);
    }

    [Fact]
    public void UploadFrame_InTheSteadyState_AllocatesNothing()
    {
        var silent = new SilentTarget();
        Publish(_grid, [.. Enumerable.Range(0, ChunkCount)], value: 7);
        _queue.UploadFrame(Focus, silent);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var uploaded = _queue.UploadFrame(Focus, silent);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(uploaded > 0);
        Assert.Equal(0, allocated);
    }

    // The measured scene of render 030: 2048 cells a side, 4 regions, 32 chunks edited per frame in 2 regions.
    [Fact]
    public void UploadFrame_TheMeasuredSceneOverSixHundredFrames_AllocatesNothingOutsideTheTarget() =>
        Assert.Equal(0, AllocationWindows.Smallest(BytesOfTheMeasuredScene));

    private long BytesOfTheMeasuredScene()
    {
        const int chunksPerSide = 128;
        const int regionSide = 64;
        const int frames = 600;
        var relief = new MirrorLayer<int>(Heights, chunksPerSide * chunksPerSide);
        var pump = new TerrainUploadPump(relief, Limits, new(chunksPerSide, chunksPerSide, regionSide, 32f));
        var silent = new SilentTarget();
        MarkSixteenInEachOfTwoRegions(pump, frame: -1);
        pump.UploadFrame(Focus, silent);

        var uploaded = 0;
        var allocated = 0L;
        for (var frame = 0; frame < frames; frame++)
        {
            MarkSixteenInEachOfTwoRegions(pump, frame);
            var before = GC.GetAllocatedBytesForCurrentThread();
            uploaded += pump.UploadFrame(Focus, silent);
            allocated += GC.GetAllocatedBytesForCurrentThread() - before;
        }

        Assert.Equal(frames * Limits.UploadsPerFrameMax, uploaded);
        return allocated;

        static void MarkSixteenInEachOfTwoRegions(TerrainUploadPump pump, int frame)
        {
            var row = (frame + regionSide) % regionSide * chunksPerSide;
            for (var column = 0; column < 16; column++)
            {
                pump.OnChunkApplied(Heights, row + column);
                pump.OnChunkApplied(Heights, row + column + regionSide);
            }
        }
    }

    [Fact]
    public void Constructor_AReliefThatDoesNotMatchTheLayout_Throws()
    {
        Assert.Throws<ArgumentException>(() => new TerrainUploadPump(new MirrorLayer<int>(Heights, 4), Limits, Layout));
    }

    // The real valley (D125): 125 chunks a side, drawn over regions that reach 48 cells past it.
    [Theory]
    [InlineData(1024)]
    [InlineData(2048)]
    public void UploadFrame_TheRealMap_WritesEveryChunkAndItsMarginInsideTheRenderGrid(int regionSizeCells)
    {
        const int chunkSide = 16;
        const int mapCells = 2000;
        const int chunksPerSide = mapCells / chunkSide;
        var relief = new MirrorLayer<int>(Heights, chunksPerSide * chunksPerSide);
        var pump = new TerrainUploadPump(relief, Limits, new(chunksPerSide, chunksPerSide, regionSizeCells / chunkSide, 32f));
        var target = new GridTarget(new TerrainRenderGrid(new(mapCells, mapCells, chunkSide, 2f), regionSizeCells), regionSizeCells);
        // Marked a frame's worth at a time: sorting a whole region of dirty chunks is quadratic.
        var uploaded = 0;
        foreach (var chunks in Enumerable.Range(0, relief.ChunkCount).Chunk(Limits.UploadsPerFrameMax))
        {
            foreach (var chunk in chunks)
            {
                pump.OnChunkApplied(Heights, chunk);
            }

            for (var frame = pump.UploadFrame(Focus, target); frame > 0 && uploaded <= relief.ChunkCount; frame = pump.UploadFrame(Focus, target))
            {
                uploaded += frame;
            }
        }

        Assert.Equal(relief.ChunkCount, uploaded);
        Assert.Equal(128 * 128, target.Blocks);
        Assert.InRange(target.MostRegionsInACommit, 1, Limits.RegionsPerFrameMax);
    }

    private void Publish(FakeGrid<int> grid, int[] chunks, int value)
    {
        _step++;
        foreach (var chunk in chunks)
        {
            grid.Edit(_step, chunk, cell: 0, value);
        }

        var registry = Registry(grid.Publish);
        registry.Publish(ContextOf(_step));
        _mirror.Apply(Take(registry.View));
    }

    private static int FirstChunkOfRegion(int region) =>
        (region / 3 * RegionSide * ChunksPerSide) + (region % 3 * RegionSide);

    private static int[] ChunksOfRegion(int region) =>
        [.. Enumerable.Range(0, RegionSide * RegionSide)
            .Select(cell => FirstChunkOfRegion(region) + (cell / RegionSide * ChunksPerSide) + (cell % RegionSide))];

    private static int RegionOf(int chunk) => (chunk / ChunksPerSide / RegionSide * 3) + (chunk % ChunksPerSide / RegionSide);

    private sealed class RecordingTarget : ITerrainUploadTarget
    {
        public List<string> Calls { get; } = [];

        public List<(int Chunk, int FirstHeight)> Uploads { get; } = [];

        public void UploadChunk(int chunkIndex, ReadOnlySpan<int> heights)
        {
            Calls.Add("upload");
            Uploads.Add((chunkIndex, heights[0]));
        }

        public void CommitUploads() => Calls.Add("commit");
    }

    // Writes as the terrain adapter does: the blocks of each chunk, its margin included.
    private sealed class GridTarget(TerrainRenderGrid grid, int regionSizeCells) : ITerrainUploadTarget
    {
        private readonly HashSet<(int X, int Z)> _touched = [];
        private readonly int[] _block = new int[256];

        public int Blocks { get; private set; }

        public int MostRegionsInACommit { get; private set; }

        public void UploadChunk(int chunkIndex, ReadOnlySpan<int> heights)
        {
            for (var ordinal = 0; ordinal < grid.BlockCountOf(chunkIndex); ordinal++)
            {
                var block = grid.BlockOf(chunkIndex, ordinal);
                Assert.InRange(block.RegionX, 0, grid.RegionsX - 1);
                Assert.InRange(block.RegionZ, 0, grid.RegionsZ - 1);
                Assert.InRange(block.CellX, 0, regionSizeCells - 16);
                Assert.InRange(block.CellZ, 0, regionSizeCells - 16);
                grid.FillBlock(chunkIndex, in block, heights, _block);
                _touched.Add((block.RegionX, block.RegionZ));
                Blocks++;
            }
        }

        public void CommitUploads()
        {
            MostRegionsInACommit = Math.Max(MostRegionsInACommit, _touched.Count);
            _touched.Clear();
        }
    }

    private sealed class SilentTarget : ITerrainUploadTarget
    {
        public void UploadChunk(int chunkIndex, ReadOnlySpan<int> heights)
        {
        }

        public void CommitUploads()
        {
        }
    }
}
