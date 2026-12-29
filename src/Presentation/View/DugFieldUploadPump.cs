using System;
using System.Collections.Generic;

namespace TheGrass.Presentation.View;

/// <summary>Where the tiles of the field of what has been dug go to be drawn on the terrain.</summary>
public interface IDugFieldTarget
{
    /// <summary>Writes the tile of one view chunk; it shows after <see cref="CommitDugTiles"/>.</summary>
    void WriteDugTile(int chunkIndex, DugFieldTile tile);

    /// <summary>Takes away the tile of a chunk with nothing dug near it any more; it shows after the commit.</summary>
    void RemoveDugTile(int chunkIndex);

    /// <summary>Makes every tile written or removed since the last commit visible, in this frame.</summary>
    void CommitDugTiles();
}

/// <summary>
/// Takes the tiles that <see cref="DugField.Update"/> says have changed to the drawn terrain, a capped batch per frame
/// (ADR-0017 D3). A tile is read at upload time, so one that waited goes up newest.
/// </summary>
public sealed class DugFieldUploadPump
{
    public DugFieldUploadPump(int chunkCount, int tilesPerFrameMax) => throw new NotImplementedException();

    /// <summary>Queues the chunks the field changed; one that already waits keeps its place.</summary>
    public void Mark(IReadOnlyList<int> chunks) => throw new NotImplementedException();

    /// <summary>Uploads the batch of one frame and commits it once; nothing is committed without tiles.</summary>
    /// <returns>How many tiles were written or removed.</returns>
    public int UploadFrame(DugField field, IDugFieldTarget target) => throw new NotImplementedException();
}
