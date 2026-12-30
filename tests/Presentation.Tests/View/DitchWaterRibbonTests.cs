using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Tests.Camera;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Presentation.Tests.View;

/// <summary>The mesh of the ribbon of water of the ditches (obras-hidraulicas 017g).</summary>
public sealed class DitchWaterRibbonTests
{
    // 32 × 32 cells of 2 m in 2 × 2 chunks of 32 m.
    private const double MapM = 64;
    private const int MapCells = 32;
    private const int CellMm = 2_000;
    private const int SampleMm = 250;
    private const int ToeMm = 150;
    private const double BankSlope = 2;

    // The relief is in tenths of a millimetre: a bed 0.3 m under flat ground at 10.3 m.
    private const int Bed = 100_000;
    private const double GroundM = 10.3;
    private const float ToleranceM = 0.001f;

    private static readonly DugFieldSettings Settings = new(SampleMm, 1_000, BankSlope, ToeMm);

    [Fact]
    public void Update_OfAStraightDitch_GivesVerticesAlongIt()
    {
        var ditches = Over(Flat);

        var changed = ditches.Update([Ditch(1, 500, (4_000, 15_000), (14_000, 15_000))]);

        var vertices = ditches.RibbonOf(0)!.Vertices;
        Assert.NotEmpty(vertices);
        Assert.Equal([0], changed);
        Assert.Equal(4f, vertices.Min(vertex => vertex.Point.X), ToleranceM);
        Assert.Equal(14f, vertices.Max(vertex => vertex.Point.X), ToleranceM);
        Assert.Null(ditches.RibbonOf(1));
    }

    [Theory]
    [InlineData(200, GroundM, 100)]
    [InlineData(500, GroundM, 250)]
    [InlineData(1_000, GroundM, 500)]
    [InlineData(500, 11.2, 700)]
    public void Update_OfAWidth_IsWiderThanItsMouthByLittle(int widthMm, double groundM, int mouthHalfMm)
    {
        var ditches = Over((_, _) => groundM);

        ditches.Update([Ditch(1, widthMm, (4_000, 15_000), (14_000, 15_000))]);

        var vertices = ditches.RibbonOf(0)!.Vertices;
        Assert.NotEmpty(vertices);
        foreach (var vertex in vertices)
        {
            var half = Math.Abs(vertex.Point.Z - 15f) * 1_000;
            Assert.InRange(half, mouthHalfMm + 1, mouthHalfMm + SampleMm + 1);
        }
    }

    [Fact]
    public void Update_OnAHillside_ReachesBeyondTheMouthOfTheUphillBank()
    {
        // Ground that rises 0.5 m each metre to the south, 0.3 m over the bed at the axis.
        var ditches = Over((_, z) => GroundM + (0.5 * (z - 15)));

        ditches.Update([Ditch(1, 500, (4_000, 15_000), (14_000, 15_000))]);

        // Where the bank, 2 up for 1 out from its toe 100 mm from the axis, meets that ground: 300 mm from the axis.
        var vertices = ditches.RibbonOf(0)!.Vertices;
        Assert.NotEmpty(vertices);
        Assert.All(vertices, vertex => Assert.True(Math.Abs(vertex.Point.Z - 15f) > 0.3f));
    }

    [Fact]
    public void Update_OfADitchThatOpensOverAHole_EndsAtTheFaceOfTheBank()
    {
        // The first cell of the chain, from 4 to 6 m, and the last, from 14 to 16 m, lie under the bed.
        var ditches = Over((x, _) => x is (> 4 and < 6) or (> 14 and < 16) ? 9 : GroundM);

        ditches.Update([Ditch(1, 500, (4_500, 15_000), (15_000, 15_000))]);

        var vertices = ditches.RibbonOf(0)!.Vertices;
        Assert.Equal(6f, vertices.Min(vertex => vertex.Point.X), ToleranceM);
        Assert.Equal(14f, vertices.Max(vertex => vertex.Point.X), ToleranceM);
    }

    [Fact]
    public void Update_OfADitch_GivesEachVertexTheTwoCellsItLiesBetween()
    {
        var ditches = Over(Flat);
        var ditch = Ditch(1, 500, (4_500, 15_000), (15_500, 15_000));

        ditches.Update([ditch]);

        // 5 faces over 11 m: cell k is at k · 2.2 m from the start.
        var vertices = ditches.RibbonOf(0)!.Vertices;
        var cells = ditch.Cells.Select(cell => cell.Value).ToList();
        foreach (var vertex in vertices)
        {
            var from = cells.IndexOf(vertex.CellFrom);
            Assert.True(from >= 0);
            Assert.Equal(cells[from + 1], vertex.CellTo);
            Assert.InRange(vertex.Weight, 0f, 1f);
            Assert.Equal((vertex.Point.X - 4.5) / 2.2, from + vertex.Weight, 0.001);
        }

        for (var k = 0; k <= 5; k++)
        {
            Assert.Contains(vertices, vertex => Math.Abs(vertex.Point.X - (4.5f + (2.2f * k))) < ToleranceM);
        }

        AssertSameAcross(vertices);
    }

    [Theory]
    [InlineData(GroundM)]
    [InlineData(20)]
    public void Update_OfAnArcOfTwoMetres_TurnsNoTriangleOver(double groundM)
    {
        var ditches = Over((_, _) => groundM);
        var arc = Enumerable.Range(0, 25)
            .Select(i => i * Math.PI / 24)
            .Select(a => (
                (int)Math.Round(15_000 + (2_000 * Math.Cos(a))), (int)Math.Round(15_000 + (2_000 * Math.Sin(a)))))
            .ToArray();

        ditches.Update([Ditch(1, 1_000, arc)]);

        AssertNoneTurnedOver(ditches.RibbonOf(0)!);
    }

    [Fact]
    public void Update_OfADitchOverTwoChunks_RepeatsTheSectionOfTheirBorder()
    {
        var ditches = Over(Flat);

        var changed = ditches.Update([Ditch(1, 500, (20_000, 13_000), (44_000, 19_000))]);

        Assert.Equal([0, 1], changed);
        var (west, east) = (ditches.RibbonOf(0)!.Vertices, ditches.RibbonOf(1)!.Vertices);
        var lastOfWest = west.TakeLast(2).Select(vertex => vertex.Point).ToList();
        var firstOfEast = east.Take(2).Select(vertex => vertex.Point).ToList();
        Assert.Equal(lastOfWest[0].X, firstOfEast[0].X, ToleranceM);
        Assert.Equal(lastOfWest[0].Z, firstOfEast[0].Z, ToleranceM);
        Assert.Equal(lastOfWest[1].X, firstOfEast[1].X, ToleranceM);
        Assert.Equal(lastOfWest[1].Z, firstOfEast[1].Z, ToleranceM);
        Assert.Equal(32f, (lastOfWest[0].X + lastOfWest[1].X) / 2, ToleranceM);
    }

    [Fact]
    public void Update_OfTwoDitchesThatCross_LeavesTheCrossingToTheFirst()
    {
        var ditches = Over(Flat);

        ditches.Update(
        [
            Ditch(1, 1_000, (4_000, 15_000), (24_000, 15_000)),
            Ditch(2, 200, (14_300, 7_000), (14_300, 23_000)),
        ]);

        var stretches = Stretches(ditches.RibbonOf(0)!);
        Assert.All(stretches.Where(IsAlongX), stretch => Assert.True(stretch.Draws));
        var other = stretches.Where(stretch => !IsAlongX(stretch)).ToList();
        var hidden = other.Where(stretch => !stretch.Draws).ToList();
        Assert.Equal(14.5f, hidden.Min(stretch => stretch.FromZ), ToleranceM);
        Assert.Equal(15.5f, hidden.Max(stretch => stretch.ToZ), ToleranceM);
        Assert.Equal(1f, hidden.Sum(stretch => stretch.ToZ - stretch.FromZ), ToleranceM);
        var drawn = other.Where(stretch => stretch.Draws).Sum(stretch => stretch.ToZ - stretch.FromZ);
        Assert.Equal(15f, drawn, ToleranceM);
    }

    [Fact]
    public void Update_OfADitchThatGoesOnFromAnother_HidesNothing()
    {
        var ditches = Over(Flat);

        ditches.Update(
        [
            Ditch(1, 500, (4_000, 15_000), (14_000, 15_000)),
            Ditch(2, 500, (14_000, 15_000), (24_000, 15_000)),
        ]);

        var vertices = ditches.RibbonOf(0)!.Vertices;
        Assert.NotEmpty(vertices);
        Assert.All(vertices, vertex => Assert.True(vertex.Draws));
    }

    [Fact]
    public void Update_RemakesOnlyTheChunksThatTheChangeReaches()
    {
        var ditches = Over(Flat);
        var first = Ditch(1, 500, (4_000, 15_000), (14_000, 15_000));
        var second = Ditch(2, 500, (40_000, 47_000), (50_000, 47_000));
        ditches.Update([first]);
        var kept = ditches.RibbonOf(0);

        Assert.Equal([3], ditches.Update([first, second]));
        Assert.Same(kept, ditches.RibbonOf(0));
        Assert.Empty(ditches.Update([first, second]));
        Assert.Equal([3], ditches.Update([first]));
        Assert.Null(ditches.RibbonOf(3));
    }

    private static ValleyDitches Over(Func<double, double, double> heightM) =>
        new(Settings, CameraFixtures.Relief(MapM, heightM, MapCells));

    private static double Flat(double x, double z) => GroundM;

    // The chain: every cell the trace goes through, one face between each two, all with the same bed.
    private static PublishedDitch Ditch(long id, int widthMm, params (int X, int Z)[] points)
    {
        var cells = new List<CellIndex>();
        for (var i = 1; i < points.Length; i++)
        {
            for (var step = 0; step <= 100; step++)
            {
                var x = double.Lerp(points[i - 1].X, points[i].X, step / 100.0);
                var z = double.Lerp(points[i - 1].Z, points[i].Z, step / 100.0);
                var cell = new CellIndex(((int)(z / CellMm) * MapCells) + (int)(x / CellMm));
                if (cells.Count == 0 || cells[^1] != cell)
                {
                    cells.Add(cell);
                }
            }
        }

        var faces = Enumerable.Repeat(new PublishedDitchFace(CellMm, Bed), cells.Count - 1).ToList();
        var trace = points.Select(point => new Mm2(point.X, point.Z)).ToList();

        return new(id, 0, widthMm, trace, faces, cells);
    }

    private static void AssertSameAcross(IReadOnlyList<DitchRibbonVertex> vertices)
    {
        for (var i = 0; i < vertices.Count; i += 2)
        {
            var (left, right) = (vertices[i], vertices[i + 1]);
            Assert.Equal((left.CellFrom, left.CellTo, left.Weight), (right.CellFrom, right.CellTo, right.Weight));
        }
    }

    // Clockwise seen from above, with X to the east and Z to the south; a triangle shrunk to a line is let through.
    private static void AssertNoneTurnedOver(DitchWaterRibbon ribbon)
    {
        Assert.NotEmpty(ribbon.Indices);
        for (var i = 0; i < ribbon.Indices.Count; i += 3)
        {
            var (a, b, c) = (
                ribbon.Vertices[ribbon.Indices[i]].Point, ribbon.Vertices[ribbon.Indices[i + 1]].Point,
                ribbon.Vertices[ribbon.Indices[i + 2]].Point);
            var turn = ((double)(b.X - a.X) * (c.Z - a.Z)) - ((double)(b.Z - a.Z) * (c.X - a.X));
            Assert.True(turn > -0.00001, $"Triangle {i / 3} is turned over: {turn}.");
        }
    }

    private static List<(float FromX, float ToX, float FromZ, float ToZ, bool Draws)> Stretches(
        DitchWaterRibbon ribbon) =>
    [
        .. ribbon.Vertices.Chunk(4).Select(four => (
            (four[0].Point.X + four[1].Point.X) / 2, (four[2].Point.X + four[3].Point.X) / 2,
            (four[0].Point.Z + four[1].Point.Z) / 2, (four[2].Point.Z + four[3].Point.Z) / 2,
            four[0].Draws)),
    ];

    private static bool IsAlongX((float FromX, float ToX, float FromZ, float ToZ, bool Draws) stretch) =>
        Math.Abs(stretch.ToX - stretch.FromX) > ToleranceM;
}
