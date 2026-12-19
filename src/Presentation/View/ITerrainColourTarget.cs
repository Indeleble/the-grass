using System;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>A colour to paint the terrain with, one byte per channel; the host fills it from the presentation data.</summary>
public readonly record struct PaintColour(byte Red, byte Green, byte Blue);

/// <summary>Where the colours of the chunks go to be drawn, next to their heights.</summary>
public interface ITerrainColourTarget
{
    /// <summary>
    /// Writes the colours of one chunk (row by row); it shows with the commit of the frame's heights,
    /// <see cref="ITerrainUploadTarget.CommitUploads"/>.
    /// </summary>
    void UploadColours(int chunkIndex, ReadOnlySpan<PaintColour> colours);

    /// <summary>Whether some region has colour written whose smaller levels (mipmaps) are not rebuilt yet.</summary>
    bool HasStaleColourMipmaps { get; }

    /// <summary>
    /// Rebuilds the mipmaps of at most <paramref name="regionsMax"/> regions, those that have waited longest. Every write
    /// must be committed first (<see cref="ITerrainUploadTarget.CommitUploads"/>): the target throws
    /// <see cref="InvalidOperationException"/> otherwise, or it would drop what is still unsent.
    /// </summary>
    void RefreshColourMipmaps(int regionsMax);
}

/// <summary>What the upload pump needs to paint: the replica of the substrate in sight, its colours and where they go.</summary>
public sealed record TerrainColourFeed(
    MirrorLayer<byte> Substrate, SubstratePalette Palette, ITerrainColourTarget Target);
