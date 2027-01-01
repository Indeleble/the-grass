using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>What the valley draws of the ditches: the ribbon of their water, chunk by chunk.</summary>
public sealed class ValleyDitches
{
    private readonly DitchMirror _mirror;
    private readonly DitchRibbonCutter _cutter;
    private readonly Dictionary<int, DitchWaterRibbon> _ribbons = [];

    public ValleyDitches(DugFieldSettings settings, TerrainHeightSampler ground)
    {
        ArgumentNullException.ThrowIfNull(ground);
        var layout = ground.Layout;
        // A universal unit conversion, not a design value.
        var chunkSideMm = (int)Math.Round(layout.ChunkSideCells * layout.CellSideMetres * 1_000);
        // The chunks a change reaches are those of the field of the ditches.
        _mirror = new DitchMirror(
            new RoadFieldSettings(chunkSideMm, settings.SampleMm, settings.MarginMm + settings.SampleMm),
            layout.WidthCells / layout.ChunkSideCells, layout.HeightCells / layout.ChunkSideCells);
        _cutter = new DitchRibbonCutter(settings, ground);
    }

    /// <summary>As the valley needs it: the tiles of the ditches go to the card too.</summary>
    public ValleyDitches(
        DugFieldSettings settings, TerrainHeightSampler ground, IDugFieldTarget target, int tilesPerFrameMax)
        : this(settings, ground)
    {
    }

    /// <summary>The handler of <see cref="ViewMirror.ChunkApplied"/>.</summary>
    public void OnChunkApplied(LayerId layer, int chunkIndex) => throw new NotImplementedException();

    /// <summary>Spends one frame.</summary>
    public void Frame() => throw new NotImplementedException();

    /// <summary>Takes the ditches of a publication; without new ones it does nothing.</summary>
    /// <returns>The chunks whose ribbon is another or is gone, ascending.</returns>
    public IReadOnlyList<int> Apply(StepPublication publication) => Remake(_mirror.Apply(publication));

    /// <returns>As <see cref="Apply"/>, for the whole set of ditches there is now.</returns>
    public IReadOnlyList<int> Update(IReadOnlyList<PublishedDitch> ditches) => Remake(_mirror.Update(ditches));

    /// <returns>The ribbon of a chunk; null where no ditch runs.</returns>
    public DitchWaterRibbon? RibbonOf(int chunkIndex) => _ribbons.GetValueOrDefault(chunkIndex);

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
}
