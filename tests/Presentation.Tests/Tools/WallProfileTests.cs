using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 088d3a: the elevation of a free wall. Cells are 2 m.</summary>
public class WallProfileTests
{
    private const int Metre = Elevation.UnitsPerMetre;
    private const int MaxHeight = 3 * Metre / 2;

    // CA-H088d3-1: one crown for every stroke, that of the ground of the first point.
    [Fact]
    public void TwoStrokesFromDifferentGrounds_ShareTheCrownOfTheFirst()
    {
        var ground = Flat(point => point.X < 20 ? 1f : 0.5f);

        var runs = WallProfile.Of([Line(2, 10), Line(30, 36)], Metre / 2, MaxHeight, ground);

        Assert.Equal(2, runs.Length);
        Assert.All(runs.SelectMany(run => run.Stations), station => Assert.Equal(1.5f, station.CrownM));
        Assert.All(runs[1].Stations, station => Assert.Equal(0.5f, station.GroundM));
    }

    // CA-H088d3-1: the crown is over the ground of the cell, asked at its centre.
    [Fact]
    public void TheCrown_IsOverTheGroundOfTheCellOfTheFirstPoint()
    {
        var ground = new WallGround(point => point.X, _ => 0f);

        Assert.Equal((1 * Metre) + Metre, WallProfile.CrownOf(new Mm2(200, 200), Metre, ground));
    }

    // CA-H088d3-1
    [Fact]
    public void WhereTheGroundReachesTheCrown_ThereIsNoPanel()
    {
        var ground = Flat(point => point.X is >= 6 and < 10 ? 2f : 0f);

        var runs = WallProfile.Of([Line(2, 14)], Metre, MaxHeight, ground);

        Assert.Equal(2, runs.Length);
        Assert.Equal((2f, 6f), Ends(runs[0]));
        Assert.Equal((10f, 14f), Ends(runs[1]));
    }

    // CA-H088d3-1 (D100)
    [Fact]
    public void APanelOverTheTallestWall_IsMarked()
    {
        var ground = Flat(point => point.X < 10 ? 0f : -1f);

        var runs = WallProfile.Of([Line(2, 14)], Metre, MaxHeight, ground);

        Assert.Equal([false, true], runs.Select(run => run.IsTooHigh));
        Assert.Equal((2f, 10f), Ends(runs[0]));
        Assert.Equal((10f, 14f), Ends(runs[1]));
    }

    [Fact]
    public void AWallAsTallAsTheMaterialHolds_IsNotMarked()
    {
        var ground = Flat(point => point.X < 10 ? 0f : -0.5f);

        var runs = WallProfile.Of([Line(2, 14)], Metre, MaxHeight, ground);

        Assert.False(Assert.Single(runs).IsTooHigh);
    }

    // CA-H088d3-1: the mark is of the cell, the lower edge of what is seen.
    [Fact]
    public void OnASlope_TheCellMarksThePanel_AndTheSeenGroundIsDrawn()
    {
        var ground = new WallGround(point => point.X < 4 ? 0f : -1f, point => point.X < 4 ? 0f : -0.2f);

        var runs = WallProfile.Of([Line(1, 7)], Metre, MaxHeight, ground);

        Assert.Equal([false, true], runs.Select(run => run.IsTooHigh));
        Assert.All(runs[1].Stations.Skip(1), station => Assert.Equal(-0.2f, station.GroundM));
    }

    // CA-H088d3-1: the simulation builds in every cell the line touches, both sides of an edge (10 m).
    [Fact]
    public void AWallAlongAnEdge_IsMarkedByTheCellOfEitherSide()
    {
        var ground = Flat(point => point.X is >= 8 and < 10 ? -1f : 0f);

        var runs = WallProfile.Of([[new Mm2(10_000, 1_000), new Mm2(10_000, 7_000)]], Metre, MaxHeight, ground);

        Assert.True(Assert.Single(runs).IsTooHigh);
    }

    [Fact]
    public void AWallAlongAnEdge_StandsWhileTheGroundOfOneSideIsUnderItsCrown()
    {
        var ground = new WallGround(point => point.X < 10 ? 0f : 2f, _ => 0f);

        var runs = WallProfile.Sample([new Mm2(10_000, 1_000), new Mm2(10_000, 7_000)], Metre, ground);

        Assert.Single(runs);
    }

    // The cell beyond has no panel of its own: the one that ends on its edge shows it.
    [Fact]
    public void AStretchEndingOnAnEdge_IsMarkedByTheCellBeyond()
    {
        var ground = Flat(point => point.X < 10 ? 0f : -1f);

        var runs = WallProfile.Of([Line(2, 10)], Metre, MaxHeight, ground);

        Assert.Equal([false, true], runs.Select(run => run.IsTooHigh));
        Assert.Equal((9f, 10f), Ends(runs[1]));
    }

    // Through a corner the line touches the four cells, two of them at that point only.
    [Fact]
    public void AStretchThroughACorner_IsMarkedByTheCellsItOnlyTouches()
    {
        var ground = Flat(point => point is { X: >= 2, Z: < 2 } ? -1f : 0f);

        var runs = WallProfile.Of([[new Mm2(1_000, 1_000), new Mm2(3_000, 3_000)]], Metre, MaxHeight, ground);

        Assert.Contains(runs, run => run.IsTooHigh);
    }

    // CA-H088d3-1: no panel where only the ground seen reaches the crown at both ends, unless the panel is too high.
    [Theory]
    [InlineData(0f, 0)]
    [InlineData(-1f, 1)]
    public void WhereTheSeenGroundReachesTheCrown_OnlyATooHighPanelStays(float cellGroundM, int expectedRuns)
    {
        // The first point is on a cell of its own ground, at 0: the crown is at 1 m.
        var ground = new WallGround(point => point.X < 2 ? 0f : cellGroundM, _ => 2f);

        var runs = WallProfile.Sample([new Mm2(3_000, 1_000), new Mm2(7_000, 1_000)], Metre, ground, MaxHeight);

        Assert.Equal(expectedRuns, runs.Length);
    }

    [Fact]
    public void TheLowerEdge_NeverPassesTheCrown()
    {
        var ground = new WallGround(_ => 0f, point => point.X < 4 ? 2f : 0f);

        var runs = WallProfile.Sample([new Mm2(1_000, 1_000), new Mm2(7_000, 1_000)], Metre, ground);

        var stations = Assert.Single(runs).Stations;
        Assert.All(stations, station => Assert.True(station.GroundM <= station.CrownM));
        Assert.Contains(stations, station => station.GroundM == station.CrownM);
    }

    // The lower edge bends at the centres and at the edges of the cells, also on a slant.
    [Fact]
    public void TheStations_AreAtEveryHalfCellOfBothAxes()
    {
        var runs = WallProfile.Sample([new Mm2(500, 500), new Mm2(2_500, 1_500)], Metre, Flat(_ => 0f));

        Assert.Equal(
            [new Vector2(0.5f, 0.5f), new Vector2(1f, 0.75f), new Vector2(1.5f, 1f), new Vector2(2f, 1.25f),
                new Vector2(2.5f, 1.5f)],
            Assert.Single(runs).Stations.Select(station => station.Metres));
    }

    [Fact]
    public void ABend_IsOneRun_WithoutRepeatedStations()
    {
        var runs = WallProfile.Sample([new Mm2(1_000, 1_000), new Mm2(3_000, 1_000), new Mm2(3_000, 3_000)], Metre, Flat(_ => 0f));

        var stations = Assert.Single(runs).Stations;
        Assert.Equal(5, stations.Length);
        Assert.Equal(stations.Length, stations.Distinct().Count());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void WithoutAStretch_ThereIsNoWall(int points) =>
        Assert.Empty(WallProfile.Of([Line(2, 10).Take(points).ToList()], Metre, MaxHeight, Flat(_ => 0f)));

    private static WallGround Flat(Func<WorldPoint, float> height) => new(height, height);

    // Along z = 1 m.
    private static List<Mm2> Line(int fromX, int toX) => [new(fromX * 1000, 1000), new(toX * 1000, 1000)];

    private static (float From, float To) Ends(WallRun run) => (run.Stations[0].Metres.X, run.Stations[^1].Metres.X);
}
