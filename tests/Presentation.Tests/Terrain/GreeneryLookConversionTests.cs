using System;
using TheGrass.Content;
using TheGrass.Game.Valley;
using TheGrass.Presentation.View;
using Xunit;

namespace TheGrass.Presentation.Tests.Terrain;

public class GreeneryLookConversionTests
{
    // A cover of one step of the published byte: the h that the conversion gets for the table entry.
    private const double ByteStep = 1.0 / byte.MaxValue;

    [Fact]
    public void LookOf_TheColours_AreThoseOfTheData()
    {
        var look = GreeneryLookConversion.LookOf(ViewWith((0, 0), (1, 1)));

        Assert.Equal(new PaintColour(1, 2, 3), look.Green);
        Assert.Equal(new PaintColour(4, 5, 6), look.Parched);
    }

    [Fact]
    public void LookOf_TheTable_HasOneStrengthForEachPublishedByte() =>
        Assert.Equal(256, GreeneryLookConversion.LookOf(ViewWith((0, 0), (1, 1))).StrengthByCover.Length);

    [Fact]
    public void LookOf_NoGrass_HasNoStrengthEvenWhenTheCurveStartsAbove() =>
        Assert.Equal(0f, GreeneryLookConversion.LookOf(ViewWith((0.2, 0.5), (1, 1))).StrengthByCover[0]);

    [Fact]
    public void LookOf_CoverBelowTheFirstPoint_TakesItsStrength() =>
        Assert.Equal(0.5f, GreeneryLookConversion.LookOf(ViewWith((0.2, 0.5), (1, 1))).StrengthByCover[1], 5);

    [Fact]
    public void LookOf_CoverAboveTheLastPoint_TakesItsStrength() =>
        Assert.Equal(0.75f, GreeneryLookConversion.LookOf(ViewWith((0, 0), (0.5, 0.75))).StrengthByCover[255], 5);

    [Theory]
    [InlineData(51, 0.45)]
    [InlineData(153, 0.75)]
    [InlineData(204, 0.875)]
    public void LookOf_CoverBetweenTwoPoints_IsLinearBetweenThem(int entry, double strength)
    {
        var view = ViewWith((0, 0), (51 * ByteStep, 0.45), (153 * ByteStep, 0.75), (1, 1));

        Assert.Equal((float)strength, GreeneryLookConversion.LookOf(view).StrengthByCover[entry], 5);
    }

    [Fact]
    public void LookOf_NoView_IsRefused() =>
        Assert.Throws<ArgumentNullException>(() => GreeneryLookConversion.LookOf(null!));

    private static GrassView ViewWith(params (double H, double Strength)[] points) => new(
        new TerrainColour(1, 2, 3),
        new TerrainColour(4, 5, 6),
        Array.ConvertAll(points, point => new GrassStrengthPoint(point.H, point.Strength)),
        RegionsPerFrameMax: 2,
        UploadsPerFrameMax: 32);
}
