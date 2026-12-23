using System;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>The one quantisation of the channels for both solvers (obras hidráulicas 002; ADR-0020 D3).</summary>
public sealed class ChannelQuantisationTests
{
    // At most half a cm away from the mm of the table.
    private const int MostErrorInMm = 5;
    private const int MmPerCm = 10;

    [Theory]
    [InlineData(1_414, 141)]
    [InlineData(1_415, 142)]
    [InlineData(2_000, 200)]
    [InlineData(5, 1)]
    [InlineData(65_535, 6_554)]
    public void Length_RoundsToTheNearestCm_HalvesUp(int lengthMm, int expectedCm)
    {
        Assert.Equal(expectedCm, ChannelQuantisation.LengthCm((ushort)lengthMm));
    }

    // [PREGUNTA: aplicada la recomendada]: a face of channel without length would divide by 0 in story 009.
    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    public void LengthThatRoundsToZero_Throws(int lengthMm)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ChannelQuantisation.LengthCm((ushort)lengthMm));
    }

    [Fact]
    public void EveryLength_IsAtMostHalfACmAway()
    {
        for (var mm = MostErrorInMm; mm <= ushort.MaxValue; mm++)
        {
            var cm = ChannelQuantisation.LengthCm((ushort)mm);

            Assert.InRange((cm * MmPerCm) - mm, -MostErrorInMm, MostErrorInMm);
        }
    }

    [Fact]
    public void Row_KeepsEveryFieldButTheLength_WhichGoesToCm()
    {
        var row = new FaceChannelRow(new FaceIndex(7), 100, -2_500, 1_415, 300, true);

        Assert.Equal(new ChannelFace(100, -2_500, 142, 300, true), ChannelQuantisation.Of(row));
    }

    [Fact]
    public void RowWithALengthThatRoundsToZero_Throws()
    {
        var row = new FaceChannelRow(new FaceIndex(7), 50, 0, 4, 1_000, false);

        Assert.Throws<ArgumentOutOfRangeException>(() => ChannelQuantisation.Of(row));
    }
}
