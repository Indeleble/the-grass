using System;

namespace TheGrass.Presentation.View;

/// <summary>The caps of one frame: regions touched and chunks uploaded (ADR-0017 D3), and the pace of the colour mipmaps.</summary>
/// <param name="RegionsPerFrameMax">Most regions one frame touches.</param>
/// <param name="UploadsPerFrameMax">Most chunks one frame uploads, in all its regions.</param>
/// <param name="ColourMipmapIntervalFrames">One frame in this many, with mipmaps pending, goes to them (story 037-2).</param>
/// <param name="ColourMipmapRegionsPerFrameMax">Most regions whose colour mipmaps one such frame rebuilds (story 037-2).</param>
public readonly record struct UploadLimits(
    int RegionsPerFrameMax,
    int UploadsPerFrameMax,
    int ColourMipmapIntervalFrames,
    int ColourMipmapRegionsPerFrameMax);

/// <summary>How chunks group into regions, and how big a chunk is on the ground.</summary>
public readonly record struct UploadLayout(int ChunksX, int ChunksZ, int RegionSideChunks, float ChunkSideMetres);

/// <summary>What the camera sees, as flat data: the pivot and the box of ground in view.</summary>
public readonly record struct UploadFocus(WorldPoint Pivot, WorldPoint VisibleMin, WorldPoint VisibleMax);

/// <summary>
/// Chooses which dirty chunks go to the render each frame: at most so many regions and chunks, what is in view and
/// near the pivot first. A dirty chunk is never dropped (ADR-0017 D3). It does not walk every dirty chunk: each region
/// counts its own, and the best chunks of the chosen one are found ring by ring from the pivot (story 037-1).
/// </summary>
public sealed partial class UploadScheduler
{
    private readonly UploadLimits _limits;
    private readonly UploadLayout _layout;
    private readonly int _regionsX;
    private readonly int _regionCount;
    private readonly bool[] _dirty;
    private readonly int[] _dirtyInRegion;
    private readonly int[] _batch;
    private readonly int[] _picked;
    private readonly Rank[] _keptRanks;
    private int _dirtyTotal;
    private Area _visible;

    public UploadScheduler(UploadLimits limits, UploadLayout layout)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limits.RegionsPerFrameMax, nameof(limits));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limits.UploadsPerFrameMax, nameof(limits));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(layout.RegionSideChunks, nameof(layout));

        _limits = limits;
        _layout = layout;
        // The regions are those of the render grid: the last ones may reach past the map (D125).
        _regionsX = TerrainRenderGrid.RegionsToCover(layout.ChunksX, layout.RegionSideChunks);
        _regionCount = _regionsX * TerrainRenderGrid.RegionsToCover(layout.ChunksZ, layout.RegionSideChunks);
        _dirty = new bool[layout.ChunksX * layout.ChunksZ];
        _dirtyInRegion = new int[_regionCount];
        _batch = new int[limits.UploadsPerFrameMax];
        _picked = new int[limits.RegionsPerFrameMax];
        _keptRanks = new Rank[limits.UploadsPerFrameMax];
    }

    /// <summary>How many chunk ranks have been computed so far: a step count that does not depend on the machine.</summary>
    public long RankEvaluations { get; private set; }

    /// <summary>How many chunks are dirty now, in every region.</summary>
    public int DirtyCount => _dirtyTotal;

    /// <summary>Marks a chunk as changed; marking it again before it leaves changes nothing.</summary>
    public void MarkDirty(int chunkIndex)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(chunkIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(chunkIndex, _dirty.Length);
        if (_dirty[chunkIndex])
        {
            return;
        }

        _dirty[chunkIndex] = true;
        _dirtyInRegion[RegionOfChunk(chunkIndex)]++;
        _dirtyTotal++;
    }

    /// <returns>The chunks to upload this frame; valid until the next call.</returns>
    public ReadOnlySpan<int> NextBatch(in UploadFocus focus)
    {
        var count = 0;
        var pickedCount = 0;
        if (_dirtyTotal > 0)
        {
            _visible = VisibleArea(in focus);
        }

        while (pickedCount < _limits.RegionsPerFrameMax && count < _limits.UploadsPerFrameMax)
        {
            var region = BestRegion(in focus, pickedCount);
            if (region < 0)
            {
                break;
            }

            _picked[pickedCount++] = region;
            count = TakeChunksOf(region, in focus, count);
        }

        return _batch.AsSpan(0, count);
    }

    // The region that goes next: in view before out of view, then nearest to the pivot, then lowest index.
    private int BestRegion(in UploadFocus focus, int pickedCount)
    {
        var best = -1;
        var bestRank = default(Rank);
        for (var region = 0; region < _regionCount; region++)
        {
            if (_dirtyInRegion[region] == 0 || IsPicked(region, pickedCount))
            {
                continue;
            }

            var inView = HasDirtyIn(AreaOf(region).Intersect(_visible));
            var rank = new Rank(inView, DistanceSquaredToPivot(RegionCentre(region), focus.Pivot), region);
            if (best < 0 || rank.Precedes(bestRank))
            {
                best = region;
                bestRank = rank;
            }
        }

        return best;
    }

    private bool IsPicked(int region, int pickedCount) => _picked.AsSpan(0, pickedCount).Contains(region);

    private WorldPoint RegionCentre(int region)
    {
        var side = _layout.RegionSideChunks;
        return new WorldPoint(
            ((region % _regionsX * side) + (side / 2f)) * _layout.ChunkSideMetres,
            ((region / _regionsX * side) + (side / 2f)) * _layout.ChunkSideMetres);
    }

    private int TakeChunksOf(int region, in UploadFocus focus, int count)
    {
        var room = _limits.UploadsPerFrameMax - count;
        var taken = SelectBestDirtyChunks(region, room, count, focus.Pivot);
        for (var n = count; n < count + taken; n++)
        {
            Clean(_batch[n]);
        }

        return count + taken;
    }

    private void Clean(int chunk)
    {
        _dirty[chunk] = false;
        _dirtyInRegion[RegionOfChunk(chunk)]--;
        _dirtyTotal--;
    }

    private int RegionOfChunk(int chunk) =>
        (chunk / _layout.ChunksX / _layout.RegionSideChunks * _regionsX) + (chunk % _layout.ChunksX / _layout.RegionSideChunks);

    private int KeepIfAmongBest(int chunk, Rank rank, int room, int start, int kept)
    {
        if (kept == room && !rank.Precedes(_keptRanks[kept - 1]))
        {
            return kept;
        }

        var slot = kept < room ? kept : kept - 1;
        while (slot > 0 && rank.Precedes(_keptRanks[slot - 1]))
        {
            _keptRanks[slot] = _keptRanks[slot - 1];
            _batch[start + slot] = _batch[start + slot - 1];
            slot--;
        }

        _keptRanks[slot] = rank;
        _batch[start + slot] = chunk;
        return kept < room ? kept + 1 : kept;
    }

    private Rank ChunkRank(int chunk, bool inView, WorldPoint pivot)
    {
        RankEvaluations++;
        return new(inView, DistanceSquaredToPivot(ChunkCentre(chunk), pivot), chunk);
    }

    private WorldPoint ChunkCentre(int chunk) => new(
        ((chunk % _layout.ChunksX) + 0.5f) * _layout.ChunkSideMetres,
        ((chunk / _layout.ChunksX) + 0.5f) * _layout.ChunkSideMetres);

    private static float DistanceSquaredToPivot(WorldPoint point, WorldPoint pivot)
    {
        var x = point.X - pivot.X;
        var z = point.Z - pivot.Z;
        return (x * x) + (z * z);
    }

    // What decides the order of two things of the same kind: sight, then distance to the pivot, then index.
    private readonly record struct Rank(bool InView, float DistanceSquared, int Index)
    {
        public bool Precedes(Rank other)
        {
            if (InView != other.InView)
            {
                return InView;
            }

            return DistanceSquared != other.DistanceSquared
                ? DistanceSquared < other.DistanceSquared
                : Index < other.Index;
        }
    }
}
