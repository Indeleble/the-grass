using TheGrass.ModApi.Numerics;
using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story obras-hidraulicas 016d: the pair of buttons of each option and its limits.</summary>
public class DitchOptionsButtonsTests
{
    private static readonly DitchLimits Earth = new(
        MinWidthM: 0.2,
        MaxWidthM: 1,
        DefaultWidthM: 0.5,
        MinDepthM: 0.2,
        MaxDepthM: 1,
        DefaultDepthM: 0.5,
        MinIntakeM: 0.05,
        MaxIntakeM: 1.5,
        DefaultSlope: new Ratio(0, 1));

    private static readonly DitchSteps Steps = new(
        WidthStepM: 0.1, DepthStepM: 0.1, IntakeStepM: 0.05, SlopeStepMPerM: 0.001, MaxSlopeMPerM: 0.05);

    private readonly DitchOptions _ditch = new(new ToolPlan(minPointSpacingMm: 1_000), Earth, Steps);

    [Theory]
    [InlineData(DitchOption.Width, 600, 5_000, 5_000, 0)]
    [InlineData(DitchOption.Depth, 500, 6_000, 6_000, 0)]
    [InlineData(DitchOption.Intake, 500, 5_000, 5_500, 0)]
    [InlineData(DitchOption.Slope, 500, 5_000, 5_000, 1_000)]
    public void Raise_MovesOnlyItsValue_AndLowerPutsItBack(
        DitchOption option, int widthMm, int depth, int intake, int slopePerMillion)
    {
        _ditch.Raise(option);
        Assert.Equal((widthMm, depth, intake, new Ratio(slopePerMillion, 1_000_000)), Values());

        _ditch.Lower(option);
        Assert.Equal((500, 5_000, 5_000, new Ratio(0, 1_000_000)), Values());
    }

    [Theory]
    [InlineData(DitchOption.Width, 3, 5)]
    [InlineData(DitchOption.Depth, 3, 5)]
    [InlineData(DitchOption.Intake, 9, 20)]
    [InlineData(DitchOption.Slope, 0, 50)]
    public void AtEachLimit_ItsButtonCannotMove(DitchOption option, int stepsDown, int stepsUp)
    {
        for (var i = 0; i < stepsDown; i++)
        {
            Assert.True(_ditch.CanLower(option));
            _ditch.Lower(option);
        }

        Assert.False(_ditch.CanLower(option));
        Assert.True(_ditch.CanRaise(option));

        for (var i = 0; i < stepsDown + stepsUp; i++)
        {
            Assert.True(_ditch.CanRaise(option));
            _ditch.Raise(option);
        }

        Assert.False(_ditch.CanRaise(option));
        Assert.True(_ditch.CanLower(option));
    }

    private (int WidthMm, int Depth, int Intake, Ratio Slope) Values() =>
        (_ditch.WidthMm, _ditch.Depth, _ditch.IntakeDepth, _ditch.Slope);
}
