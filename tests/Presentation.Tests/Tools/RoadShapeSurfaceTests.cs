using System.Linq;
using System.Numerics;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story roads 040: what Edit draws over a footbridge lies on its deck, not on the ground under it.</summary>
public class RoadShapeSurfaceTests
{
    private const float GroundM = 3;

    // 20 m along x and then 10 m along z, from 5 m high up to 8 m.
    private static readonly RoadShape Deck = Shape(new DeckRamp(5, 8), (0, 0), (20_000, 0), (20_000, 10_000));

    [Fact]
    public void OverARoadOnTheGround_TheHeightIsThatOfTheGround() =>
        Assert.Equal(GroundM, Shape(null, (0, 0), (20_000, 0)).HeightAt(new Vector2(10, 0), _ => GroundM));

    [Theory]
    [InlineData(0, 0, 5)]
    [InlineData(10, 0, 6)]
    [InlineData(20, 0, 7)]
    [InlineData(20, 5, 7.5)]
    [InlineData(20, 10, 8)]
    public void OverADeck_TheHeightIsItsRampByTheDistanceAlongTheAxis(float x, float z, float heightM) =>
        Assert.Equal(heightM, Deck.HeightAt(new Vector2(x, z), _ => GroundM), 0.001f);

    // The border of the drawing is aside of the axis, and a widened one past the ends of the deck.
    [Theory]
    [InlineData(10, 1, 6)]
    [InlineData(10, -1, 6)]
    [InlineData(-2, 0, 5)]
    [InlineData(20, 12, 8)]
    public void AsideOfADeck_OrPastItsEnds_TheHeightIsThatOfTheNearestPoint(float x, float z, float heightM) =>
        Assert.Equal(heightM, Deck.HeightAt(new Vector2(x, z), _ => GroundM), 0.001f);

    [Fact]
    public void ADiscOverANodeOfADeck_IsLevelAtItsHeight() =>
        Assert.Equal(5, Shape(new DeckRamp(5, 5), (0, 0)).HeightAt(new Vector2(1, 1), _ => GroundM));

    // The roads on the ground share their border where they meet; a deck has its own heights.
    [Fact]
    public void TheShapesOnTheGroundAreDrawnTogether_AndEachDeckOnItsOwn()
    {
        var west = Shape(null, (0, 0), (10_000, 0));
        var east = Shape(null, (10_000, 0), (20_000, 0));
        var other = Shape(new DeckRamp(1, 1), (0, 5_000), (10_000, 5_000));

        var surfaces = RoadShapePieces.BySurface([west, Deck, east, other]);

        Assert.Equal(
            [[west, east], [Deck], [other]], surfaces.Select(surface => surface.ToArray()).ToArray());
    }

    [Fact]
    public void WithNothing_ThereIsNoSurface() => Assert.Empty(RoadShapePieces.BySurface([]));

    private static RoadShape Shape(DeckRamp? deck, params (int X, int Z)[] axis) =>
        new(axis.Select(point => new Mm2(point.X, point.Z)).ToArray(), 2_000, deck);
}
