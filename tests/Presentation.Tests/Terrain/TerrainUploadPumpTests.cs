using System;
using System.Collections.Generic;
using System.Linq;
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
    private static readonly UploadLimits Limits = new(2, 32);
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

    [Fact]
    public void Constructor_AReliefThatDoesNotMatchTheLayout_Throws()
    {
        Assert.Throws<ArgumentException>(() => new TerrainUploadPump(new MirrorLayer<int>(Heights, 4), Limits, Layout));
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
