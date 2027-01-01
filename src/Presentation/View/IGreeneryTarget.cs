using System;

namespace TheGrass.Presentation.View;

/// <summary>Where the grass of the chunks goes to be painted.</summary>
public interface IGreeneryTarget
{
    /// <summary>
    /// Writes the green and the dry grass of one chunk (bytes of cover, row by row), which always travel together; they
    /// show after <see cref="CommitGreenery"/>. The spans are only valid during the call.
    /// </summary>
    void UploadGreenery(int chunkIndex, ReadOnlySpan<byte> green, ReadOnlySpan<byte> dry);

    /// <summary>Makes every chunk written since the last commit visible, in this frame.</summary>
    void CommitGreenery();
}
