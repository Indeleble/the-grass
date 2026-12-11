using System;
using System.Collections.Generic;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>The replica the view keeps of the grid layers (ADR-0010 D4, shape C).</summary>
public sealed class ViewMirror
{
    private readonly Dictionary<LayerId, MirrorLayer> _layers = [];

    // Step of the full snapshot the replica started from; before any, every chunk is newer than it.
    private long _originStep = -1;

    public ViewMirror(params MirrorLayer[] layers)
    {
        foreach (var layer in layers)
        {
            _layers.Add(layer.Id, layer);
        }
    }

    /// <summary>
    /// Takes the chunks of <paramref name="publication"/>; every publication is applied, in order. Throws
    /// <see cref="InvalidOperationException"/> for a chunk of a layer that is not replicated.
    /// </summary>
    public void Apply(StepPublication publication)
    {
        foreach (var snapshot in publication.Shared<FullSnapshot>())
        {
            // One already applied would overwrite what came after it.
            if (snapshot.OriginStep > _originStep)
            {
                Apply(snapshot.Chunks, afterStep: -1);
                _originStep = snapshot.OriginStep;
            }
        }

        Apply(publication.Chunks, _originStep);
    }

    /// <summary>Raised for every chunk that <see cref="Apply(StepPublication)"/> copies into the replica.</summary>
#pragma warning disable CS0067 // Stub of the red step: raised by the implementation.
    public event Action<LayerId, int>? ChunkApplied;
#pragma warning restore CS0067

    /// <returns>Step of the last edit of the chunk; zero without data.</returns>
    public long ChunkVersion(LayerId layer, int chunkIndex) =>
        _layers.TryGetValue(layer, out var found)
            ? found.VersionOf(chunkIndex)
            : throw new ArgumentOutOfRangeException(nameof(layer), layer.Value, "The layer is not replicated.");

    private void Apply(ChunkDeltaSet chunks, long afterStep)
    {
        foreach (ref readonly var header in chunks.Headers)
        {
            if (!_layers.TryGetValue(header.Layer, out var layer))
            {
                throw new InvalidOperationException($"Layer {header.Layer.Value} is published but not replicated.");
            }

            if (header.Version > afterStep)
            {
                layer.Apply(chunks, in header);
            }
        }
    }
}
