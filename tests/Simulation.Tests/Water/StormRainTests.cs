using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

public class StormRainTests
{
    // 1 mm of rain on a cell: 0.1 L over 4 m² is 0.025 mm.
    private const int UnitsPerMm = 40;

    private const int StepsPerDay = 1_440;
    private const int DaysPerSeason = 15;

    // What the flow stops moving and the truncation to whole units may leave behind in a cell.
    private const int FilmPerCell = 16;

    // CA-46: the differences of 801 units times the cumulative fraction, each floored.
    [Fact]
    public void StormSteps_GetTheDifferencesOfTheCumulativeFraction()
    {
        var climate = new FakeClimate(new Storm(100, 801, [0, 1_000, 30_000, 30_001, 65_536]));

        var fallen = Enumerable.Range(98, 8).Select(step => UnitsAt(climate, step)).ToArray();

        Assert.Equal([0, 0, 12, 354, 0, 435, 0, 0], fallen);
    }

    [Fact]
    public void Rain_FallsOnTheOneClimateRegionAndNothingOutsideAStorm()
    {
        var climate = new FakeClimate(Storm.Uniform(start: 5, units: 120, steps: 2));

        Assert.Equal([new RegionalRain(0, 60)], StormRain.At(climate, 5));
        Assert.Empty(StormRain.At(climate, 4));
        Assert.Empty(StormRain.At(climate, 7));
    }

    // CA-07b: 20 mm in 1, 2 and 3 h of steps of one minute.
    [Theory]
    [InlineData(60)]
    [InlineData(120)]
    [InlineData(180)]
    public void Storm_IsSpreadOverItsDurationAndAddsUpExactly(int steps)
    {
        const int total = 20 * UnitsPerMm;
        var climate = new FakeClimate(Storm.Uniform(start: 300, total, steps));

        var fallen = Enumerable.Range(0, StepsPerDay).Select(step => UnitsAt(climate, step)).ToArray();

        Assert.Equal(total, fallen.Sum());
        Assert.InRange(fallen.Max(), 1, total / 2);
        Assert.All(fallen.Take(300).Concat(fallen.Skip(300 + steps)), units => Assert.Equal(0, units));
    }

    // CA-06a: a spring of 80 mm, times 0.6 in a dry year and 1.4 in a wet one.
    [Theory]
    [InlineData(1.0, 80)]
    [InlineData(0.6, 48)]
    [InlineData(1.4, 112)]
    public void Season_GetsTheRainOfItsStormsOnTheirDaysOnly(double yearFactor, int seasonMm)
    {
        var storms = new[] { (Day: 2, Mm: 30), (Day: 7, Mm: 20), (Day: 11, Mm: 30) };
        var climate = new FakeClimate(storms
            .Select(storm => Storm.Uniform(
                (storm.Day * StepsPerDay) + 600, (int)Math.Round(storm.Mm * yearFactor * UnitsPerMm), steps: 90))
            .ToArray());

        var daily = Enumerable.Range(0, DaysPerSeason)
            .Select(day => Enumerable.Range(day * StepsPerDay, StepsPerDay).Sum(step => UnitsAt(climate, step)))
            .ToArray();

        var expected = new int[DaysPerSeason];
        foreach (var (day, mm) in storms)
        {
            expected[day] = (int)Math.Round(mm * yearFactor * UnitsPerMm);
        }

        Assert.Equal(expected, daily);
        Assert.Equal(seasonMm * UnitsPerMm, daily.Sum());
    }

    // CA-07a, surface part: a rock slope of 15 cells and the gully below it take a storm of 20 mm in 1 h.
    [Fact]
    public void RockSlope_SendsItsRainToTheGully()
    {
        const int perCell = 20 * UnitsPerMm;
        const int cells = 16;
        var climate = new FakeClimate(Storm.Uniform(start: 1, perCell, steps: 60));
        using var valley = new WaterTestValley(
            cells, 1, (x, _) => x == cells - 1 ? 0 : 1 + ((cells - 2 - x) * 0.2), (_, _) => 0);

        valley.Run(240, step => new WaterStepInput { Rain = StormRain.At(climate, step) });

        Assert.Equal((long)cells * perCell, valley.Total);
        Assert.InRange(
            valley.WaterAt(cells - 1, 0), (cells * perCell) - ((cells - 1) * FilmPerCell), cells * perCell);
    }

    // Rain reaches chunks that were dry, which have to be computed from then on.
    [Fact]
    public void Rain_OnADryMap_WetsEveryCell()
    {
        using var valley = new WaterTestValley(48, 48, (_, _) => 0, (_, _) => 0);

        valley.Run(2, _ => new WaterStepInput { Rain = [new RegionalRain(0, 10)] });

        Assert.All(valley.Water(), units => Assert.Equal(20, units));
    }

    // A step with no water leaves every chunk inactive; the rain has to bring them back.
    [Fact]
    public void Rain_AfterADryStep_ReachesTheSkippedChunksAndRunsDownThem()
    {
        using var valley = new WaterTestValley(48, 48, (x, _) => (47 - x) * 0.1, (_, _) => 0);

        valley.Run(1);
        valley.Run(1, _ => new WaterStepInput { Rain = [new RegionalRain(0, 400)] });
        valley.Run(3);

        Assert.Equal(48L * 48 * 400, valley.Total);
        Assert.True(valley.WaterAt(47, 0) > 400);
    }

    // agua-nucleo §3: the sources serve what was there before the rain of the step.
    [Fact]
    public void RainOfAStep_IsNotServedToAWithdrawalOfThatStep()
    {
        using var valley = new WaterTestValley(2, 1, (_, _) => 0, (_, _) => 0);

        valley.Run(1, _ => new WaterStepInput
        {
            Withdrawals = [new WaterWithdrawal(new CellIndex(0), 0, 1, 10)],
            Rain = [new RegionalRain(0, 10)],
        });

        Assert.Equal(20, valley.Total);
    }

    [Fact]
    public void NegativeRain_IsRejected() =>
        Assert.Throws<ArgumentException>(() => new WaterStepInput { Rain = [new RegionalRain(0, -1)] });

    private static int UnitsAt(IRainSource climate, long step) =>
        StormRain.At(climate, step).Sum(rain => rain.UnitsPerCell);

    private sealed record Storm(long Start, long Units, int[] CumulativeQ16)
    {
        private const int Whole = 65_536;

        public static Storm Uniform(long start, int units, int steps) =>
            new(start, units, Enumerable.Range(0, steps + 1).Select(j => (int)((long)Whole * j / steps)).ToArray());
    }

    // Stands in for mundo/clima, which is not built yet.
    private sealed class FakeClimate(params Storm[] storms) : IRainSource
    {
        public bool TryGetStormStep(long worldStep, out StormStep storm)
        {
            foreach (var candidate in storms)
            {
                var j = worldStep - candidate.Start;
                if (j >= 0 && j < candidate.CumulativeQ16.Length - 1)
                {
                    storm = new StormStep(
                        candidate.Units, candidate.CumulativeQ16[j], candidate.CumulativeQ16[j + 1], j == 0);
                    return true;
                }
            }

            storm = default;
            return false;
        }
    }
}
