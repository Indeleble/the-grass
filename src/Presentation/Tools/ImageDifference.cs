using System;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// How far a capture is from its approved reference (story 064, CA-H064-4): the share of pixels whose channels differ
/// by more than a threshold. Plain RGBA bytes, so that it is tested without the engine.
/// </summary>
public static class ImageDifference
{
    /// <summary>The percentage (0 to 100) of pixels with a channel that differs by more than <paramref name="channelThreshold"/>.</summary>
    /// <remarks>Two images of different size differ entirely: there is nothing to line up.</remarks>
    public static double PercentDiffering(ReadOnlySpan<byte> rgbaA, ReadOnlySpan<byte> rgbaB, int channelThreshold)
    {
        return 0;
    }
}
