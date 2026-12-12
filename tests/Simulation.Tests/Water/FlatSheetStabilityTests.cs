using System;
using System.Linq;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// Story 031: an uneven sheet on flat ground levels out and stays level on maps of any size, whatever the bed
/// level and the depth, with the substeps of the planner. A Courant number on the 2D limit of the θ scheme
/// (√(θ/2) ≈ 0.671 with θ = 0.9) let the steep start of this sheet set off an oscillation that never stopped.
/// </summary>
public class FlatSheetStabilityTests
{
    // CA-01b: every cell within 3 mm of the mean level (1 unit = 0.025 mm).
    private const int LevelTolerance = 120;

    // A stable twin brings this sheet within 2.3 mm by step 10 (story 031); the unstable one was 3 mm out by step 30.
    private const int SettlingSteps = 30;
    private const int CheckedSteps = 30;

    // Red until the user picks the correction of story 031 (it changes a value fixed by ADR-0001 or agua-nucleo §4).
    [Theory(Skip = "Story 031 blocked: the correction needs the user's decision")]
    [InlineData(32, 0.0, 0.02, 0.01)]
    [InlineData(32, 0.0, 0.2, 0.05)]
    [InlineData(32, 0.0, 1.0, 0.1)]
    [InlineData(32, 25.0, 0.02, 0.01)]
    [InlineData(32, 25.0, 0.2, 0.05)]
    [InlineData(32, 25.0, 1.0, 0.1)]
    [InlineData(64, 25.0, 1.0, 0.1)]
    [InlineData(128, 0.0, 0.2, 0.05)]
    public void UnevenSheetOnFlatGround_StaysLevel(int size, double bedMetres, double floorMetres, double stepMetres)
    {
        using var valley = new WaterTestValley(
            size, size, (_, _) => bedMetres, (x, z) => floorMetres + (((x * 5) + (z * 3)) % 7 * stepMetres));

        valley.Run(SettlingSteps);

        for (var step = 0; step < CheckedSteps; step++)
        {
            var water = valley.Water();
            var mean = water.Average();
            Assert.InRange(water.Max(units => Math.Abs(units - mean)), 0, LevelTolerance);
            valley.Run(1);
        }

        Assert.Equal(valley.InitialTotal, valley.Total);
    }
}
