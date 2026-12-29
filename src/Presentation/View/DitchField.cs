using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>
/// The field of the ditches, by tiles of one chunk: the signed distance to the drawn edge of each, half its width from
/// its trace, and the bed along it. It comes from the published traces and not from the cells, as a ditch digs none. It
/// remakes only the tiles that a change of the ditches reaches.
/// </summary>
public sealed class DitchField : IDugTileSource
{
    private readonly DugFieldSettings _settings;
    private readonly DitchMirror _mirror;
    private readonly int _chunkSideMm;
    private readonly int _chunksX;
    private readonly Dictionary<int, DugFieldTile> _tiles = [];
    private readonly DugRuling _ruling;
    private readonly DitchNearest _nearest;

    public DitchField(DugFieldSettings settings, int chunkSideMm, int chunksX, int chunksZ)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(settings.SampleMm, nameof(settings));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(settings.MarginMm, nameof(settings));
        if (chunkSideMm % settings.SampleMm != 0)
        {
            throw new ArgumentException($"A chunk of {chunkSideMm} mm is not whole samples of {settings.SampleMm} mm.");
        }

        (_settings, _chunkSideMm, _chunksX) = (settings, chunkSideMm, chunksX);
        // One sample more: a tile also reads the ring around it.
        _mirror = new DitchMirror(
            new RoadFieldSettings(chunkSideMm, settings.SampleMm, settings.MarginMm + settings.SampleMm), chunksX, chunksZ);
        _ruling = new DugRuling(SamplesPerSide, settings);
        // With the ring of the ruling.
        _nearest = new DitchNearest(SamplesPerSide + 2);
    }

    // With both edges.
    private int SamplesPerSide => (_chunkSideMm / _settings.SampleMm) + 1;

    /// <summary>Takes the ditches of a publication; without new ones it does nothing and allocates nothing.</summary>
    /// <returns>The chunks whose tile is another or is gone, ascending.</returns>
    public IReadOnlyList<int> Apply(StepPublication publication) => RemakeMarked(_mirror.Apply(publication));

    /// <returns>As <see cref="Apply"/>, for the whole set of ditches there is now.</returns>
    public IReadOnlyList<int> Update(IReadOnlyList<PublishedDitch> ditches) => RemakeMarked(_mirror.Update(ditches));

    /// <returns>The tile of a chunk; null where no ditch comes near.</returns>
    public DugFieldTile? TileOf(int chunkIndex) => _tiles.GetValueOrDefault(chunkIndex);

    // Nothing marked is handed back as it came, without reading the ditches.
    private IReadOnlyList<int> RemakeMarked(IReadOnlyList<int> marked) => marked.Count == 0 ? marked : Remake(marked);

    private List<int> Remake(IReadOnlyList<int> marked)
    {
        var shapes = Shapes(_mirror.Ditches);
        var changed = new List<int>(marked.Count);
        foreach (var chunk in marked)
        {
            if (Generate(chunk, shapes) is { } tile)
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

    private List<DitchShape> Shapes(IReadOnlyList<PublishedDitch> ditches)
    {
        var drawn = ditches.Where(ditch => ditch.Faces.Count > 0 && ditch.Trace.Count > 1).ToList();
        var ends = drawn
            .SelectMany(ditch => new[] { ditch.Trace[0], ditch.Trace[^1] })
            .GroupBy(end => end)
            .ToDictionary(group => group.Key, group => group.Count());
        // Who covers an end does not depend on how the ends of the other one are.
        var bands = drawn.ConvertAll(ditch => new DitchShape(ditch, null, null));

        return [.. drawn.Select(ditch => new DitchShape(
            ditch, CapMm(ditch.Id, ditch.Trace[0], ends, bands), CapMm(ditch.Id, ditch.Trace[^1], ends, bands)))];
    }

    // Round where ditches go on from one another. A branch that ends on another one carries its flat bottom as far as
    // the trace it joins, which is the toe further than a free end; a free end rises to the ground there.
    private int? CapMm(long id, Mm2 end, Dictionary<Mm2, int> ends, List<DitchShape> bands)
    {
        if (ends[end] > 1)
        {
            return null;
        }

        return bands.Exists(other => other.Id != id && other.Covers(end)) ? _settings.ToeInsetMm : 0;
    }

    private DugFieldTile? Generate(int chunkIndex, List<DitchShape> shapes)
    {
        var chunk = new DugChunk(
            (long)(chunkIndex % _chunksX) * _chunkSideMm, (long)(chunkIndex / _chunksX) * _chunkSideMm,
            SamplesPerSide, _settings);
        var ringed = chunk.WithRing();
        _ruling.Clear();
        foreach (var shape in shapes)
        {
            _nearest.Offer(shape, in ringed, _ruling);
        }

        return _ruling.ToTile();
    }
}

/// <summary>
/// Working room to find, in each sample of a chunk, the chord of one ditch nearest to it, so that the ditch is offered
/// there once, with the bed of that point of its trace.
/// </summary>
internal sealed class DitchNearest
{
    private readonly double[] _distances;
    private readonly double[] _along;
    private readonly List<int> _reached = [];

    public DitchNearest(int perSide)
    {
        (_distances, _along) = (new double[perSide * perSide], new double[perSide * perSide]);
        Array.Fill(_distances, double.NaN);
    }

    public void Offer(DitchShape shape, in DugChunk chunk, DugRuling ruling)
    {
        for (var chord = 0; chord < shape.ChordCount; chord++)
        {
            Measure(shape, chord, in chunk);
        }

        foreach (var sample in _reached)
        {
            ruling.Take(sample, (float)_distances[sample], shape.BedUnits(_along[sample]), shape.Id);
            _distances[sample] = double.NaN;
        }

        _reached.Clear();
    }

    // Only the samples around the chord.
    private void Measure(DitchShape shape, int chord, in DugChunk chunk)
    {
        var (from, to) = shape.Ends(chord);
        var reach = (long)Math.Ceiling(shape.RadiusMm) + chunk.MarginMm;
        if (!chunk.Square.IsReachedBy(from, to, reach))
        {
            return;
        }

        var (west, east) = chunk.SamplesBetween(Math.Min(from.X, to.X) - reach, Math.Max(from.X, to.X) + reach, chunk.WestMm);
        var (north, south) = chunk.SamplesBetween(Math.Min(from.Z, to.Z) - reach, Math.Max(from.Z, to.Z) + reach, chunk.NorthMm);
        for (var z = north; z <= south; z++)
        {
            for (var x = west; x <= east; x++)
            {
                var sample = (z * chunk.PerSide) + x;
                var isNew = double.IsNaN(_distances[sample]);
                var distance = isNew ? chunk.MarginMm : _distances[sample];
                if (shape.IsNearer(
                    chord, chunk.WestMm + ((long)x * chunk.SampleMm), chunk.NorthMm + ((long)z * chunk.SampleMm),
                    ref distance, ref _along[sample]))
                {
                    _distances[sample] = distance;
                    if (isNew)
                    {
                        _reached.Add(sample);
                    }
                }
            }
        }
    }
}
