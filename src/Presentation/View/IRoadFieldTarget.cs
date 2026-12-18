namespace TheGrass.Presentation.View;

/// <summary>Where the distance tiles of the roads go to be drawn on the terrain.</summary>
public interface IRoadFieldTarget
{
    /// <summary>Writes the tile of one view chunk; it shows after <see cref="CommitTiles"/>.</summary>
    void WriteTile(int chunkIndex, RoadFieldTile tile);

    /// <summary>Takes away the tile of one view chunk that has been left without a road; it shows after <see cref="CommitTiles"/>.</summary>
    void RemoveTile(int chunkIndex);

    /// <summary>Makes every tile written or removed since the last commit visible, in this frame.</summary>
    void CommitTiles();
}
