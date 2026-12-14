using System;
using TheGrass.Simulation.Water;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>D90 (montaje 018): the cached cube root is the same bits as the one computed every time.</summary>
public class DepthCubeRootsTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(40_000)]
    [InlineData(262_143)]
    [InlineData(262_144)]
    [InlineData(400_000)]
    [InlineData(int.MaxValue)]
    public void Of_GivesTheBitsOfTheCubeRootOfTheDepth_TheFirstTimeAndAfter(long depthUnits)
    {
        var roots = new DepthCubeRoots();
        var expected = SurfaceFlux.CubeRoot(depthUnits * WaterKernelCoefficients.UnitDepthMetres);

        Assert.Equal(BitConverter.DoubleToInt64Bits(expected), BitConverter.DoubleToInt64Bits(roots.Of(depthUnits)));
        Assert.Equal(BitConverter.DoubleToInt64Bits(expected), BitConverter.DoubleToInt64Bits(roots.Of(depthUnits)));
    }
}
