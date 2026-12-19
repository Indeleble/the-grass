using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.View;
using Xunit;

namespace TheGrass.Presentation.Tests.View;

// Which dirty chunks reach the render in a frame (ADR-0017 D3).
public class UploadSchedulerTests
{
    private const int ChunksPerSide = 24;
    private const int RegionSide = 8;
    private const int RegionsPerSide = ChunksPerSide / RegionSide;
    private const float ChunkSide = 32f;

    private static readonly UploadLayout Layout = new(ChunksPerSide, ChunksPerSide, RegionSide, ChunkSide);
    private static readonly UploadLimits Limits = new(2, 32, 8, 1);

    // The pivot is the centre of chunk (0, 0).
    private static readonly WorldPoint Pivot = new(16, 16);
    private static readonly WorldPoint Nowhere = new(-1000, -1000);
    private static readonly WorldPoint Everywhere = new(100_000, 100_000);

    private readonly UploadScheduler _scheduler = new(Limits, Layout);

    [Fact]
    public void NextBatch_DirtyChunksInFiveRegions_TakesTwoRegionsAtMost()
    {
        foreach (var region in new[] { 0, 1, 2, 4, 8 })
        {
            MarkInRegion(region, 3);
        }

        var batch = _scheduler.NextBatch(Focus()).ToArray();

        Assert.Equal(2, batch.Select(RegionOf).Distinct().Count());
        Assert.Equal(6, batch.Length);
    }

    [Fact]
    public void NextBatch_MoreDirtyChunksThanTheCap_TakesTheCap()
    {
        MarkInRegion(0, RegionSide * RegionSide);

        Assert.Equal(Limits.UploadsPerFrameMax, _scheduler.NextBatch(Focus()).Length);
    }

    [Fact]
    public void NextBatch_RegionsInView_GoBeforeTheNearerOnesOutOfView()
    {
        _scheduler.MarkDirty(IndexOf(1, 0));
        _scheduler.MarkDirty(IndexOf(0, 1));
        _scheduler.MarkDirty(IndexOf(20, 20));

        var batch = _scheduler.NextBatch(Focus(min: new(600, 600), max: new(700, 700)));

        // The two near chunks tie in distance; the lower index goes first.
        Assert.Equal([IndexOf(20, 20), IndexOf(1, 0), IndexOf(0, 1)], batch.ToArray());
    }

    [Fact]
    public void NextBatch_RegionsInView_GoNearestToThePivotFirst()
    {
        _scheduler.MarkDirty(IndexOf(20, 0));
        _scheduler.MarkDirty(IndexOf(9, 0));
        _scheduler.MarkDirty(IndexOf(23, 23));

        var batch = _scheduler.NextBatch(Focus(min: Nowhere, max: Everywhere));

        Assert.Equal([IndexOf(9, 0), IndexOf(20, 0)], batch.ToArray());
    }

    [Fact]
    public void NextBatch_WithinARegion_ChunksInViewGoFirstThenTheNearest()
    {
        _scheduler.MarkDirty(IndexOf(3, 0));
        _scheduler.MarkDirty(IndexOf(2, 2));
        _scheduler.MarkDirty(IndexOf(1, 0));

        var inView = _scheduler.NextBatch(Focus(min: new(100, 0), max: new(130, 32))).ToArray();
        Assert.Equal([IndexOf(3, 0), IndexOf(1, 0), IndexOf(2, 2)], inView);
    }

    [Fact]
    public void NextBatch_NothingInView_GoesByDistanceToThePivot()
    {
        _scheduler.MarkDirty(IndexOf(3, 0));
        _scheduler.MarkDirty(IndexOf(2, 2));
        _scheduler.MarkDirty(IndexOf(1, 0));

        var batch = _scheduler.NextBatch(Focus());

        Assert.Equal([IndexOf(1, 0), IndexOf(2, 2), IndexOf(3, 0)], batch.ToArray());
    }

    [Fact]
    public void NextBatch_AcrossFramesWithNoNewChanges_SendsEveryDirtyChunkExactlyOnce()
    {
        var dirty = Enumerable.Range(0, ChunksPerSide * ChunksPerSide).Where(chunk => chunk % 3 != 0).ToArray();
        foreach (var chunk in dirty)
        {
            _scheduler.MarkDirty(chunk);
        }

        var sent = new List<int>();
        for (var frame = 0; frame < dirty.Length; frame++)
        {
            sent.AddRange(_scheduler.NextBatch(Focus()).ToArray());
        }

        Assert.Equal(dirty.OrderBy(chunk => chunk), sent.OrderBy(chunk => chunk));
        Assert.Empty(_scheduler.NextBatch(Focus()).ToArray());
    }

    [Fact]
    public void NextBatch_AChunkDirtiedTwiceBeforeItLeaves_LeavesOnce()
    {
        _scheduler.MarkDirty(5);
        _scheduler.MarkDirty(5);

        Assert.Equal([5], _scheduler.NextBatch(Focus()).ToArray());
        Assert.Empty(_scheduler.NextBatch(Focus()).ToArray());
    }

    [Fact]
    public void NextBatch_AChunkDirtiedAgainAfterItLeft_LeavesAgain()
    {
        _scheduler.MarkDirty(5);
        _scheduler.NextBatch(Focus());
        _scheduler.MarkDirty(5);

        Assert.Equal([5], _scheduler.NextBatch(Focus()).ToArray());
    }

    [Fact]
    public void NextBatch_WithNothingDirty_IsEmpty()
    {
        Assert.Empty(_scheduler.NextBatch(Focus()).ToArray());
    }

    [Fact]
    public void NextBatch_SameCallsOnTwoSchedulers_GiveTheSameBatches()
    {
        var other = new UploadScheduler(Limits, Layout);
        foreach (var chunk in new[] { 300, 12, 77, 400, 5, 130 })
        {
            _scheduler.MarkDirty(chunk);
            other.MarkDirty(chunk);
        }

        for (var frame = 0; frame < 3; frame++)
        {
            Assert.Equal(other.NextBatch(Focus()).ToArray(), _scheduler.NextBatch(Focus()).ToArray());
        }
    }

    [Fact]
    public void NextBatch_OnItsWarmPath_AllocatesNothing()
    {
        for (var frame = 0; frame < 3; frame++)
        {
            MarkInRegion(0, 20);
            _ = _scheduler.NextBatch(Focus()).Length;
        }

        MarkInRegion(0, 20);
        var before = GC.GetAllocatedBytesForCurrentThread();
        _ = _scheduler.NextBatch(Focus()).Length;

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    [Theory]
    [InlineData(0, 32)]
    [InlineData(-1, 32)]
    [InlineData(2, 0)]
    [InlineData(2, -5)]
    public void Constructor_ALimitOfZeroOrLess_Throws(int regions, int uploads)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new UploadScheduler(new(regions, uploads, 8, 1), Layout));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(ChunksPerSide * ChunksPerSide)]
    public void MarkDirty_AChunkBeyondTheMap_Throws(int chunk)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _scheduler.MarkDirty(chunk));
    }

    // The real map is 125 chunks a side: regions of 1024 cells (64 chunks) or 2048 (128) reach past it (D125).
    [Theory]
    [InlineData(64)]
    [InlineData(128)]
    public void NextBatch_TheRealMapWithRegionsThatReachPastIt_SendsEveryChunkExactlyOnce(int regionSideChunks)
    {
        const int chunksPerSide = 125;
        var scheduler = new UploadScheduler(Limits, new(chunksPerSide, chunksPerSide, regionSideChunks, ChunkSide));
        var all = Enumerable.Range(0, chunksPerSide * chunksPerSide).ToArray();
        // Marked a frame's worth at a time: sorting a whole region of dirty chunks is quadratic.
        var sent = new List<int>();
        foreach (var chunks in all.Chunk(Limits.UploadsPerFrameMax))
        {
            foreach (var chunk in chunks)
            {
                scheduler.MarkDirty(chunk);
            }

            for (var batch = scheduler.NextBatch(Focus()); batch.Length > 0 && sent.Count <= all.Length; batch = scheduler.NextBatch(Focus()))
            {
                sent.AddRange(batch.ToArray());
            }
        }

        Assert.Equal(all, sent.Order());
    }

    // One region of 4096 dirty chunks (a big works site), the real caps: the work must not grow with the square of them.
    private const int BigRegionSide = 64;

    private static UploadScheduler BigRegionScheduler()
    {
        var scheduler = new UploadScheduler(Limits, new(BigRegionSide, BigRegionSide, BigRegionSide, ChunkSide));
        for (var chunk = 0; chunk < BigRegionSide * BigRegionSide; chunk++)
        {
            scheduler.MarkDirty(chunk);
        }

        return scheduler;
    }

    [Fact]
    public void NextBatch_ARegionOf4096DirtyChunks_RanksEachChunkAFewTimesAtMost()
    {
        var scheduler = BigRegionScheduler();
        const int dirty = BigRegionSide * BigRegionSide;

        _ = scheduler.NextBatch(Focus()).Length;

        Assert.True(scheduler.RankEvaluations <= 2L * dirty, $"{scheduler.RankEvaluations} rank evaluations for {dirty} dirty chunks");
    }

    [Fact]
    public void NextBatch_ARegionOf4096DirtyChunks_TakesTheNearestToThePivotInOrder()
    {
        var scheduler = BigRegionScheduler();

        var batch = scheduler.NextBatch(Focus()).ToArray();

        // Nothing is in view, so it goes by distance to the pivot (chunk 0,0), ties by index.
        var expected = Enumerable.Range(0, BigRegionSide * BigRegionSide)
            .OrderBy(chunk => ((chunk % BigRegionSide) * (chunk % BigRegionSide)) + ((chunk / BigRegionSide) * (chunk / BigRegionSide)))
            .ThenBy(chunk => chunk)
            .Take(Limits.UploadsPerFrameMax)
            .ToArray();
        Assert.Equal(expected, batch);
    }

    [Fact]
    public void NextBatch_ARegionOf4096DirtyChunksOnceWarm_AllocatesNothing()
    {
        var scheduler = BigRegionScheduler();
        _ = scheduler.NextBatch(Focus()).Length;
        _ = scheduler.NextBatch(Focus()).Length;

        var before = GC.GetAllocatedBytesForCurrentThread();
        _ = scheduler.NextBatch(Focus()).Length;

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    // CA-H037-1-2: eight batches' worth of ranks at most for the first frame, wherever the pivot is.
    [Theory]
    [InlineData(1024f, 1024f)]
    [InlineData(0f, 1024f)]
    [InlineData(2047f, 2047f)]
    [InlineData(-5000f, 1024f)]
    [InlineData(9000f, 9000f)]
    public void NextBatch_FirstFrameOfARegionOf4096DirtyChunks_RanksAtMostEightBatchesWorth(float pivotX, float pivotZ)
    {
        var scheduler = BigRegionScheduler();

        _ = scheduler.NextBatch(new(new(pivotX, pivotZ), Nowhere, Nowhere)).Length;

        var cap = 8L * Limits.UploadsPerFrameMax;
        Assert.True(scheduler.RankEvaluations <= cap, $"Expected <= {cap} rank evaluations, actual {scheduler.RankEvaluations}");
    }

    [Fact]
    public void NextBatch_ScatteredDirtyChunks_NeverRanksMoreThanOncePerDirtyChunk()
    {
        var scheduler = new UploadScheduler(Limits, new(BigRegionSide, BigRegionSide, BigRegionSide, ChunkSide));
        var dirty = Enumerable.Range(0, BigRegionSide * BigRegionSide).Where(chunk => chunk % 37 == 0).ToArray();
        foreach (var chunk in dirty)
        {
            scheduler.MarkDirty(chunk);
        }

        _ = scheduler.NextBatch(Focus()).Length;

        Assert.True(scheduler.RankEvaluations <= dirty.Length, $"{scheduler.RankEvaluations} ranks for {dirty.Length} dirty chunks");
    }

    // CA-H037-1-3
    [Fact]
    public void NextBatch_ARegionOf4096DirtyChunks_EmptiesInExactlyTheFramesTheCapAsks()
    {
        var scheduler = BigRegionScheduler();
        var frames = 0;
        var sent = new HashSet<int>();

        for (var batch = scheduler.NextBatch(Focus()); batch.Length > 0; batch = scheduler.NextBatch(Focus()))
        {
            frames++;
            foreach (var chunk in batch)
            {
                Assert.True(sent.Add(chunk), $"chunk {chunk} left twice");
            }
        }

        Assert.Equal(BigRegionSide * BigRegionSide / Limits.UploadsPerFrameMax, frames);
        Assert.Equal(BigRegionSide * BigRegionSide, sent.Count);
        Assert.Equal(0, scheduler.DirtyCount);
    }

    [Fact]
    public void NextBatch_DirtyChunksInSeveralRegions_EmptyWithinTheBoundOfBothCaps()
    {
        var regions = new[] { 0, 1, 2, 4, 8 };
        foreach (var region in regions)
        {
            MarkInRegion(region, 20);
        }

        var frames = 0;
        while (_scheduler.NextBatch(Focus()).Length > 0)
        {
            frames++;
        }

        var bound = ((regions.Length * 20) + Limits.UploadsPerFrameMax - 1) / Limits.UploadsPerFrameMax
            + ((regions.Length + Limits.RegionsPerFrameMax - 1) / Limits.RegionsPerFrameMax);
        Assert.InRange(frames, 1, bound);
    }

    [Fact]
    public void DirtyCount_FollowsEveryChunkMarkedAndSent()
    {
        MarkInRegion(0, 40);
        _scheduler.MarkDirty(IndexOf(0, 0));
        Assert.Equal(40, _scheduler.DirtyCount);

        var remaining = 40;
        while (_scheduler.NextBatch(Focus()).Length > 0)
        {
            Assert.True(_scheduler.DirtyCount < remaining);
            remaining = _scheduler.DirtyCount;
        }

        Assert.Equal(0, _scheduler.DirtyCount);
    }

    [Fact]
    public void DirtyCount_AfterEachBatch_IsWhatIsLeft()
    {
        MarkInRegion(0, 50);

        var batch = _scheduler.NextBatch(Focus());

        Assert.Equal(50 - batch.Length, _scheduler.DirtyCount);
    }

    [Fact]
    public void NextBatch_ARegionOf4096DirtyChunksWithTheBoxOverAPart_AllocatesNothingOnceWarm()
    {
        var scheduler = BigRegionScheduler();
        var focus = new UploadFocus(new(1000, 1000), new(900, 900), new(1500, 1500));
        _ = scheduler.NextBatch(focus).Length;
        _ = scheduler.NextBatch(focus).Length;

        var before = GC.GetAllocatedBytesForCurrentThread();
        _ = scheduler.NextBatch(focus).Length;

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    // A region cut short by the east edge must not read on into the first chunks of the next row.
    [Fact]
    public void NextBatch_ARegionCutByTheEastEdge_DoesNotTakeChunksOfTheNextRow()
    {
        const int chunksPerSide = 125;
        var scheduler = new UploadScheduler(new(1, 32, 8, 1), new(chunksPerSide, chunksPerSide, 64, ChunkSide));
        var eastEdge = chunksPerSide - 1;
        scheduler.MarkDirty(eastEdge);
        scheduler.MarkDirty(chunksPerSide);
        var pivot = new WorldPoint(chunksPerSide * ChunkSide, 0);

        var batch = scheduler.NextBatch(new(pivot, Nowhere, Nowhere));

        Assert.Equal([eastEdge], batch.ToArray());
    }

    private static UploadFocus Focus(WorldPoint? min = null, WorldPoint? max = null) =>
        new(Pivot, min ?? Nowhere, max ?? Nowhere);

    private static int IndexOf(int x, int z) => (z * ChunksPerSide) + x;

    private static int RegionOf(int chunk) =>
        (chunk / ChunksPerSide / RegionSide * RegionsPerSide) + (chunk % ChunksPerSide / RegionSide);

    // The first chunks of a region, in index order.
    private void MarkInRegion(int region, int count)
    {
        var firstX = region % RegionsPerSide * RegionSide;
        var firstZ = region / RegionsPerSide * RegionSide;
        for (var n = 0; n < count; n++)
        {
            _scheduler.MarkDirty(IndexOf(firstX + (n % RegionSide), firstZ + (n / RegionSide)));
        }
    }
}
