using System;
using System.Collections.Generic;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>The ground of a cell as if there were no trench in it.</summary>
public readonly record struct UndugCell(int HeightUnits, PaintColour Colour, byte GrassGreen, byte GrassDry);

/// <summary>The replicas the ground around a trench is read from.</summary>
public sealed record UndugSources(
    MirrorLayer<int> Relief, MirrorLayer<byte> Substrate, SubstratePalette Palette, GreeneryReplica Greenery);

/// <summary>The ground under the drawn shapes, filled from the sides.</summary>
public sealed class UndugGround
{
    private readonly int _searchRadiusCells;

    public UndugGround(DugField field, UndugSources sources, TerrainHeightLayout layout, int searchRadiusCells) =>
        _searchRadiusCells = searchRadiusCells;

    public void OnChunkApplied(LayerId layer, int chunkIndex) => _ = _searchRadiusCells;

    public IReadOnlyList<int> Update(IReadOnlyList<int> dugChunks) =>
        throw new NotImplementedException($"{_searchRadiusCells}");

    public bool TryGet(int cell, out UndugCell value) => throw new NotImplementedException($"{_searchRadiusCells}");
}
