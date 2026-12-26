using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Publication;

/// <summary>
/// Every chunk a step has published since the game began. A full snapshot has to carry all of them: a publisher that
/// leaves one out would give the view a replica with a hole and no error.
/// </summary>
internal sealed class SentChunks
{
    // By chunk index. A flag for each and not a set: a day that changes the whole map adds every chunk at once.
    private readonly Dictionary<LayerId, bool[]> _layers = [];

    public void Add(LayerId layer, int chunkIndex) => Room(layer, chunkIndex)[chunkIndex] = true;

    public void Add(LayerId layer, ReadOnlySpan<ChunkEdit> chunks)
    {
        foreach (var chunk in chunks)
        {
            Add(layer, chunk.ChunkIndex);
        }
    }

    /// <summary>
    /// Throws <see cref="InvalidOperationException"/> naming the first chunk that is not in <paramref name="whole"/>.
    /// </summary>
    public void ThrowIfMissingFrom(ReadOnlySpan<ChunkHeader> whole)
    {
        var present = new SentChunks();
        foreach (var header in whole)
        {
            present.Add(header.Layer, header.ChunkIndex);
        }

        foreach (var (layer, sent) in _layers)
        {
            for (var chunk = 0; chunk < sent.Length; chunk++)
            {
                if (sent[chunk] && !present.Has(layer, chunk))
                {
                    throw new InvalidOperationException(
                        $"The full snapshot has no layer {layer.Value}, chunk {chunk}, which a step published: "
                        + "its publisher does not add the whole of the layer.");
                }
            }
        }
    }

    private bool Has(LayerId layer, int chunkIndex) =>
        _layers.TryGetValue(layer, out var chunks) && chunkIndex < chunks.Length && chunks[chunkIndex];

    private bool[] Room(LayerId layer, int chunkIndex)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(chunkIndex);
        if (!_layers.TryGetValue(layer, out var chunks))
        {
            chunks = [];
        }

        if (chunkIndex >= chunks.Length)
        {
            Array.Resize(ref chunks, Math.Max(chunkIndex + 1, chunks.Length * 2));
            _layers[layer] = chunks;
        }

        return chunks;
    }
}
