using System;

namespace TheGrass.Presentation.Tools;

/// <summary>An image as plain RGBA8 bytes, row after row, with its size in pixels.</summary>
public sealed record RgbaImage(int Width, int Height, ReadOnlyMemory<byte> Pixels);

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

    /// <summary>As the comparison of bytes, but two images of different width or height differ entirely.</summary>
    /// <exception cref="ArgumentException">The bytes of an image are not its width times its height of pixels.</exception>
    public static double PercentDiffering(RgbaImage a, RgbaImage b, int channelThreshold)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        RejectWrongSize(a, nameof(a));
        RejectWrongSize(b, nameof(b));
        return a.Width == b.Width && a.Height == b.Height
            ? PercentDiffering(a.Pixels.Span, b.Pixels.Span, channelThreshold)
            : WholeImagePercent;
    }

    private static void RejectWrongSize(RgbaImage image, string name)
    {
        if (image.Width < 0 || image.Height < 0 || image.Pixels.Length != (long)image.Width * image.Height * ChannelsPerPixel)
        {
            throw new ArgumentException($"{image.Pixels.Length} bytes are not {image.Width}x{image.Height} RGBA pixels.", name);
        }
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
