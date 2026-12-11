using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Publication;

/// <summary>The immutable picture of a daily layer, with the step it was built in (ADR-0010 D5).</summary>
public abstract class LayerSnapshot : SharedSnapshot
{
    protected LayerSnapshot(LayerId layer, long originStep)
    {
        Layer = layer;
        OriginStep = originStep;
    }

    public LayerId Layer { get; }

    public long OriginStep { get; }
}

/// <summary>The owner of a daily layer. Building a picture reads its state and changes none.</summary>
public interface IDailyLayerSource
{
    LayerId Layer { get; }

    LayerSnapshot Build(long originStep);
}

/// <summary>
/// The pictures of the day, one per daily layer that has been shown since the day closed. A layer that nobody is looking
/// at costs nothing.
/// </summary>
/// <remarks>It belongs to the simulation thread.</remarks>
internal sealed class LayerSnapshots
{
    // In order of layer, so that publications share them in the same order whatever order the owners registered in.
    private readonly List<Entry> _layers = [];

    public void Register(IDailyLayerSource source)
    {
        var position = 0;
        while (position < _layers.Count && _layers[position].Source.Layer.Value < source.Layer.Value)
        {
            position++;
        }

        if (position < _layers.Count && _layers[position].Source.Layer == source.Layer)
        {
            throw new InvalidOperationException($"Daily layer {source.Layer.Value} already has an owner.");
        }

        _layers.Insert(position, new Entry(source));
    }

    /// <summary>The day has closed: no picture is of today any more.</summary>
    public void Discard()
    {
        foreach (var layer in _layers)
        {
            layer.Picture?.Retire();
            layer.Picture = null;
        }
    }

    /// <summary>References the picture of each active layer, building first the ones that are missing.</summary>
    public void Share(ViewInterest interest, long step, PublicationWriter writer)
    {
        foreach (var layer in _layers)
        {
            if (interest.ActiveLayers.Contains(layer.Source.Layer))
            {
                layer.Picture ??= layer.Source.Build(step);
                writer.Share(layer.Picture);
            }
        }
    }

    private sealed class Entry(IDailyLayerSource source)
    {
        public IDailyLayerSource Source { get; } = source;

        public LayerSnapshot? Picture { get; set; }
    }
}
