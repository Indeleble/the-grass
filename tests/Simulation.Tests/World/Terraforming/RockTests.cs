using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

/// <summary>The live volume of the outcrops (terraforming rule 7; CA-68 and CA-68b).</summary>
public sealed class RockTests
{
    // One cell whose unit of elevation holds one cubic metre, so 300 units over the base are 300 m³.
    private static readonly Volume PerUnit = new(1_000_000);
    private static readonly CellIndex Cell = new(7);
    private const int Base = 1_000;
    private const int Rise = 300;

    [Fact]
    public void Cut_AboveTheBase_TakesThatRockFromTheVolumeAndTheOutcropGoesWhenNoneIsLeft()
    {
        var outcrops = Made();

        outcrops.Cut(Cell, new Elevation(Base + Rise), new Elevation(Base + 200), PerUnit);
        Assert.Equal(new Volume(200_000_000), outcrops.VolumeOf("outcrop-0"));

        outcrops.Cut(Cell, new Elevation(Base + 200), new Elevation(Base), PerUnit);
        Assert.Null(outcrops.VolumeOf("outcrop-0"));
        Assert.Empty(outcrops.Ids);
    }

    [Fact]
    public void Cut_WhenTheOutcropIsGone_TheCellKeepsItsBase()
    {
        var outcrops = Made();
        outcrops.Cut(Cell, new Elevation(Base + Rise), new Elevation(Base), PerUnit);

        Assert.True(outcrops.IsOutcropCell(Cell));
        Assert.Equal(new Elevation(Base), outcrops.BaseOf(Cell));
        Assert.False(outcrops.IsOutcropCell(new CellIndex(8)));
        Assert.Null(outcrops.BaseOf(new CellIndex(8)));
    }

    [Fact]
    public void Cut_EntirelyBelowTheBase_LeavesTheVolume()
    {
        var outcrops = Made();

        outcrops.Cut(Cell, new Elevation(Base), new Elevation(Base - 500), PerUnit);

        Assert.Equal(new Volume(300_000_000), outcrops.VolumeOf("outcrop-0"));
    }

    [Fact]
    public void Cut_ThroughTheBase_CountsOnlyTheRockAboveIt()
    {
        var outcrops = Made();

        outcrops.Cut(Cell, new Elevation(Base + 100), new Elevation(Base - 500), PerUnit);

        Assert.Equal(new Volume(200_000_000), outcrops.VolumeOf("outcrop-0"));
    }

    [Fact]
    public void Cut_OutsideAnyOutcrop_ChangesNothing()
    {
        var outcrops = Made();

        outcrops.Cut(new CellIndex(8), new Elevation(Base + Rise), new Elevation(Base), PerUnit);

        Assert.Equal(["outcrop-0"], outcrops.Ids.ToList());
        Assert.Equal(new Volume(300_000_000), outcrops.VolumeOf("outcrop-0"));
    }

    private static LiveOutcrops Made() => new([
        new InitialOutcrop(
            "outcrop-0", [new InitialOutcropCell(Cell, Base)], new Volume(300_000_000)),
    ]);
}
