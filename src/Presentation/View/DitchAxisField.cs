using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>The sizes of the field of the axes of the ditches.</summary>
/// <param name="SampleMm">Between two samples.</param>
/// <param name="MarginMm">How far from the drawn edge the field keeps its distance.</param>
/// <param name="ToeInsetMaxMm">Most the bank starts inside the drawn edge.</param>
/// <param name="ToeWidthFraction">The same, as a fraction of the width of a narrow ditch.</param>
public readonly record struct DitchAxisSettings(int SampleMm, int MarginMm, int ToeInsetMaxMm, double ToeWidthFraction)
{
    /// <summary>How far inside the drawn edge the bank of a ditch of this width starts.</summary>
    public double ToeMm(int widthMm) => Math.Min(ToeInsetMaxMm, ToeWidthFraction * widthMm);
}

/// <summary>
/// The field of the axes of the ditches, by tiles of one chunk, which holds widths down to 0.2 m. It stands beside
/// <see cref="DitchField"/> until the shader of the ground reads it (obras-hidraulicas 045).
/// </summary>
public sealed class DitchAxisField
{
    private readonly DitchAxisSettings _settings;
    private readonly DitchMirror _mirror;
    private readonly int _chunkSideMm;
    private readonly int _chunksX;
    private readonly Dictionary<int, DitchAxisTile> _tiles = [];
    private readonly Dictionary<long, (int Turn, IReadOnlyList<Mm2> Trace)> _turns = [];
    private readonly DitchAxisRuling _ruling;

    public DitchAxisField(DitchAxisSettings settings, int chunkSideMm, int chunksX, int chunksZ)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(settings.SampleMm, nameof(settings));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(settings.MarginMm, nameof(settings));
        if (chunkSideMm % settings.SampleMm != 0)
        {
            throw new ArgumentException($"A chunk of {chunkSideMm} mm is not whole samples of {settings.SampleMm} mm.");
        }

        (_settings, _chunkSideMm, _chunksX) = (settings, chunkSideMm, chunksX);
        _mirror = new DitchMirror(
            new RoadFieldSettings(chunkSideMm, settings.SampleMm, settings.MarginMm), chunksX, chunksZ);
        // With both edges.
        _ruling = new DitchAxisRuling(settings, (chunkSideMm / settings.SampleMm) + 1);
    }

    /// <summary>Takes the ditches of a publication; without new ones it does nothing and allocates nothing.</summary>
    /// <returns>The chunks whose tile is another or is gone, ascending.</returns>
    public IReadOnlyList<int> Apply(StepPublication publication) => RemakeMarked(_mirror.Apply(publication));

    /// <returns>As <see cref="Apply"/>, for the whole set of ditches there is now.</returns>
    public IReadOnlyList<int> Update(IReadOnlyList<PublishedDitch> ditches) => RemakeMarked(_mirror.Update(ditches));

    /// <returns>Null where no ditch comes near.</returns>
    public DitchAxisTile? TileOf(int chunkIndex) => _tiles.GetValueOrDefault(chunkIndex);

    // Nothing marked is handed back as it came, without reading the ditches.
    private IReadOnlyList<int> RemakeMarked(IReadOnlyList<int> marked) => marked.Count == 0 ? marked : Remake(marked);

    private List<int> Remake(IReadOnlyList<int> marked)
    {
        var shapes = Shapes(_mirror.Ditches);
        var changed = new List<int>(marked.Count);
        foreach (var chunk in marked)
        {
            var tile = _ruling.Make(
                (long)(chunk % _chunksX) * _chunkSideMm, (long)(chunk / _chunksX) * _chunkSideMm, shapes);
            if (tile is not null)
            {
                _tiles[chunk] = tile;
                changed.Add(chunk);
            }
            else if (_tiles.Remove(chunk))
            {
                changed.Add(chunk);
            }
        }

        return changed;
    }

    private List<DitchAxisShape> Shapes(IReadOnlyList<PublishedDitch> ditches)
    {
        var shapes = ditches.Where(ditch => ditch.Faces.Count > 0 && ditch.Trace.Count > 1)
            .OrderBy(ditch => ditch.Id)
            .Select(ditch => new DitchAxisShape(ditch))
            .ToList();
        var ends = shapes
            .SelectMany(shape => new[] { shape.Ditch.Trace[0], shape.Ditch.Trace[^1] })
            .GroupBy(end => end)
            .ToDictionary(group => group.Key, group => group.Count());
        foreach (var shape in shapes)
        {
            shape.Start = EndOf(shape, shape.Ditch.Trace[0], ends, shapes);
            shape.End = EndOf(shape, shape.Ditch.Trace[^1], ends, shapes);
        }

        GiveTurns(shapes);

        return shapes;
    }

    // Round where ditches go on from one another. A branch that ends on another one carries its flat bottom its toe past
    // the axis it joins, and no further than the radius of that one, so as not to show on the other side.
    private DitchAxisEnd EndOf(
        DitchAxisShape shape, Mm2 end, Dictionary<Mm2, int> ends, List<DitchAxisShape> shapes)
    {
        if (ends[end] > 1)
        {
            return new DitchAxisEnd(true, 0);
        }

        var narrowest = double.MaxValue;
        foreach (var other in shapes)
        {
            if (other != shape && other.Covers(end))
            {
                narrowest = Math.Min(narrowest, other.RadiusMm);
            }
        }

        return new DitchAxisEnd(
            false, narrowest < double.MaxValue ? Math.Min(_settings.ToeMm(shape.Ditch.WidthMm), narrowest) : 0);
    }

    // A ditch keeps its turn while its trace is the same: the tiles that a change does not reach stay true. A new one
    // takes the first that none near it has.
    private void GiveTurns(List<DitchAxisShape> shapes)
    {
        var kept = new List<DitchAxisShape>(shapes.Count);
        var fresh = new List<DitchAxisShape>();
        foreach (var shape in shapes)
        {
            if (_turns.TryGetValue(shape.Ditch.Id, out var held) && held.Trace.SequenceEqual(shape.Ditch.Trace))
            {
                shape.Turn = held.Turn;
                kept.Add(shape);
            }
            else
            {
                fresh.Add(shape);
            }
        }

        var reach = 2 * DitchAxisRuling.ReachMm(_settings.SampleMm);
        foreach (var shape in fresh)
        {
            var taken = kept
                .Where(other => shape.ComesWithin(other, shape.RadiusMm + other.RadiusMm + reach, _settings.SampleMm))
                .Select(other => other.Turn)
                .ToHashSet();
            shape.Turn = Enumerable.Range(0, DitchAxisRuling.Turns)
                .FirstOrDefault(turn => !taken.Contains(turn), DitchAxisRuling.Turns - 1);
            kept.Add(shape);
        }

        _turns.Clear();
        foreach (var shape in kept)
        {
            _turns[shape.Ditch.Id] = (shape.Turn, shape.Ditch.Trace);
        }
    }
}
