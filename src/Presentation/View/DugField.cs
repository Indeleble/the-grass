using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>The field of what has been dug, by tiles.</summary>
public sealed class DugField
{
    private readonly DugFieldSettings _settings;

    public DugField(DugFieldSettings settings, TerrainHeightLayout layout, MirrorLayer<int> relief) =>
        _settings = settings;

    public void Take(ImmutableArray<PublishedExcavation> excavations) =>
        throw new NotImplementedException($"{_settings} {excavations.Length}");

    public void OnChunkApplied(LayerId layer, int chunkIndex) => _ = _settings;

    public IReadOnlyList<int> Update() => throw new NotImplementedException($"{_settings}");

    public DugFieldTile? TileOf(int chunkIndex) => throw new NotImplementedException($"{_settings}");
}
