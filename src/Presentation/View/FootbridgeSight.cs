using System;
using System.Collections.Immutable;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>What there is to draw of the built footbridges, and when it has to be made again (roads 038).</summary>
public sealed class FootbridgeSight(int? footbridgeTypeId, FootbridgeShape shape, Func<WorldPoint, float> groundHeightM)
{
    // Technical value: the drawn ground passes under the sampled height on twisted and far ground, so the foot of a
    // pillar goes this far into it (as that of a built wall).
    private const float FootSinkM = 0.25f;

    private readonly int? _footbridgeTypeId = footbridgeTypeId;
    private readonly FootbridgeShape _shape = shape;
    private readonly Func<WorldPoint, float> _sunkGroundM = point => groundHeightM(point) - FootSinkM;
    private PublishedRoadNetwork? _drawn;
    private bool _anyDrawn;
    private bool _groundChanged;

    /// <summary>Takes a chunk the replica received; it matches <see cref="ViewMirror.ChunkApplied"/>. The ground
    /// moves only with a work, so that any chunk of relief is reason enough while a footbridge is drawn.</summary>
    public void OnChunkApplied(LayerId layer, int chunkIndex) =>
        _groundChanged |= _anyDrawn && layer == ValleyTerrainFeed.ReliefLayer;

    /// <summary>Asked once a frame with the newest network, null before the first one.</summary>
    /// <returns>The mesh of every footbridge, none when there is none left; null while what is drawn is still
    /// right.</returns>
    public ImmutableArray<FootbridgeSectionMesh>? TakeDrawing(PublishedRoadNetwork? network)
    {
        if (network is null || (ReferenceEquals(network, _drawn) && !_groundChanged))
        {
            return null;
        }

        (_drawn, _groundChanged) = (network, false);
        var meshes = _footbridgeTypeId is { } type
            ? FootbridgeMesh.Of(network, type, _shape, _sunkGroundM)
            : [];
        _anyDrawn = !meshes.IsEmpty;

        return meshes;
    }
}
