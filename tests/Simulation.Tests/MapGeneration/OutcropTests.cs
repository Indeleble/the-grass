using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.MapGeneration;
using Xunit;

namespace TheGrass.Simulation.Tests.MapGeneration;

/// <summary>Outcrops and the earth marked as rock (generacion-del-mapa 013).</summary>
public sealed class OutcropTests
{
    private const int Side = 8;
    private const double CellM = 2;
    private const double UnitsPerMetre = 10_000;

    private static readonly MapGenerationData Data = MapTestData.Base;

    // CA-08a.
    [Theory]
    [InlineData("valle-1")]
    [InlineData("valle-2")]
    public void StartOutcrop_StandsOnAHillsideWithinReach(string seed)
    {
        AssertStartOutcrop(FinishedMaps.Of(seed));
    }

    // CA-08b.
    [Trait("Category", "Slow")]
    [Theory]
    [InlineData("valle-1")]
    [InlineData("valle-2")]
    public void Outcrops_AreAsManyAsTheHillsAskForAndOnlyThere(string seed)
    {
        AssertOutcrops(FinishedMaps.Of(seed));
    }

    // CA-08c and CA-08d: the volume is what stands over the base, which is exposed cell by cell.
    [Fact]
    public void Outcrop_ExposesItsBaseAndItsVolumeIsWhatStandsOverIt()
    {
        var map = FinishedMaps.Of("valle-1");
        var rises = map.After.Corrections.Where(r => r.Kind == CorrectionKind.Outcrop)
            .ToDictionary(r => r.Cell, r => r.Delta);
        var outcrops = map.Draft.Skeleton!.Outcrops;

        Assert.Equal(outcrops.Sum(o => o.Cells.Count), rises.Count);
        foreach (var outcrop in outcrops)
        {
            Assert.All(outcrop.Cells, c => Assert.Equal(map.After.Heights[c.Cell] - rises[c.Cell], c.Base));
            Assert.Equal(
                outcrop.Cells.Sum(c => (long)(map.After.Heights[c.Cell] - c.Base)) * Outcrops.CubicCentimetresPerUnit,
                outcrop.Volume.CubicCentimetres);
            Assert.All(outcrop.Cells, c => Assert.Equal(ValleyForm.Outcrop, map.After.Forms[c.Cell]));
        }
    }

    // CA-13c: a slope of 30 degrees of earth becomes rock and keeps its height.
    [Fact]
    public void SteepEarth_BecomesRockWithoutMoving()
    {
        var heights = Ramp(30);
        var before = (int[])heights.Clone();

        var rock = Mark(heights, Earth(), new bool[Side * Side]);

        Assert.All(rock, Assert.True);
        Assert.Equal(before, heights);
    }

    [Theory]
    [InlineData(20.0, false)]
    [InlineData(20.2, true)]
    public void Earth_IsRockOnlyOverTheNaturalSlope(double slopeDeg, bool marked)
    {
        var rock = Mark(Ramp(slopeDeg), Earth(), new bool[Side * Side]);

        Assert.All(rock, cell => Assert.Equal(marked, cell));
    }

    [Fact]
    public void PiecesAndRock_AreNotMarked()
    {
        var forms = Earth();
        var pieces = new bool[Side * Side];
        pieces[9] = true;
        forms[18] = ValleyForm.Plateau;
        forms[27] = ValleyForm.Outcrop;

        var rock = Mark(Ramp(30), forms, pieces);

        Assert.All(Enumerable.Range(0, rock.Length), c => Assert.Equal(c is not (9 or 18 or 27), rock[c]));
    }

    // CA-12f over a whole map; the 100 seeds are in the explicit test.
    [Trait("Category", "Slow")]
    [Theory]
    [InlineData("valle-1")]
    [InlineData("valle-2")]
    public void WholeMap_HasNoEarthOverTheNaturalSlope(string seed)
    {
        AssertNoSteepEarth(FinishedMaps.Of(seed));
    }

    [Trait("Category", "Slow")]
    [Fact]
    public void SameSeed_GivesTheSameOutcropsAndLog()
    {
        var first = FinishedMaps.Of("valle-1");
        var second = FinishedMaps.Finish("valle-1", null);

        Assert.Equal(first.After.Corrections, second.After.Corrections);
        Assert.Equal(
            first.Draft.Skeleton!.Outcrops.SelectMany(o => o.Cells),
            second.Draft.Skeleton!.Outcrops.SelectMany(o => o.Cells));
    }

    [Fact(Explicit = true)]
    public void HundredSeeds_MeetTheOutcropAndSlopeRules()
    {
        var failures = new List<string>();
        foreach (var seed in MapTestData.Seeds)
        {
            try
            {
                var map = FinishedMaps.Finish(seed, null);
                AssertStartOutcrop(map);
                AssertOutcrops(map);
                AssertNoSteepEarth(map);
            }
            catch (Xunit.Sdk.XunitException error)
            {
                failures.Add(seed + ": " + error.Message);
            }
        }

        Assert.Empty(failures);
    }

    private static void AssertStartOutcrop(FinishedMap map)
    {
        var outcrop = map.Draft.Skeleton!.Outcrops[0];
        var start = map.Draft.Skeleton.Start;
        var side = map.After.SideCells;

        Assert.True(outcrop.Volume.CubicCentimetres >= Data.Outcrops.MinStartOutcropVolume.CubicCentimetres);
        Assert.All(outcrop.Cells, c => Assert.True(IsHill(map.Before.Forms[c.Cell]), $"{map.Before.Forms[c.Cell]}"));
        Assert.Contains(outcrop.Cells, c =>
            Math.Sqrt(Math.Pow((c.Cell % side) - start.Column, 2) + Math.Pow((c.Cell / side) - start.Row, 2))
            * CellM <= Data.Outcrops.MaxOutcropToStartDistanceM);
    }

    private static void AssertOutcrops(FinishedMap map)
    {
        var outcrops = map.Draft.Skeleton!.Outcrops;
        var hillsKm2 = map.Before.Forms.Count(IsHill) * CellM * CellM / 1e6;
        var expected = (int)Math.Round(Data.Outcrops.OutcropsPerKm2 * hillsKm2, MidpointRounding.AwayFromZero);

        Assert.Equal(expected, outcrops.Count);
        Assert.All(outcrops, o => Assert.InRange(
            o.Volume.CubicCentimetres,
            Data.Outcrops.MinOutcropVolume.CubicCentimetres,
            Data.Outcrops.MaxOutcropVolume.CubicCentimetres));
        var cells = outcrops.SelectMany(o => o.Cells).Select(c => c.Cell).ToList();
        Assert.Equal(cells.Count, cells.Distinct().Count());
        Assert.All(cells, c => Assert.True(IsHill(map.Before.Forms[c])));
    }

    private static void AssertNoSteepEarth(FinishedMap map)
    {
        var (heights, forms, side) = (map.After.Heights, map.After.Forms, map.After.SideCells);
        var rock = map.After.Corrections.Where(r => r.Kind == CorrectionKind.RockMark).Select(r => r.Cell).ToHashSet();
        var tangent = Math.Tan(Data.Valley.MaxNaturalSlopeDeg * Math.PI / 180);
        var along = tangent * CellM * UnitsPerMetre;

        // The slope of a zone is taken between its own points (F1): two cells of earth.
        bool Earth(int cell) => !RockMarking.IsRock(forms[cell]) && !rock.Contains(cell);

        var steep = new List<int>();
        for (var cell = 0; cell < heights.Length; cell++)
        {
            if (Earth(cell)
                && Sides(cell, side).Any(next => Earth(next) && Math.Abs(heights[next] - heights[cell]) > along))
            {
                steep.Add(cell);
            }
        }

        Assert.True(steep.Count == 0, $"{steep.Count} steep cells, first {string.Join(",", steep.Take(5).Select(
            c => $"{forms[c]}@{c % side}/{c / side}"))}");
    }

    // The neighbours at a cell's distance; the diagonal ones are covered by the marking tests.
    private static IEnumerable<int> Sides(int cell, int side)
    {
        var (column, row) = (cell % side, cell / side);
        if (column + 1 < side)
        {
            yield return cell + 1;
        }

        if (column > 0)
        {
            yield return cell - 1;
        }

        if (row + 1 < side)
        {
            yield return cell + side;
        }

        if (row > 0)
        {
            yield return cell - side;
        }
    }

    private static bool IsHill(ValleyForm form) => form is ValleyForm.Hillside or ValleyForm.Plateau;

    private static ValleyForm[] Earth() => [.. Enumerable.Repeat(ValleyForm.Hillside, Side * Side)];

    // A plane that rises along the columns at a slope.
    private static int[] Ramp(double slopeDeg)
    {
        // A whole step, so that every pair of columns differs by the same amount.
        var step = (int)Math.Floor(Math.Tan(slopeDeg * Math.PI / 180) * CellM * UnitsPerMetre);
        return [.. Enumerable.Range(0, Side * Side).Select(cell => step * (cell % Side))];
    }

    private static bool[] Mark(int[] heights, ValleyForm[] forms, bool[] pieces) =>
        new RockMarking(Side, Data.Valley.MaxNaturalSlopeDeg).Mark(heights, forms, pieces);
}
