using System;
using System.Numerics;
using TheGrass.Presentation.Camera;
using TheGrass.Presentation.Tests.Camera;
using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story 149: the patterns of the drawing tools keep a smallest size on the screen.</summary>
public sealed class ScreenPatternTests
{
    private const double TileM = 1;
    private const double MinTilePx = 16;

    // Metres per pixel at which a tile covers exactly the smallest size.
    private const double LimitMpp = TileM / MinTilePx;

    // A map of 640 m with cells of 2 m.
    private const double MapSizeM = 640;
    private const int Cells = 320;

    [Theory]
    [InlineData(LimitMpp / 100, 1)]
    [InlineData(LimitMpp, 1)]
    [InlineData(LimitMpp * 1.001, 2)]
    [InlineData(LimitMpp * 2, 2)]
    [InlineData(LimitMpp * 2.001, 4)]
    [InlineData(LimitMpp * 16, 16)]
    public void Scale_IsTheSmallestPowerOfTwoThatReachesTheSmallestSize(double metresPerPixel, double expected) =>
        Assert.Equal(expected, ScreenPattern.Scale(metresPerPixel, TileM, MinTilePx));

    [Theory]
    [InlineData(1, 12)]
    [InlineData(0.5, 12)]
    [InlineData(3, 4)]
    public void Scale_AboveOne_KeepsTheTileBetweenTheSmallestSizeAndTwiceIt(double tileM, double minTilePx)
    {
        for (var metresPerPixel = 0.001; metresPerPixel < 5; metresPerPixel *= 1.07)
        {
            var scale = ScreenPattern.Scale(metresPerPixel, tileM, minTilePx);

            var sidePx = scale * tileM / metresPerPixel;
            Assert.True(sidePx >= minTilePx, $"{sidePx} px at {metresPerPixel} m/px");
            Assert.True(scale == 1 || sidePx < 2 * minTilePx, $"{sidePx} px at {metresPerPixel} m/px");
        }
    }

    // A view with no height, as of a minimised window, has no size of a pixel.
    [Theory]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NaN)]
    public void Scale_WithNoSizeOfAPixel_IsOne(double metresPerPixel) =>
        Assert.Equal(1, ScreenPattern.Scale(metresPerPixel, TileM, MinTilePx));

    [Fact]
    public void ViewDistance_LookingDown_IsThatToTheGroundAlongTheView()
    {
        var direction = Vector3.Normalize(new Vector3(0, -1, -1));

        var distance = ScreenPattern.ViewDistanceM(FlatGround(10), new Vector3(320, 30, 320), direction, 1000);

        Assert.Equal(20 * Math.Sqrt(2), distance, 3);
    }

    // A hillside that rises ahead, steeper than the view or nearly as steep: the distance is that to the pivot, where the
    // view first cuts the ground, and not that of the flat ground at some other height.
    [Theory]
    [InlineData(14, 10)]
    [InlineData(15, 20)]
    public void ViewDistance_LookingUpAHillside_IsThatToTheFirstCut(double slopeDeg, double pitchDeg)
    {
        double HeightAt(double z) => (MapSizeM - z) * Math.Tan(slopeDeg * Math.PI / 180);
        var ground = new TerrainPicker(CameraFixtures.Relief(MapSizeM, (_, z) => HeightAt(z), Cells));
        var pitch = (float)(pitchDeg * Math.PI / 180);
        var direction = new Vector3(0, -MathF.Sin(pitch), -MathF.Cos(pitch));
        var pivot = new Vector3(320, (float)HeightAt(300), 300);

        var distance = ScreenPattern.ViewDistanceM(ground, pivot - (direction * 20), direction, 20_000);

        Assert.Equal(20, distance, 1);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(0.5f)]
    public void ViewDistance_LookingLevelOrUpOverFlatGround_IsTheLongest(float up)
    {
        var direction = Vector3.Normalize(new Vector3(0, up, -1));

        Assert.Equal(1000, ScreenPattern.ViewDistanceM(FlatGround(10), new Vector3(320, 30, 320), direction, 1000));
    }

    [Fact]
    public void ViewDistance_BeyondTheLongest_IsTheLongest() =>
        Assert.Equal(100, ScreenPattern.ViewDistanceM(FlatGround(0), new Vector3(320, 500, 320), -Vector3.UnitY, 100));

    // The ground is behind a camera under it that looks down.
    [Fact]
    public void ViewDistance_WithTheGroundBehind_IsTheLongest() =>
        Assert.Equal(100, ScreenPattern.ViewDistanceM(FlatGround(10), new Vector3(320, 5, 320), -Vector3.UnitY, 100));

    private static TerrainPicker FlatGround(double heightM) =>
        new(CameraFixtures.Relief(MapSizeM, (_, _) => heightM, Cells));
}
