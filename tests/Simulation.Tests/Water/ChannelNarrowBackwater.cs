using System;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// The reference depth of a ditch (obras hidráulicas 034, CA-57): the backwater curve from its free outlet, with the
/// friction of the bed and of both walls. Without the advective term, as the local-inertial scheme has none.
/// </summary>
internal static class ChannelNarrowBackwater
{
    public const double ManningN = 0.035;

    /// <summary>The discharge of a uniform flow of this depth (Manning, rectangular section with its walls).</summary>
    public static double Discharge(double width, double depth, double slope) =>
        width * depth * Math.Pow(width * depth / (width + (2 * depth)), 2.0 / 3.0) * Math.Sqrt(slope) / ManningN;

    /// <summary>The depth in metres at a distance upstream of the outlet.</summary>
    public static double Depth(double width, double slope, double discharge, double fromOutletMetres) =>
        throw new NotImplementedException();
}

public sealed class ChannelNarrowBackwaterTests
{
    [Theory]
    [InlineData(100, 0.29)]
    [InlineData(50, 0.24)]
    public void TheCurveOfAFlatDitch_IsThatOfTheStory(double fromOutletMetres, double expected) =>
        Assert.InRange(
            ChannelNarrowBackwater.Depth(0.5, 0, 0.03, fromOutletMetres), expected - 0.01, expected + 0.01);

    // Far enough upstream, a falling ditch runs at its uniform depth.
    [Fact]
    public void TheCurveOfAFallingDitch_EndsAtTheUniformDepth()
    {
        var discharge = ChannelNarrowBackwater.Discharge(0.5, 0.3, 0.02);

        Assert.InRange(ChannelNarrowBackwater.Depth(0.5, 0.02, discharge, 150), 0.299, 0.301);
    }
}
