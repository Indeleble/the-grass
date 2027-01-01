using TheGrass.Simulation.Vegetation;
using Xunit;

namespace TheGrass.Simulation.Tests.Vegetation;

/// <summary>Effective moisture and the factors of moisture and soil (vegetacion 004).</summary>
public sealed class SiteFactorsTests
{
    // Δ of a daily step with seasons of 15 days, in natural days.
    private const double DailyStep = 6.0875;

    [Theory]
    [InlineData(60, 28.07)]
    [InlineData(10, 20.88)]
    public void Next_DryGroundAfterOneDailyStep_IsThatOfCa02(double memoryDays, double expected)
    {
        var next = EffectiveMoisture.Next(30, 10, EffectiveMoisture.CatchUp(DailyStep, memoryDays));

        Assert.Equal(expected, next, 0.01);
    }

    [Theory]
    [InlineData(50, 40, 100, 20, 1)]
    [InlineData(35, 40, 100, 20, 0.75)]
    [InlineData(30, 40, 100, 20, 0.5)]
    [InlineData(20, 40, 100, 20, 0)]
    [InlineData(0, 40, 100, 20, 0)]
    [InlineData(45, 15, 40, 20, 0.75)]
    [InlineData(50, 15, 40, 20, 0.5)]
    [InlineData(0, 15, 40, 20, 0.25)]
    [InlineData(30, 15, 100, 5, 1)]
    [InlineData(12, 15, 100, 5, 0.4)]
    [InlineData(10, 15, 100, 5, 0)]
    public void Moisture_AroundTheRange_IsThatOfCa04(
        double effectivePct, double minPct, double maxPct, double marginPct, double expected)
    {
        Assert.Equal(expected, SiteFactors.Moisture(effectivePct, minPct, maxPct, marginPct), 1e-12);
    }

    [Theory]
    [InlineData(10, 0)]
    [InlineData(20, 0)]
    [InlineData(30, 0.5)]
    [InlineData(40, 1)]
    [InlineData(90, 1)]
    public void Soil_FromTheLeastToTheOptimalFertility_IsThatOfCa06(double fertility, double expected)
    {
        Assert.Equal(expected, SiteFactors.Soil(fertility, 20, 40), 1e-12);
    }
}
