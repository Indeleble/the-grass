using System.Collections.Generic;
using System.Linq;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>One chunk made again, row by row, with the reference surface of F3.</summary>
internal sealed record RegeneratedChunk(int[] Heights, ValleyForm[] Forms, int[] Reference);

/// <summary>Makes any chunk again from the skeleton, its local phases and its rows of the log (ADR-0009 D8).</summary>
internal sealed class ChunkRegeneration
{
    private readonly ChunkRelief _relief;
    private readonly int _side;
    private readonly ILookup<int, Correction> _rows;

    public ChunkRegeneration(
        MapSkeleton skeleton, MapGenerationData data, IReliefNoise noise, IReadOnlyList<Correction> log)
    {
        _relief = new ChunkRelief(skeleton, data, noise);
        _side = ChunkRelief.SideCellsOf(data);
        _rows = log.ToLookup(row => ChunkRelief.ChunkOf(row.Cell % _side, row.Cell / _side, _side));
    }

    public RegeneratedChunk Compute(int chunk)
    {
        var cells = _relief.Compute(chunk);
        var (heights, forms) = (cells.Heights, cells.Forms);
        var rise = new int[heights.Length];
        foreach (var row in _rows[chunk])
        {
            var i = ChunkRelief.IndexInChunk(row.Cell % _side, row.Cell / _side);
            switch (row.Kind)
            {
                case CorrectionKind.Outcrop:
                    heights[i] += row.Delta;
                    forms[i] = ValleyForm.Outcrop;
                    rise[i] = row.Delta;
                    break;
                case CorrectionKind.Drainage:
                    heights[i] += row.Delta;
                    break;
                default:
                    // The clip is part of the relief of the chunk and the mark of rock changes no height.
                    break;
            }
        }

        // The reference of F3 is the surface, or the base under the rock of an outcrop.
        return new RegeneratedChunk(heights, forms, [.. heights.Select((height, i) => height - rise[i])]);
    }
}
