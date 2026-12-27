using System;
using System.Linq;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Vegetation;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using Meadow = TheGrass.Simulation.Tests.Vegetation.HerbaceousDayStepTests.Meadow;

namespace TheGrass.Simulation.Tests.Vegetation;

/// <summary>The grass a map starts with (vegetacion 021b: vegetation rule 27).</summary>
public sealed class HerbaceousStartTests
{
    private const int Side = 16;
    private const int Substrates = 3;

    private static readonly GridShape Small = new(Side, Side, Side);

    // Several rounds of rows of chunks, and more than one chunk in each.
    private static readonly GridShape Long = new(8, 160, 4);

    private static readonly CellIndex Cell = new(37);
    private static readonly CellIndex Other = new(38);

    // On loam, from 10 % (nothing) to 15 % (all) as F8 says.
    [Theory]
    [InlineData(0, 0)]
    [InlineData(10, 0)]
    [InlineData(12, 0.4)]
    [InlineData(15, 1)]
    [InlineData(100, 1)]
    public void Start_OnLoam_FeelsTheGroundWholeAndIsAtItsTarget(double moisturePct, double cover)
    {
        var world = new Meadow(Small);
        world.Moisture.Set(moisturePct);

        Start(world);

        Assert.Equal([(moisturePct, cover, 0)], StateOf(world).Distinct());
    }

    // Where it starts is where the days would take it: a day later nothing has moved.
    [Fact]
    public void Start_OnAnyGround_IsWhereTheDaysLeaveItStill()
    {
        var world = OnEveryGround(Small);
        Start(world);
        var before = StateOf(world);

        world.Run(days: 1);

        Assert.Equal(before, StateOf(world));
        Assert.True(world.Cells.Select(world.Layer.CoverAt).Distinct().Count() > 10);
    }

    [Fact]
    public void Start_OnACellThatIsNotFree_FeelsItsMoistureAndIsBare()
    {
        var world = new Meadow(Small);
        world.Moisture.Set(30);
        world.DropPile(Cell);

        Start(world);

        Assert.Equal((30, 0), (world.Layer.EffectiveMoisturePctAt(Cell), world.Layer.CoverAt(Cell)));
        Assert.Equal(HerbaceousLayer.FullCover, world.Layer.CoverAt(Other));
    }

    [Fact]
    public void Start_WithOneThreadOrMany_GivesTheSameHash()
    {
        var (one, many) = (OnEveryGround(Long), OnEveryGround(Long));

        Start(one, threads: 1);
        Start(many, threads: 8);

        Assert.Equal(HashOf(one), HashOf(many));
        Assert.NotEqual(HashOf(new Meadow(Long)), HashOf(one));
    }

    [Fact]
    public void Start_OnGroundWithoutARealMoisture_Throws()
    {
        var world = new Meadow(Small);
        world.Moisture.Set(double.NaN);

        Assert.Throws<ArgumentOutOfRangeException>(() => Start(world));
    }

    // Loam, gravel and rock, with moistures from 0 to 20 %, on both sides of where the grass begins.
    private static Meadow OnEveryGround(GridShape shape)
    {
        var world = new Meadow(shape, substrateAt: cell => (byte)(cell.Value % Substrates));
        foreach (var cell in world.Cells)
        {
            world.Moisture.Set(cell, cell.Value % 101 / 5.0);
        }

        return world;
    }

    private static void Start(Meadow world, int threads = 1)
    {
        using var runner = new PartitionRunner(threads);
        world.Step.Start(world.Moisture, runner);
    }

    private static (double Felt, double Cover, int Dry)[] StateOf(Meadow world) =>
        [.. world.Cells.Select(cell => (
            world.Layer.EffectiveMoisturePctAt(cell), world.Cover(cell), world.Layer.DryAt(cell)))];

    private static ulong HashOf(Meadow world) => new StateHasher([world.Layer]).Compute().Total;
}
