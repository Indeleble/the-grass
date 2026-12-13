using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Routing;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// The speed factor of a site (roads F1; historia 012, CA-29 to CA-31 and CA-33 to CA-33c). The factors are those of
// data/: dirt road 1.25, gravel 0.9, path 1.1, mud 0.6, wading 0.4, visible 0.05 m, wadeable 0.5 m, vegetation 0.3.
public class SurfaceSlownessTests
{
    private const int BaseSpeedMmPerSecond = 1_200;
    private const int StepMm = 2_000;

    private static readonly Ratio One = new(1, 1);
    private static readonly Ratio DirtRoad = new(5, 4);
    private static readonly Ratio Gravel = new(9, 10);
    private static readonly Ratio Path = new(11, 10);
    private static readonly Ratio Mud = new(3, 5);
    private static readonly Ratio Wading = new(2, 5);
    private static readonly RoadWadingRule Rule = new(50, 500, Wading);
    private static readonly ToblerTable Tobler = new();

    // CA-29: f is the inverse of what the table holds, and it is highest at a descent of 5 %.
    [Fact]
    public void Tobler_IsNeutralOnTheFlatAndFastestAtFivePerCentDown()
    {
        Assert.Equal(1.000, SlopeFactor(0), 0.001);
        Assert.Equal(1.191, SlopeFactor(-50), 0.001);
        Assert.True(SlopeFactor(-40) < SlopeFactor(-50));
        Assert.True(SlopeFactor(-60) < SlopeFactor(-50));
    }

    // CA-30 and CA-31, as the speed of a step of 2 m.
    [Theory]
    [InlineData(5, 4, 100, 1.06)]
    [InlineData(5, 4, -100, 1.50)]
    [InlineData(9, 10, 200, 0.54)]
    [InlineData(11, 10, 0, 1.32)]
    public void Speed_OfAStep_FollowsSurfaceAndSlope(long numerator, long denominator, int slope, double metres)
    {
        var slowness = SurfaceSlowness.SlownessQ10(new(numerator, denominator), One, One);

        var milliseconds = new StepCost(Tobler, BaseSpeedMmPerSecond)
            .Milliseconds(StepDirection.East, Assert.NotNull(slowness), slope);

        Assert.Equal(metres, (double)StepMm / milliseconds, 0.01);
    }

    [Theory]
    [InlineData(0, 1, 1, 1)]
    [InlineData(1, 1, 7, 10)]
    [InlineData(1, 2, 17, 20)]
    public void Vegetation_SlowsInProportionToItsDensity(
        long density, long outOf, long numerator, long denominator)
    {
        var factor = SurfaceSlowness.VegetationFactor(new(3, 10), new(density, outOf));

        Assert.Equal(new Ratio(numerator, denominator), factor);
    }

    // CA-33.
    [Theory]
    [InlineData(0, 1, 1)]
    [InlineData(49, 1, 1)]
    [InlineData(50, 2, 5)]
    [InlineData(500, 2, 5)]
    [InlineData(501, 0, 1)]
    public void Water_OutsideFootbridges_WadesThenBlocks(int depthMm, long numerator, long denominator)
    {
        var factor = SurfaceSlowness.WaterFactor(depthMm, isImpassable: false, Rule);

        Assert.Equal(new Ratio(numerator, denominator), factor);
    }

    // The hysteresis of the state (rule 8) keeps a site blocked below the wadeable depth.
    [Fact]
    public void Water_OfASiteStillImpassable_IsZero()
    {
        Assert.Equal(default, SurfaceSlowness.WaterFactor(480, isImpassable: true, Rule));
    }

    // CA-33b.
    [Fact]
    public void Water_AfterTheSiteOpensAgain_WadesAndAnUncutFootbridgeIsDry()
    {
        Assert.Equal(Wading, SurfaceSlowness.WaterFactor(400, isImpassable: false, Rule));
        Assert.Equal(One, SurfaceSlowness.FootbridgeWaterFactor(isCut: false));
        Assert.Equal(default, SurfaceSlowness.FootbridgeWaterFactor(isCut: true));
    }

    // CA-33c.
    [Theory]
    [InlineData(false, false, 5, 4)]
    [InlineData(true, false, 3, 4)]
    [InlineData(true, true, 5, 4)]
    public void Surface_TurnsToMudExceptOnAFootbridge(
        bool isMuddy, bool isFootbridge, long numerator, long denominator)
    {
        var factor = SurfaceSlowness.SurfaceFactor(DirtRoad, Mud, isMuddy, isFootbridge);

        Assert.Equal(new Ratio(numerator, denominator), factor);
        Assert.Equal(One, SurfaceSlowness.WaterFactor(0, isImpassable: false, Rule));
    }

    [Fact]
    public void Slowness_MultipliesTheThreeFactorsAndRoundsHalfUp()
    {
        Assert.Equal(819, SurfaceSlowness.SlownessQ10(DirtRoad, One, One));
        Assert.Equal(1138, SurfaceSlowness.SlownessQ10(Gravel, One, One));
        Assert.Equal(931, SurfaceSlowness.SlownessQ10(Path, One, One));
        Assert.Equal(2926, SurfaceSlowness.SlownessQ10(One, Wading, new(7, 8)));
        Assert.Equal(1, SurfaceSlowness.SlownessQ10(new(2048, 1), One, One));
    }

    [Fact]
    public void Slowness_WithNoWaterFactor_IsNoStepAtAll()
    {
        Assert.Null(SurfaceSlowness.SlownessQ10(Gravel, default, One));
    }

    [Theory]
    [InlineData(-1_001, -1_000)]
    [InlineData(-1_000, -1_000)]
    [InlineData(0, 0)]
    [InlineData(1_000, 1_000)]
    [InlineData(1_001, 1_000)]
    public void Slope_OutsideTheTable_IsCutToItsEnd(int slope, int used)
    {
        Assert.Equal(used, SurfaceSlowness.ClampedSlopePermille(slope));
    }

    private static double SlopeFactor(int permille) => (double)StepCost.NeutralQ10 / Tobler.InverseQ10(permille);
}
