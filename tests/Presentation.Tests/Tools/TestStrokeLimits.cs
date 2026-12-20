using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>The limits of the dirt road of data/ (3 m of radius, 1 mm of tolerance, 30° and 20° below 3 m).</summary>
internal static class TestStrokeLimits
{
    public const int MinRadiusMm = 3_000;
    public const int ToleranceMm = 1;

    public static JunctionLimits Junctions { get; } = new(
        new JunctionAngleLimits(
            IntegerAngle.FromDegrees(new Ratio(30, 1)), IntegerAngle.FromDegrees(new Ratio(20, 1)), 3_000, ToleranceMm),
        MaxBranches: 5,
        MinNodeSpacingMm: 2_000,
        new JunctionDistanceCurve([new JunctionDistancePoint(1_500, 8_000)]));

    public static StraightStrokeLimits Dirt { get; } = new(new CurveLimits(MinRadiusMm, ToleranceMm), Junctions);
}
