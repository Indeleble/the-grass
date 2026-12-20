using System;
using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Visual;

/// <summary>CA-H064-4: the comparison of a capture with its reference, by share of differing pixels.</summary>
public class ImageDifferenceTests
{
    private const int Threshold = 8;

    [Fact]
    public void TwoEqualImages_DifferInNoPixel()
    {
        byte[] image = [10, 20, 30, 255, 40, 50, 60, 255];

        Assert.Equal(0, ImageDifference.PercentDiffering(image, image, Threshold));
    }

    [Fact]
    public void OnePixelOfFourAboveTheThreshold_IsAQuarterOfTheImage()
    {
        var reference = new byte[16];
        var capture = new byte[16];
        capture[5] = Threshold + 1;

        Assert.Equal(25, ImageDifference.PercentDiffering(reference, capture, Threshold));
    }

    [Fact]
    public void AChannelThatDiffersByExactlyTheThreshold_DoesNotCount()
    {
        byte[] reference = [100, 100, 100, 255];
        byte[] capture = [100 - Threshold, 100 + Threshold, 100, 255];

        Assert.Equal(0, ImageDifference.PercentDiffering(reference, capture, Threshold));
    }

    [Fact]
    public void TheAlphaChannel_CountsLikeTheOthers()
    {
        byte[] reference = [0, 0, 0, 255, 0, 0, 0, 255];
        byte[] capture = [0, 0, 0, 255, 0, 0, 0, 0];

        Assert.Equal(50, ImageDifference.PercentDiffering(reference, capture, Threshold));
    }

    [Fact]
    public void ImagesOfDifferentSize_DifferEntirely()
    {
        Assert.Equal(100, ImageDifference.PercentDiffering(new byte[8], new byte[4], Threshold));
    }

    // Finding 4 of the independent review: 2x1 and 1x2 have the same bytes but nothing to line up.
    [Fact]
    public void ImagesOfTheSameAreaButAnotherShape_DifferEntirely()
    {
        Assert.Equal(100, ImageDifference.PercentDiffering(new RgbaImage(2, 1, new byte[8]), new RgbaImage(1, 2, new byte[8]), Threshold));
    }

    [Fact]
    public void ImagesOfTheSameShape_AreComparedPixelByPixel()
    {
        var capture = new byte[16];
        capture[5] = Threshold + 1;

        Assert.Equal(25, ImageDifference.PercentDiffering(new RgbaImage(2, 2, new byte[16]), new RgbaImage(2, 2, capture), Threshold));
    }

    [Fact]
    public void PixelsThatDoNotFillTheShape_AreRejected()
    {
        Assert.Throws<ArgumentException>(() => ImageDifference.PercentDiffering(new RgbaImage(2, 2, new byte[8]), new RgbaImage(2, 2, new byte[8]), Threshold));
    }

    [Fact]
    public void TwoEmptyImages_DifferInNoPixel()
    {
        Assert.Equal(0, ImageDifference.PercentDiffering([], [], Threshold));
    }

    [Fact]
    public void BytesThatAreNotWholePixels_AreRejected()
    {
        Assert.Throws<ArgumentException>(() => ImageDifference.PercentDiffering(new byte[6], new byte[6], Threshold));
    }

    [Fact]
    public void ANegativeThreshold_IsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ImageDifference.PercentDiffering(new byte[4], new byte[4], -1));
    }
}
