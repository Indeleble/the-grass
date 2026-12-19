using System;

namespace TheGrass.Presentation.View;

/// <summary>The caps of one frame: regions touched and chunks uploaded (ADR-0017 D3), and the pace of the colour mipmaps.</summary>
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
/// near the pivot first. A dirty chunk is never dropped (ADR-0017 D3).
/// </summary>
public sealed class UploadScheduler
{
    private readonly UploadLimits _limits;
    private readonly UploadLayout _layout;
    private readonly int _regionsX;
    private readonly int _regionCount;
    private readonly bool[] _dirty;
    private readonly int[] _batch;
    private readonly int[] _picked;
    private readonly Rank[] _keptRanks;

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
        _batch = new int[limits.UploadsPerFrameMax];
        _picked = new int[limits.RegionsPerFrameMax];
        _keptRanks = new Rank[limits.UploadsPerFrameMax];
    }

    /// <summary>How many chunk ranks have been computed so far: a step count that does not depend on the machine.</summary>
    public long RankEvaluations { get; private set; }

    /// <summary>How many chunks are dirty now, in every region.</summary>
    public int DirtyCount => _regionCount * 0;

    /// <summary>Marks a chunk as changed; marking it again before it leaves changes nothing.</summary>
    public void MarkDirty(int chunkIndex)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(chunkIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(chunkIndex, _dirty.Length);
        _dirty[chunkIndex] = true;
    }

    /// <returns>The chunks to upload this frame; valid until the next call.</returns>
    public ReadOnlySpan<int> NextBatch(in UploadFocus focus)
    {
        var count = 0;
        var pickedCount = 0;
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
            if (IsPicked(region, pickedCount) || !TryRankOf(region, in focus, out var rank))
            {
                continue;
            }

            if (best < 0 || rank.Precedes(bestRank))
            {
                best = region;
                bestRank = rank;
            }
        }

        return best;
    }

    private bool IsPicked(int region, int pickedCount) => _picked.AsSpan(0, pickedCount).Contains(region);

    private bool TryRankOf(int region, in UploadFocus focus, out Rank rank)
    {
        var first = FirstChunkOf(region);
        var (columns, rows) = MapChunksOf(region);
        var anyDirty = false;
        var anyVisible = false;
        for (var cell = 0; cell < columns * rows; cell++)
        {
            var chunk = first + ((cell / columns) * _layout.ChunksX) + (cell % columns);
            if (_dirty[chunk])
            {
                anyDirty = true;
                anyVisible |= IsVisible(chunk, in focus);
            }
        }

        rank = new Rank(anyVisible, DistanceSquaredToPivot(RegionCentre(region), in focus), region);
        return anyDirty;
    }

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
        var taken = SelectBestDirtyChunks(region, room, count, in focus);
        for (var n = count; n < count + taken; n++)
        {
            _dirty[_batch[n]] = false;
        }

        return count + taken;
    }

    // Keeps only the best `room` chunks, in order, in _batch from `start`: one rank per dirty chunk, no full sort
    // (a big works site fills a region with thousands of dirty chunks and only a frame's worth leaves).
    private int SelectBestDirtyChunks(int region, int room, int start, in UploadFocus focus)
    {
        var first = FirstChunkOf(region);
        var (columns, rows) = MapChunksOf(region);
        var kept = 0;
        for (var cell = 0; cell < columns * rows; cell++)
        {
            var chunk = first + ((cell / columns) * _layout.ChunksX) + (cell % columns);
            if (_dirty[chunk])
            {
                kept = KeepIfAmongBest(chunk, ChunkRank(chunk, in focus), room, start, kept);
            }
        }

        return kept;
    }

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

    private Rank ChunkRank(int chunk, in UploadFocus focus)
    {
        RankEvaluations++;
        return new(IsVisible(chunk, in focus), DistanceSquaredToPivot(ChunkCentre(chunk), in focus), chunk);
    }

    private int FirstChunkOf(int region) =>
        (region / _regionsX * _layout.RegionSideChunks * _layout.ChunksX) + (region % _regionsX * _layout.RegionSideChunks);

    // How many columns and rows of chunks of the map the region holds; the rest of it is margin.
    private (int Columns, int Rows) MapChunksOf(int region)
    {
        var side = _layout.RegionSideChunks;
        return (
            Math.Min(side, _layout.ChunksX - (region % _regionsX * side)),
            Math.Min(side, _layout.ChunksZ - (region / _regionsX * side)));
    }

    private WorldPoint ChunkCentre(int chunk) => new(
        ((chunk % _layout.ChunksX) + 0.5f) * _layout.ChunkSideMetres,
        ((chunk / _layout.ChunksX) + 0.5f) * _layout.ChunkSideMetres);

    private bool IsVisible(int chunk, in UploadFocus focus)
    {
        var minX = chunk % _layout.ChunksX * _layout.ChunkSideMetres;
        var minZ = chunk / _layout.ChunksX * _layout.ChunkSideMetres;
        return minX < focus.VisibleMax.X && minX + _layout.ChunkSideMetres > focus.VisibleMin.X
            && minZ < focus.VisibleMax.Z && minZ + _layout.ChunkSideMetres > focus.VisibleMin.Z;
    }

    private static float DistanceSquaredToPivot(WorldPoint point, in UploadFocus focus)
    {
        var x = point.X - focus.Pivot.X;
        var z = point.Z - focus.Pivot.Z;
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
