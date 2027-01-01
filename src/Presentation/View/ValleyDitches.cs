using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>
/// What the valley draws of the ditches: the tiles of their field, which the ground is carved with, and the ribbon of
/// their water, chunk by chunk. A ditch digs nothing, so the ground goes up as it is. The tiles come from the traces
/// alone; the ribbon also reads the ground, so it is made again when the ground beside it changes.
/// </summary>
public sealed class ValleyDitches
{
    private readonly DitchMirror _mirror;
    private readonly DitchRibbonCutter _cutter;
    private readonly Dictionary<int, DitchWaterRibbon> _ribbons = [];
    private readonly Tiles? _tiles;
    // The chunks whose ribbon reads ground that has changed.
    private readonly bool[] _isStale;
    private readonly int _chunksX;
    private bool _hasStale;

    public ValleyDitches(DugFieldSettings settings, TerrainHeightSampler ground)
    {
        ArgumentNullException.ThrowIfNull(ground);
        var layout = ground.Layout;
        var chunkSideMm = ChunkSideMm(layout);
        // The chunks a change reaches are those of the field of the ditches.
        var chunksZ = layout.HeightCells / layout.ChunkSideCells;
        _chunksX = layout.WidthCells / layout.ChunkSideCells;
        _isStale = new bool[_chunksX * chunksZ];
        _mirror = new DitchMirror(
            new RoadFieldSettings(chunkSideMm, settings.SampleMm, settings.MarginMm + settings.SampleMm),
            _chunksX, chunksZ);
        _cutter = new DitchRibbonCutter(settings, ground);
    }

    /// <summary>As the valley needs it: the tiles of the ditches go to the card too.</summary>
    public ValleyDitches(
        DugFieldSettings settings, TerrainHeightSampler ground, IDugFieldTarget target, int tilesPerFrameMax)
        : this(settings, ground)
    {
        ArgumentNullException.ThrowIfNull(target);
        var chunkSideMm = ChunkSideMm(ground.Layout);
        _tiles = new Tiles(
            new DitchField(settings, chunkSideMm, _chunksX, _isStale.Length / _chunksX),
            new DugFieldUploadPump(_isStale.Length, tilesPerFrameMax), target);
    }

    /// <summary>The handler of <see cref="ViewMirror.ChunkApplied"/>.</summary>
    public void OnChunkApplied(LayerId layer, int chunkIndex)
    {
        // Without ditches there is no ribbon to remake, and those to come read the ground as it is then.
        if (layer != ValleyTerrainFeed.ReliefLayer || _mirror.Ditches.Count == 0)
        {
            return;
        }

        // A ribbon reads the ground a little beyond its chunk: those around one that changed are remade with it.
        var (column, row, chunksZ) = (chunkIndex % _chunksX, chunkIndex / _chunksX, _isStale.Length / _chunksX);
        for (var z = Math.Max(0, row - 1); z <= Math.Min(chunksZ - 1, row + 1); z++)
        {
            for (var x = Math.Max(0, column - 1); x <= Math.Min(_chunksX - 1, column + 1); x++)
            {
                _isStale[(z * _chunksX) + x] = true;
            }
        }

        _hasStale = true;
    }

    /// <summary>Spends one frame: remakes the ribbons whose ground changed and uploads a batch of tiles.</summary>
    public void Frame()
    {
        if (_hasStale)
        {
            RemakeStale();
        }

        _tiles?.Pump.UploadFrame(_tiles.Field, _tiles.Target);
    }

    /// <summary>Takes the ditches of a publication; without new ones it does nothing.</summary>
    /// <returns>The chunks whose ribbon is another or is gone, ascending.</returns>
    public IReadOnlyList<int> Apply(StepPublication publication)
    {
        _tiles?.Pump.Mark(_tiles.Field.Apply(publication));

        return Remake(_mirror.Apply(publication));
    }

    /// <returns>As <see cref="Apply"/>, for the whole set of ditches there is now.</returns>
    public IReadOnlyList<int> Update(IReadOnlyList<PublishedDitch> ditches)
    {
        _tiles?.Pump.Mark(_tiles.Field.Update(ditches));

        return Remake(_mirror.Update(ditches));
    }

    /// <returns>The ribbon of a chunk; null where no ditch runs.</returns>
    public DitchWaterRibbon? RibbonOf(int chunkIndex) => _ribbons.GetValueOrDefault(chunkIndex);

    // A universal unit conversion, not a design value.
    private static int ChunkSideMm(TerrainHeightLayout layout) =>
        (int)Math.Round(layout.ChunkSideCells * layout.CellSideMetres * 1_000);

    private void RemakeStale()
    {
        var stale = new List<int>();
        for (var chunk = 0; chunk < _isStale.Length; chunk++)
        {
            if (_isStale[chunk])
            {
                stale.Add(chunk);
                _isStale[chunk] = false;
            }
        }

        _hasStale = false;
        Remake(stale);
    }

    private IReadOnlyList<int> Remake(IReadOnlyList<int> marked)
    {
        if (marked.Count == 0)
        {
            return marked;
        }

        var stretches = StretchesByChunk([.. marked]);
        var changed = new List<int>(marked.Count);
        foreach (var chunk in marked)
        {
            if (stretches.TryGetValue(chunk, out var found))
            {
                _ribbons[chunk] = Mesh(found);
                changed.Add(chunk);
            }
            else if (_ribbons.Remove(chunk))
            {
                changed.Add(chunk);
            }
        }

        return changed;
    }

    private Dictionary<int, List<DitchRibbonStretch>> StretchesByChunk(HashSet<int> wanted)
    {
        var lines = _mirror.Ditches
            .Where(ditch => ditch.Faces.Count > 0 && ditch.Trace.Count > 1)
            .Select(ditch => new DitchRibbonLine(ditch))
            .Where(line => line.LengthMm > 0)
            .ToList();
        var byChunk = new Dictionary<int, List<DitchRibbonStretch>>();
        for (var i = 0; i < lines.Count; i++)
        {
            if (!_cutter.Reaches(lines[i], wanted))
            {
                continue;
            }

            // The ditches come in ascending id order: those before draw where they cross this one.
            foreach (var stretch in _cutter.Cut(lines[i], lines.GetRange(0, i)))
            {
                if (!wanted.Contains(stretch.Chunk))
                {
                    continue;
                }

                if (!byChunk.TryGetValue(stretch.Chunk, out var found))
                {
                    byChunk[stretch.Chunk] = found = [];
                }

                found.Add(stretch);
            }
        }

        return byChunk;
    }

    private static DitchWaterRibbon Mesh(List<DitchRibbonStretch> stretches)
    {
        var vertices = new List<DitchRibbonVertex>(stretches.Count * 4);
        var indices = new List<int>(stretches.Count * 6);
        foreach (var stretch in stretches)
        {
            var first = vertices.Count;
            vertices.AddRange([stretch.LeftFrom, stretch.RightFrom, stretch.LeftTo, stretch.RightTo]);
            indices.AddRange([first, first + 2, first + 1, first + 1, first + 2, first + 3]);
        }

        return new(vertices, indices);
    }

    private sealed record Tiles(DitchField Field, DugFieldUploadPump Pump, IDugFieldTarget Target);
}
