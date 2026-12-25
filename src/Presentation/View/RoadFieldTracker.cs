using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Presentation.View;

/// <summary>Remembers the drawn sections and says which chunks must have their tile made again.</summary>
public sealed class RoadFieldTracker
{
    private readonly RoadFieldSettings _settings;
    private readonly int _chunksX;
    private readonly int _chunksZ;
    private Dictionary<long, RoadFieldSection> _known = [];

    public RoadFieldTracker(RoadFieldSettings settings, int chunksX, int chunksZ)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(settings.ChunkSideMm);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(chunksX);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(chunksZ);
        (_settings, _chunksX, _chunksZ) = (settings, chunksX, chunksZ);
    }

    /// <returns>The indices (row by row) of the chunks whose tile changed, in ascending order.</returns>
    public IReadOnlyList<int> Update(IEnumerable<RoadFieldSection> sections)
    {
        ArgumentNullException.ThrowIfNull(sections);
        var current = sections.Where(section => section.Kind != RoadFieldKind.None).ToDictionary(section => section.Id);
        var marked = new SortedSet<int>();
        foreach (var (id, section) in current)
        {
            if (!_known.TryGetValue(id, out var before) || !Same(before, section))
            {
                Mark(marked, section);
                if (before is not null)
                {
                    Mark(marked, before);
                }
            }
        }

        foreach (var section in _known.Where(known => !current.ContainsKey(known.Key)).Select(known => known.Value))
        {
            Mark(marked, section);
        }

        _known = current;

        return [.. marked];
    }

    private static bool Same(RoadFieldSection left, RoadFieldSection right) =>
        left.WidthMm == right.WidthMm && left.Kind == right.Kind && left.Axis.SequenceEqual(right.Axis);

    // Segment by segment, with the same test as the tiles: the box of a whole road is mostly ground without it, and each
    // chunk marked in vain would take a place in the capped batch of a frame.
    private void Mark(SortedSet<int> marked, RoadFieldSection section)
    {
        var reach = section.ReachMm(_settings.MarginMm);
        var axis = section.Axis;
        var start = axis[0];
        for (var i = Math.Min(1, axis.Count - 1); i < axis.Count; i++)
        {
            MarkSegment(marked, start, axis[i], reach);
            start = axis[i];
        }
    }

    private void MarkSegment(SortedSet<int> marked, Mm2 start, Mm2 end, long reach)
    {
        long side = _settings.ChunkSideMm;
        var (west, east) = ChunksOf(Math.Min(start.X, end.X) - reach, Math.Max(start.X, end.X) + reach, _chunksX);
        var (north, south) = ChunksOf(Math.Min(start.Z, end.Z) - reach, Math.Max(start.Z, end.Z) + reach, _chunksZ);
        for (var z = north; z <= south; z++)
        {
            for (var x = west; x <= east; x++)
            {
                if (new RoadFieldSquare(x * side, z * side, side).IsReachedBy(start, end, reach))
                {
                    marked.Add((z * _chunksX) + x);
                }
            }
        }
    }

    // A box that ends exactly on the border of a chunk also touches the next one, as the tiles share their border samples.
    private (int First, int Last) ChunksOf(long min, long max, int count) =>
        (ChunkOf(min - 1, count), ChunkOf(max + 1, count));

    private int ChunkOf(long position, int count) =>
        (int)Math.Clamp(Math.Floor((double)position / _settings.ChunkSideMm), 0, count - 1);
}
