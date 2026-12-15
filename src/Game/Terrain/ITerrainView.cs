using System;

namespace TheGrass.Game.Terrain;

/// <summary>
/// The one door to the drawn terrain: the rest of the game never names the engine of the ground (ADR-0017 D1).
/// </summary>
public interface ITerrainView
{
    /// <summary>Creates the ground from the whole replica of the relief. The view must already be in the scene tree.</summary>
    void Build(TerrainBuildSource source);

    /// <summary>Writes the heights of one chunk (0.1 mm units, row by row); it shows after <see cref="CommitUploads"/>.</summary>
    void UploadChunk(int chunkIndex, ReadOnlySpan<int> heights);

    /// <summary>Makes every chunk written since the last commit visible, in this frame.</summary>
    void CommitUploads();
}
