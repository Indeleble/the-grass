using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

// Δt = 0.85 × 0.7 × 2 m / √(9.81 m/s² × h_max); N = ceil(60 s / Δt).
public class WaterSubstepPlannerTests
{
    private static readonly WaterSolverParameters Parameters = new()
    {
        StepSeconds = 60,
        CflAlpha = new Ratio(17, 20),
        CflSurfaceFactor = new Ratio(7, 10),
        CflChannelFactor = new Ratio(8, 10),
        MinSubsteps = 2,
        ActivationPeriodSubsteps = 8,
        DiffusionTheta = new Ratio(9, 10),
        ManningRoughness = new Ratio(35, 1000),
        MinFlowDepthMetres = new Ratio(1, 10_000),
        MinChannelFaceLengthMetres = new Ratio(1, 1),
    };

    [Theory]
    [InlineData(500, 36)]
    [InlineData(5_000, 112)]
    [InlineData(30_000, 274)]
    public void Substeps_FollowTheDeepestSheet(int maxDepthTenthsOfMillimetre, int expected)
    {
        Assert.Equal(expected, WaterSubstepPlanner.Plan(Summary(maxDepthTenthsOfMillimetre), Parameters));
    }

    [Fact]
    public void Substeps_TakeTheDeepestOfAllChunks()
    {
        Assert.Equal(274, WaterSubstepPlanner.Plan(Summary(500, 30_000, 5_000), Parameters));
    }

    [Fact]
    public void DryMap_TakesTheMinimum()
    {
        Assert.Equal(2, WaterSubstepPlanner.Plan(Summary(0, 0), Parameters));
    }

    // One ten-thousandth of a metre needs 1.6 substeps.
    [Theory]
    [InlineData(1, 2)]
    [InlineData(2, 2)]
    [InlineData(4, 4)]
    public void Substeps_AreNeverFewerThanTheMinimum(int minimum, int expected)
    {
        var parameters = Parameters with { MinSubsteps = minimum };

        Assert.Equal(expected, WaterSubstepPlanner.Plan(Summary(1), parameters));
    }

    [Fact]
    public void SameSummaryAndParameters_GiveTheSameCount()
    {
        Assert.Equal(
            WaterSubstepPlanner.Plan(Summary(12_345), Parameters),
            WaterSubstepPlanner.Plan(Summary(12_345), Parameters with { }));
    }

    private static WaterChunkSummary Summary(params int[] maxDepths) =>
        new(0, maxDepths.Select(depth => new ChunkWater(depth, 0, 0, new Elevation(0))).ToArray());
}
