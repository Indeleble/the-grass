using System;

namespace TheGrass.Presentation.View;

/// <summary>Where the grass of each cell sits in the textures of the card.</summary>
public sealed class GreeneryTextureSlots
{
    /// <summary>Two bytes a texel: the green cover and then the dry one.</summary>
    public const int BytesPerTexel = 2;

    public GreeneryTextureSlots(TerrainHeightLayout layout, int regionSizeCells)
    {
    }

    public int LayerCount => throw new NotImplementedException();

    public int RegionSizeCells => throw new NotImplementedException();

    public void Write(int chunkIndex, ReadOnlySpan<byte> green, ReadOnlySpan<byte> dry) => throw new NotImplementedException();

    public void WriteAll(GreeneryReplica replica) => throw new NotImplementedException();

    public byte[] TexelsOf(int layer) => throw new NotImplementedException();

    public bool TakeChanged(int layer) => throw new NotImplementedException();

    public static InvalidOperationException NotBuiltError(bool viewBuilt) => throw new NotImplementedException();
}
