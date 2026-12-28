using System.Globalization;
using System.Linq;
using TheGrass.Simulation.Vegetation;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Vegetation;

/// <summary>Years of grass by a river that repeats itself: a photo of its water a season (vegetacion 038).</summary>
[Trait("Category", "Slow")]
public sealed class VegetationSoakTests(ITestOutputHelper output)
{
    private const int SeasonDays = 15;
    private const double KeptShare = 0.9;
    private const double GreenCover = 0.3;

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Banks_AtTheEndOfTheTenthSpring_KeepTheGrassOfTheSecond(int channelCells)
    {
        var river = TestRiver.Of(channelCells);
        var plot = Started(river);
        var second = (Green: 0, Area: 0L);
        for (var year = 1; year <= 10; year++)
        {
            Season(plot, river.Spring);
            if (year == 2)
            {
                second = GrassOf(plot);
            }

            if (year < 10)
            {
                Season(plot, river.Summer);
                Season(plot, river.Autumn);
                Season(plot, river.Winter);
            }
        }

        var tenth = GrassOf(plot);
        output.WriteLine(string.Create(
            CultureInfo.InvariantCulture,
            $"channel of {channelCells} cells: year 2 {second.Green} green cells and {second.Area} units, year 10 {tenth.Green} and {tenth.Area}"));
        Assert.True(tenth.Green > 0);
        Assert.InRange(tenth.Green, KeptShare * second.Green, double.MaxValue);
        Assert.InRange(tenth.Area, KeptShare * second.Area, double.MaxValue);
    }

    // CA-40, only its grass: the covers, the dry biomass and the moisture it feels, every day of five years.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Grass_ForFiveYears_StaysInItsRanges(int channelCells)
    {
        var river = TestRiver.Of(channelCells);
        var plot = Started(river);
        var moisture = GrassPlot.Approved.ProvisionalMoisture;
        var cells = Enumerable.Range(0, TestRiver.Shape.CellCount).Select(cell => new CellIndex(cell)).ToArray();
        var mostDry = 0;
        for (var year = 1; year <= 5; year++)
        {
            foreach (var photo in new[] { river.Spring, river.Summer, river.Autumn, river.Winter })
            {
                plot.Photo(photo);
                for (var day = 0; day < SeasonDays; day++)
                {
                    plot.Run(1);
                    foreach (var cell in cells)
                    {
                        var cover = plot.Grass.CoverAt(cell);
                        var dry = plot.Grass.DryAt(cell);
                        var felt = plot.Grass.EffectiveMoisturePctAt(cell);
                        mostDry = int.Max(mostDry, dry);
                        if (cover is < 0 or > HerbaceousLayer.FullCover
                            || dry is < 0 or > ushort.MaxValue
                            || !(felt >= moisture.DryGroundPct && felt <= moisture.NearWaterPct))
                        {
                            Assert.Fail($"cell {cell.Value}, year {year}: cover {cover}, dry {dry}, moisture {felt}");
                        }
                    }
                }
            }
        }

        Assert.True(mostDry > 0, "No summer withered any grass, so the dry biomass was not put to the test.");
    }

    private static GrassPlot Started(TestRiver river)
    {
        var plot = new GrassPlot(TestRiver.Shape, "silt");
        plot.Photo(river.Spring);
        plot.Start();

        return plot;
    }

    private static void Season(GrassPlot plot, int[] photo)
    {
        plot.Photo(photo);
        plot.Run(SeasonDays);
    }

    private static (int Green, long Area) GrassOf(GrassPlot plot)
    {
        var covers = Enumerable.Range(0, TestRiver.Shape.CellCount)
            .Select(cell => plot.Grass.CoverAt(new CellIndex(cell)))
            .ToArray();

        return (
            covers.Count(cover => cover > GreenCover * HerbaceousLayer.FullCover),
            covers.Sum(cover => (long)cover));
    }
}
