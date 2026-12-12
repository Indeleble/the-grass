using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

// Work of cutting rock (terraforming, rule 7 and F3). Levels are in units of 0.1 mm.
public class RockWorkTests
{
    private const int Metre = 10_000;
    private const long HourMs = 3_600_000;

    // One unit of elevation over 1 m2.
    private static readonly Volume OneSquareMetre = new(100);

    private static readonly TerraformingParameters Parameters = TerraformingSamples.Parameters;

    // A tenth of an hour, so that the examples are written exactly.
    private static Duration TenthsOfHour(long tenths) => new(tenths * HourMs / 10);

    private static RockCut Cut(int topCm, int bottomCm, int referenceCm, bool outcrop) => new(
        new Elevation(topCm * Metre / 100),
        new Elevation(bottomCm * Metre / 100),
        new Elevation(referenceCm * Metre / 100),
        outcrop,
        OneSquareMetre);

    private static Duration Work(RockCut cut) => RockWork.Of(Parameters, cut).ToDuration();

    // CA-10b
    [Theory]
    [InlineData(6, 120)]
    [InlineData(2, 40)]
    [InlineData(20, 400)]
    public void Of_OutcropRockAboveItsBase_CostsTheOutcropFactor(int factor, int hours)
    {
        var parameters = Parameters with { OutcropRockWorkFactor = new Ratio(factor, 1) };

        var work = RockWork.Of(parameters, Cut(11_000, 10_000, 10_000, outcrop: true)).ToDuration();

        Assert.Equal(new Duration(hours * HourMs), work);
    }

    // CA-67 and the first depth example of F3
    [Theory]
    [InlineData(5000, 4900, 252)]
    [InlineData(4000, 3900, 492)]
    public void Of_RockOutsideAnOutcrop_CostsMoreTheDeeperItLies(int topCm, int bottomCm, int tenths)
    {
        Assert.Equal(TenthsOfHour(tenths), Work(Cut(topCm, bottomCm, 5000, outcrop: false)));
    }

    // CA-67
    [Theory]
    [InlineData(5000, 4900)]
    [InlineData(4000, 3900)]
    public void Of_WithoutIncreaseWithDepth_CostsTheSameAtAnyDepth(int topCm, int bottomCm)
    {
        var parameters = Parameters with { RockWorkIncreasePerM = new Ratio(0, 1) };

        var work = RockWork.Of(parameters, Cut(topCm, bottomCm, 5000, outcrop: false)).ToDuration();

        Assert.Equal(new Duration(24 * HourMs), work);
    }

    // CA-85
    [Theory]
    [InlineData(false, 5000, 4900, 252)]
    [InlineData(true, 5100, 5000, 120)]
    public void Of_TheTopLayerOfAMesa_CostsAsMassiveAndTheOutcropAsOutcrop(
        bool outcrop, int topCm, int bottomCm, int tenths)
    {
        Assert.Equal(TenthsOfHour(tenths), Work(Cut(topCm, bottomCm, 5000, outcrop)));
    }

    // CA-80, CA-81, CA-84, CA-84b and the second depth example of F3: an outcrop with its base at 100 m
    [Theory]
    [InlineData(10_400, 10_200, 240)]
    [InlineData(10_000, 9900, 252)]
    [InlineData(10_100, 9900, 372)]
    [InlineData(10_050, 10_000, 60)]
    [InlineData(10_000, 9950, 123)]
    [InlineData(10_300, 9800, 888)]
    public void Of_AnOutcrop_ChangesFactorAndDepthAtItsBase(int topCm, int bottomCm, int tenths)
    {
        Assert.Equal(TenthsOfHour(tenths), Work(Cut(topCm, bottomCm, 10_000, outcrop: true)));
    }

    // CA-82 and "splitting a part does not change the result"
    [Theory]
    [InlineData(101_000_0, 100_000_0)]
    [InlineData(101_000_0, 99_999_9)]
    [InlineData(101_000_0, 99_333_3)]
    [InlineData(101_000_0, 100_000_1)]
    public void Of_ACutInTwoBlocks_CostsExactlyTheSameAsInOne(int top, int middle)
    {
        var whole = new RockCut(new Elevation(top), new Elevation(99_000_0), new Elevation(100_000_0), true, OneSquareMetre);

        var split = RockWork.Of(Parameters, whole with { Bottom = new Elevation(middle) })
            + RockWork.Of(Parameters, whole with { Top = new Elevation(middle) });

        Assert.Equal(RockWork.Of(Parameters, whole), split);
        Assert.Equal(TenthsOfHour(372), split.ToDuration());
    }

    // CA-83 and CA-83b: the depth is measured from the initial surface, whatever has been cut or filled since
    [Theory]
    [InlineData(4500, 4400, 372)]
    [InlineData(4700, 4600, 324)]
    public void Of_ALoweredCell_MeasuresDepthFromItsReference(int topCm, int bottomCm, int tenths)
    {
        Assert.Equal(TenthsOfHour(tenths), Work(Cut(topCm, bottomCm, 5000, outcrop: false)));
    }
}
