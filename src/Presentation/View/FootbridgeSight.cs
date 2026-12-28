using System;
using System.Collections.Immutable;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>What there is to draw of the built footbridges, and when it has to be made again (roads 038).</summary>
public sealed class FootbridgeSight(int? footbridgeTypeId, FootbridgeShape shape, Func<WorldPoint, float> groundHeightM)
{
    private readonly int? _footbridgeTypeId = footbridgeTypeId;
    private readonly FootbridgeShape _shape = shape;
    private readonly Func<WorldPoint, float> _groundHeightM = groundHeightM;

    /// <summary>Takes a chunk the replica received; it matches <see cref="ViewMirror.ChunkApplied"/>.</summary>
    public void OnChunkApplied(LayerId layer, int chunkIndex) => throw new NotImplementedException();

    /// <summary>Asked once a frame with the newest network, null before the first one.</summary>
    /// <returns>The mesh of every footbridge, none when there is none left; null while what is drawn is still
    /// right.</returns>
    public ImmutableArray<FootbridgeSectionMesh>? TakeDrawing(PublishedRoadNetwork? network) =>
        throw new NotImplementedException();
}
