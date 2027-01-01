using TheGrass.Simulation.Vegetation;
using Xunit;

namespace TheGrass.Simulation.Tests.Vegetation;

/// <summary>The spontaneous grass of one cell (vegetacion 007).</summary>
public sealed class HerbaceousGrowthTests
{
    // Δ of a daily step with seasons of 15 days, in natural days.
    internal const double DailyStep = 6.0875;

    private const int SummerSteps = 15;

    internal static readonly HerbParameters Herb = new()
    {
        MinSoilFactor = 0.05,
        MinMoisturePct = 15,
        MaxMoisturePct = 100,
        MoistureMarginPct = 5,
        MoistureMemoryDays = 10,
        MinFertility = 0,
        OptimalFertility = 20,
        ShadeTolerance = 0.5,
        CropCoefficient = 1,
        GrowthPerDay = 0.05,
        WitheringPerDay = 0.03,
        BiomassKgPerM2 = 0.3,
    };

    private static readonly HerbSite Loam = new(
        IsFree: true, EffectiveMoisturePct: 30, Fertility: 25, CanopyCover: 0, DeckShade: 0);

    [Fact]
    public void Next_MoistLoam_GreensAsInCa17()
    {
        var afterOne = Run(0, Loam, 1);
        var afterFive = Run(0, Loam, 5);

        Assert.Equal(0.26, afterOne.Cover, 0.01);
        Assert.Equal(0.78, afterFive.Cover, 0.01);
    }

    [Fact]
    public void Next_DrierAfterGreening_WithersAsInCa17()
    {
        var green = Run(0, Loam, 5).Cover;

        var step = Run(green, Loam with { EffectiveMoisturePct = 12 }, 1);

        Assert.Equal(0.716, step.Cover, 0.005);
        Assert.Equal(0.019, step.WitheredKgPerM2, 0.001);
    }

    [Theory]
    [InlineData(0.2, 0.8)]
    [InlineData(0.5, 0.5)]
    public void Next_RisingOrStill_WithersNothing(double cover, double target)
    {
        var step = HerbaceousGrowth.Next(cover, target, HerbDecay.Over(DailyStep, Herb), Herb);

        Assert.Equal(0, step.WitheredKgPerM2);
    }

    [Fact]
    public void Over_DailyStep_LeavesWhatEachRateDoesNotCover()
    {
        var decay = HerbDecay.Over(DailyStep, Herb);

        // e^(-0.05 * 6.0875) and e^(-0.03 * 6.0875).
        Assert.Equal(0.737584, decay.Growing, 1e-6);
        Assert.Equal(0.833080, decay.Withering, 1e-6);
    }

    [Fact]
    public void Next_OnlyFalling_WithersInAllWhatTheCoverLost()
    {
        var cover = 0.9;
        var withered = 0.0;
        for (var i = 0; i < 100; i++)
        {
            var step = HerbaceousGrowth.Next(cover, 0.1, HerbDecay.Over(DailyStep, Herb), Herb);
            cover = step.Cover;
            withered += step.WitheredKgPerM2;
        }

        var expected = (0.9 - cover) * Herb.BiomassKgPerM2;
        Assert.Equal(expected, withered, expected * 1e-9);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(0)]
    public void Next_DrySummerFromBare_StaysExactlyBare(double moisturePct)
    {
        var step = Run(0, Loam with { EffectiveMoisturePct = moisturePct }, SummerSteps);

        Assert.Equal(0, step.Cover);
    }

    [Fact]
    public void Next_DrySummerFromFull_LeavesTheDryBiomassOfCa18()
    {
        var site = Loam with { EffectiveMoisturePct = 10 };
        var cover = 1.0;
        var withered = 0.0;
        for (var i = 0; i < SummerSteps; i++)
        {
            var step = Run(cover, site, 1);
            cover = step.Cover;
            withered += step.WitheredKgPerM2;
        }

        Assert.Equal(0.065, cover, 0.001);
        Assert.Equal(0.281, withered, 0.001);
    }

    [Theory]
    [InlineData(0, 0.05)]
    [InlineData(2.5, 0.125)]
    [InlineData(25, 1)]
    public void Next_OverALongTime_TendsToWhatTheSoilAllows(double fertility, double expected)
    {
        var step = Run(0, Loam with { Fertility = fertility }, 200);

        Assert.Equal(expected, step.Cover, 1e-9);
    }

    [Theory]
    [InlineData(25, 0.6, 0, 0.7)]
    [InlineData(25, 0, 0.6, 0.7)]
    [InlineData(25, 0, 1, 0.5)]
    [InlineData(25, 0, 0, 1)]
    [InlineData(25, 0.6, 0.6, 0.58)]
    [InlineData(2.5, 0, 0.6, 0.125)]
    public void Target_UnderShade_IsTheMostLimitingFactor(
        double fertility, double canopyCover, double deckShade, double expected)
    {
        var site = Loam with { Fertility = fertility, CanopyCover = canopyCover, DeckShade = deckShade };

        Assert.Equal(expected, HerbaceousGrowth.Target(site, Herb), 1e-12);
    }

    [Fact]
    public void Target_DryAndShaded_IsTheLeastOfBothAndNotTheirProduct()
    {
        var site = Loam with { EffectiveMoisturePct = 12, CanopyCover = 0.6 };

        Assert.Equal(0.4, HerbaceousGrowth.Target(site, Herb), 1e-12);
    }

    [Fact]
    public void Target_CellThatIsNotFree_IsBare()
    {
        Assert.Equal(0, HerbaceousGrowth.Target(Loam with { IsFree = false }, Herb));
    }

    [Fact]
    public void Next_CellThatIsNoLongerFree_GivesWhatItLosesAsDryBiomass()
    {
        var step = Run(0.8, Loam with { IsFree = false }, 1);

        Assert.True(step.Cover < 0.8);
        Assert.Equal((0.8 - step.Cover) * Herb.BiomassKgPerM2, step.WitheredKgPerM2, 1e-12);
    }

    /// <returns>The last of so many daily steps on a site that does not change.</returns>
    private static HerbStep Run(double cover, HerbSite site, int steps)
    {
        var last = new HerbStep(cover, 0);
        for (var i = 0; i < steps; i++)
        {
            var target = HerbaceousGrowth.Target(site, Herb);
            last = HerbaceousGrowth.Next(last.Cover, target, HerbDecay.Over(DailyStep, Herb), Herb);
        }

        return last;
    }
}
