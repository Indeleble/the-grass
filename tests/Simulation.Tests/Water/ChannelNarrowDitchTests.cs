using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>The gauges of the rig of obras hidráulicas 034 against states whose answer is known.</summary>
public sealed class ChannelNarrowDitchTests
{
    // 5 cm of water all along: the level is 5 cm whatever the slope.
    [Theory]
    [InlineData(0, 0)]
    [InlineData(0.003, 0)]
    [InlineData(0.02, 0)]
    [InlineData(0.02, 45)]
    public void TheLevel_IsTheDepthOverTheFloor_WhateverTheSlope(double slope, int degrees)
    {
        using var rig = new ChannelNarrowDitch(new NarrowCase(0.2, 0.2, slope, degrees, 5));
        rig.Start();
        rig.Fill(0.05);

        Assert.InRange(rig.Level(50), 0.0495, 0.0505);
    }

    // The first step pours into a dry ditch with the fewest substeps: the worst of this case is there.
    [Fact]
    public void TheCourantNumber_IsMeasuredFromTheFirstStep()
    {
        var measure = ChannelNarrowDitch.Measure(new NarrowCase(1, 1, 0.02, 45, 80, UpToArrival: true));

        Assert.InRange(measure.Courant, 2.8, 2.95);
    }
}
