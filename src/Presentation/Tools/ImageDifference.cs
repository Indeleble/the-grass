using System;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// How far a capture is from its approved reference (story 064, CA-H064-4): the share of pixels whose channels differ
/// by more than a threshold. Plain RGBA bytes, so that it is tested without the engine.
/// </summary>
public static class ImageDifference
{
    // Technical values: the layout of an RGBA8 pixel, and the whole of a percentage.
    private const int ChannelsPerPixel = 4;
    private const double WholeImagePercent = 100;

    /// <summary>The percentage (0 to 100) of pixels with a channel that differs by more than <paramref name="channelThreshold"/>.</summary>
    /// <remarks>Two images of different size differ entirely: there is nothing to line up.</remarks>
    public static double PercentDiffering(ReadOnlySpan<byte> rgbaA, ReadOnlySpan<byte> rgbaB, int channelThreshold)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(channelThreshold);
        RejectPartialPixels(rgbaA, nameof(rgbaA));
        RejectPartialPixels(rgbaB, nameof(rgbaB));
        if (rgbaA.Length != rgbaB.Length)
        {
            return WholeImagePercent;
        }

        var pixels = rgbaA.Length / ChannelsPerPixel;
        if (pixels == 0)
        {
            return 0;
        }

        var differing = 0;
        for (var start = 0; start < rgbaA.Length; start += ChannelsPerPixel)
        {
            differing += Differs(rgbaA.Slice(start, ChannelsPerPixel), rgbaB.Slice(start, ChannelsPerPixel), channelThreshold) ? 1 : 0;
        }

        return WholeImagePercent * differing / pixels;
    }

    private static bool Differs(ReadOnlySpan<byte> pixelA, ReadOnlySpan<byte> pixelB, int channelThreshold)
    {
        for (var channel = 0; channel < ChannelsPerPixel; channel++)
        {
            if (Math.Abs(pixelA[channel] - pixelB[channel]) > channelThreshold)
            {
                return true;
            }
        }

        return false;
    }

    private static void RejectPartialPixels(ReadOnlySpan<byte> rgba, string name)
    {
        if (rgba.Length % ChannelsPerPixel != 0)
        {
            throw new ArgumentException($"{rgba.Length} bytes are not whole RGBA pixels.", name);
        }
    }
}
