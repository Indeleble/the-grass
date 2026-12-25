using System;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Vegetation;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Vegetation;

/// <summary>The grass that every cell keeps (vegetacion 027).</summary>
public sealed class HerbaceousLayerTests
{
    private const int Seed = 27;

    private static readonly GridShape Small = new(32, 16, 16);

    private static readonly CellIndex Cell = new(37);

    [Fact]
    public void New_EveryCell_IsBareAndDry()
    {
        var layer = new HerbaceousLayer(Small);

        for (var i = 0; i < Small.CellCount; i++)
        {
            var cell = new CellIndex(i);
            Assert.Equal((0, 0, 0.0), (layer.CoverAt(cell), layer.DryAt(cell), layer.EffectiveMoisturePctAt(cell)));
        }
    }

    [Fact]
    public void New_MapOfFourKilometres_TakesSixBytesPerCell()
    {
        var shape = new GridShape(2048, 2048, 16);
        const long Expected = 25_165_824;

        // Only what the headers of the objects take is above the layers themselves.
        const long Headers = 1024;
        var before = GC.GetAllocatedBytesForCurrentThread();
        var layer = new HerbaceousLayer(shape);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        GC.KeepAlive(layer);

        Assert.InRange(allocated, Expected, Expected + Headers);
    }

    [Fact]
    public void Wither_SomeOfTheCover_TurnsAsManyUnitsDry()
    {
        var layer = new HerbaceousLayer(Small);
        layer.Grow(Cell, HerbaceousLayer.FullCover);

        var surplus = layer.Wither(Cell, 700);

        Assert.Equal((2300, 700, 0), (layer.CoverAt(Cell), layer.DryAt(Cell), surplus));
        Assert.Equal((0, 0), (layer.CoverAt(new CellIndex(38)), layer.DryAt(new CellIndex(38))));
    }

    [Fact]
    public void Wither_ManyRisesAndFalls_KeepsAllThatWithered()
    {
        const int MostUnits = 60;
        var random = new Random(Seed);
        var layer = new HerbaceousLayer(Small);
        var cover = 0;
        var withered = 0;
        for (var i = 0; i < 3600; i++)
        {
            var units = random.Next(MostUnits + 1);
            if (random.Next(2) == 0)
            {
                units = Math.Min(units, HerbaceousLayer.FullCover - cover);
                layer.Grow(Cell, units);
                cover += units;
            }
            else
            {
                units = Math.Min(units, cover);
                Assert.Equal(0, layer.Wither(Cell, units));
                cover -= units;
                withered += units;
            }
        }

        Assert.Equal(0, withered - layer.DryAt(Cell));
        Assert.Equal(cover, layer.CoverAt(Cell));
        Assert.True(withered > HerbaceousLayer.FullCover);
    }

    [Fact]
    public void Wither_MoreThanTheDryBiomassHolds_GivesBackWhatDoesNotFit()
    {
        var layer = new HerbaceousLayer(Small);
        for (var i = 0; i < 21; i++)
        {
            Assert.Equal(0, WitherWhole(layer));
        }

        Assert.Equal(63_000, layer.DryAt(Cell));
        Assert.Equal(465, WitherWhole(layer));
        Assert.Equal(65_535, layer.DryAt(Cell));
        Assert.Equal(3000, WitherWhole(layer));
        Assert.Equal((0, 65_535), (layer.CoverAt(Cell), layer.DryAt(Cell)));
    }

    [Theory]
    [InlineData(2901)]
    [InlineData(-1)]
    public void Grow_BeyondAFullCoverOrBackwards_Throws(int units)
    {
        var layer = new HerbaceousLayer(Small);
        layer.Grow(Cell, 100);

        Assert.Throws<ArgumentOutOfRangeException>(() => layer.Grow(Cell, units));
        Assert.Equal(100, layer.CoverAt(Cell));
    }

    [Theory]
    [InlineData(101)]
    [InlineData(-1)]
    public void Wither_MoreThanThereIsOrBackwards_Throws(int units)
    {
        var layer = new HerbaceousLayer(Small);
        layer.Grow(Cell, 100);

        Assert.Throws<ArgumentOutOfRangeException>(() => layer.Wither(Cell, units));
        Assert.Equal((100, 0), (layer.CoverAt(Cell), layer.DryAt(Cell)));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(10, 0)]
    [InlineData(60, 0)]
    [InlineData(100, 0)]
    [InlineData(28.0712, 0.001)]
    public void SetEffectiveMoisturePct_WithinRange_IsKept(double percent, double tolerance)
    {
        var layer = new HerbaceousLayer(Small);
        layer.SetEffectiveMoisturePct(Cell, 50);

        layer.SetEffectiveMoisturePct(Cell, percent);

        Assert.Equal(percent, layer.EffectiveMoisturePctAt(Cell), tolerance);
        Assert.Equal(0, layer.EffectiveMoisturePctAt(new CellIndex(38)));
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(100.01)]
    [InlineData(double.NaN)]
    public void SetEffectiveMoisturePct_OutOfRange_Throws(double percent)
    {
        var layer = new HerbaceousLayer(Small);

        Assert.Throws<ArgumentOutOfRangeException>(() => layer.SetEffectiveMoisturePct(Cell, percent));
    }

    [Fact]
    public void Hash_CoverOfOneCell_ChangesIt()
    {
        var layer = new HerbaceousLayer(Small);
        var before = HashOf(layer);

        layer.Grow(Cell, 1);

        Assert.NotEqual(before, HashOf(layer));
    }

    [Fact]
    public void Hash_DryBiomassOfOneCell_ChangesIt()
    {
        var layer = new HerbaceousLayer(Small);
        var before = HashOf(layer);

        // The cover ends as it began, so only the dry biomass tells them apart.
        layer.Grow(Cell, 1);
        layer.Wither(Cell, 1);

        Assert.NotEqual(before, HashOf(layer));
    }

    [Fact]
    public void Hash_EffectiveMoistureOfOneCell_ChangesIt()
    {
        var layer = new HerbaceousLayer(Small);
        var before = HashOf(layer);

        layer.SetEffectiveMoisturePct(Cell, 1);

        Assert.NotEqual(before, HashOf(layer));
    }

    private static int WitherWhole(HerbaceousLayer layer)
    {
        layer.Grow(Cell, HerbaceousLayer.FullCover);

        return layer.Wither(Cell, HerbaceousLayer.FullCover);
    }

    private static ulong HashOf(HerbaceousLayer layer) => new StateHasher([layer]).Compute().Total;
}
