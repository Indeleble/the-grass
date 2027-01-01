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

    private const double Gravity = 9.81;

    // Of the integration upstream from the outlet.
    private const double StepMetres = 0.01;

    /// <summary>The discharge of a uniform flow of this depth (Manning, rectangular section with its walls).</summary>
    public static double Discharge(double width, double depth, double slope) =>
        width * depth * Math.Pow(width * depth / (width + (2 * depth)), 2.0 / 3.0) * Math.Sqrt(slope) / ManningN;

    /// <summary>The depth in metres at a distance upstream of the outlet.</summary>
    public static double Depth(double width, double slope, double discharge, double fromOutletMetres)
    {
        // The outlet holds the critical depth, or the uniform one where the slope is steeper than the critical.
        var depth = Math.Cbrt(discharge * discharge / (width * width * Gravity));
        if (slope > 0 && Discharge(width, depth, slope) >= discharge)
        {
            return Uniform(width, slope, discharge);
        }

        for (var at = 0.0; at < fromOutletMetres; at += StepMetres)
        {
            // Midpoint rule: the curve is steep next to the outlet.
            var middle = depth + (0.5 * StepMetres * Rise(width, slope, discharge, depth));
            depth += StepMetres * Rise(width, slope, discharge, middle);
        }

        return depth;
    }

    // Metres of depth gained per metre upstream: the friction slope less that of the bed.
    private static double Rise(double width, double slope, double discharge, double depth)
    {
        var conveyed = Discharge(width, depth, 1);

        return (discharge * discharge / (conveyed * conveyed)) - slope;
    }

    private static double Uniform(double width, double slope, double discharge)
    {
        var (low, high) = (0.0, 10.0);
        for (var i = 0; i < 50; i++)
        {
            var middle = 0.5 * (low + high);
            (low, high) = Discharge(width, middle, slope) < discharge ? (middle, high) : (low, middle);
        }

        return high;
    }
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
