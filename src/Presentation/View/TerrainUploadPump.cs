using System;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>Where the heights of the chunks go to be drawn.</summary>
public interface ITerrainUploadTarget
{
    /// <summary>Writes the heights of one chunk (0.1 mm units, row by row); it shows after <see cref="CommitUploads"/>.</summary>
    void UploadChunk(int chunkIndex, ReadOnlySpan<int> heights);

    /// <summary>Makes every chunk written since the last commit visible, in this frame.</summary>
    void CommitUploads();
}

public sealed class TerrainUploadPump
{
    private readonly MirrorLayer<int> _relief;

    public TerrainUploadPump(MirrorLayer<int> relief, UploadLimits limits, UploadLayout layout)
    {
        _relief = relief;
    }

    public void OnChunkApplied(LayerId layer, int chunkIndex) =>
        throw new NotImplementedException($"{_relief.Id.Value}");

    public void Clear() => throw new NotImplementedException($"{_relief.Id.Value}");

    public int UploadFrame(in UploadFocus focus, ITerrainUploadTarget target) =>
        throw new NotImplementedException($"{_relief.Id.Value}");
}
