using System;
using System.Collections.Immutable;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.Tools;

/// <summary>What is shown of the built walls (story 088d4b): when they are drawn again and with which points.</summary>
public sealed class BuiltWallSight(BuiltWalls walls, TerrainHeightLayout layout, WallGround ground)
{
    private readonly (BuiltWalls, TerrainHeightLayout, WallGround) _inputs = (walls, layout, ground);

    public void OnChunkApplied(LayerId layer, int chunkIndex) =>
        throw new NotImplementedException($"{_inputs} {layer} {chunkIndex}");

    public ImmutableArray<ImmutableArray<WallStation>>? TakeDrawing() =>
        throw new NotImplementedException($"{_inputs}");
}
