using System;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

// The exponential bucket of the soil: evaporation, plants and percolation (hydrology story 020, F3).
public sealed class SoilBucketTests
{
    private const int Side = 16;
    private const int ChunkSide = 8;
    private const int Cells = Side * Side;
    private const int Reference = 100_000;
    private const int One = 65_536;

    // 1 mm over a cell is 40 units of 0.1 L, of 65,536 units f each.
    private const double FinePerMm = 40.0 * 65_536;

    private const int SubstepsPerDay = 4;
    private const int ReferenceSubsteps = 1000;

    private static readonly GridShape Shape = new(Side, Side, ChunkSide);
    private static readonly CellIndex Cell = new(0);
    private static readonly BucketTables Tables = new();

    private static Substrate Layer(int retentionMm, int percolationMm) => new()
    {
        Type = SubstrateType.Soil,
        InfiltrationMmPerDay = new Ratio(50, 1),
        RetentionMmPerM = new Ratio(retentionMm, 1),
        PercolationMmPerDay = new Ratio(percolationMm, 1),
        LateralMmPerDay = new Ratio(10, 1),
        FieldCapacityPct = new Ratio(50, 1),
        MaxBatterAngleDeg = 25,
    };

    private static long Fine(double mm) => (long)Math.Round(mm * FinePerMm);

    private static double Mm(long fine) => fine / FinePerMm;

    private sealed class Ground
    {
        public Ground(Substrate substrate, double waterMm)
        {
            static T[] Filled<T>(T value) => [.. Enumerable.Repeat(value, Cells)];

            var terrain = new TerrainGrid(new InitialTerrain
            {
                Shape = Shape,
                SubstrateIds = ["soil"],
                Surface = Filled(Reference),
                ReferenceSurface = Filled(Reference),
                TopLayerSubstrate = Filled((byte)0),
                BottomSubstrate = Filled((byte)0),
                BottomTop = Filled(Reference - Elevation.UnitsPerMetre),
                Occupancy = Filled((byte)0),
            });
            Layers = new SoilLayers(terrain, [substrate], 1);
            Soil = new SoilWater(Shape);
            for (var cell = 0; cell < Cells; cell++)
            {
                Soil.SetWater(new CellIndex(cell), (uint)Fine(waterMm));
            }

            Bucket = new SoilBucket(Layers, Soil, Tables, maxTranspirationQ16: (int)(0.8 * One));
        }

        public SoilLayers Layers { get; }

        public SoilWater Soil { get; }

        public SoilBucket Bucket { get; }

        public WaterState Sheet { get; } = new(Shape);

        public double WaterMm => Mm(Soil.WaterAt(Cell));
    }

    private static BucketCell Input(double et0Mm, double shade, double cover, double plantMm) =>
        new(Fine(et0Mm), (int)(shade * One))
        {
            CoverQ16 = (int)(cover * One),
            PlantDemandPerDay = Fine(plantMm),
        };

    // The same bucket in double with the formulas of F3 explicit, in many small steps.
    private static (double E, double T, double P, double W) Continuous(
        double water, double max, double field, double et0, double shade, double cover, double plants, double perc,
        double days)
    {
        double e = 0, t = 0, p = 0;
        var dt = days / ReferenceSubsteps;
        for (var i = 0; i < ReferenceSubsteps; i++)
        {
            var moisture = water / max;
            var evaporation = Math.Min(et0 * (1 - (shade * cover)) * moisture * dt, water);
            var saving = et0 * shade * cover * moisture;
            var transpiration = Math.Min(Math.Min(plants, 0.8 * saving) * dt, water - evaporation);
            var room = Math.Max(0, water - evaporation - transpiration - field);
            var percolation = Math.Min(perc * Math.Max(0, water - field) / (max - field) * dt, room);
            e += evaporation;
            t += transpiration;
            p += percolation;
            water -= evaporation + transpiration + percolation;
        }

        return (e, t, p, water);
    }

    private static void AssertClose(double expected, double actual, string what) =>
        Assert.True(Math.Abs(expected - actual) <= 0.02 * Math.Max(Math.Abs(expected), 5), $"{what}: {actual} vs {expected}");

    private static BucketFlows RunDay(Ground ground, in BucketCell input, int days = 1)
    {
        long e = 0, t = 0, p = 0;
        for (var step = 0; step < SubstepsPerDay * days; step++)
        {
            var flows = ground.Bucket.Step(Cell, One / SubstepsPerDay, input);
            e += flows.Evaporation;
            t += flows.Transpiration;
            p += flows.Percolation;
        }

        return new BucketFlows(e, t, p);
    }

    // CA-10a: the scenario of the example of F3, E = 2.667, T = 0.533, P = 13.333 and W = 133.467.
    [Fact]
    public void Day_OfTheExampleOfF3_FollowsTheContinuousBucketWithFourSubsteps()
    {
        var ground = new Ground(Layer(180, 20), waterMm: 150);
        var reference = Continuous(150, 180, 90, 4, 0.4, 0.5, 2, 20, days: 1);

        var flows = RunDay(ground, Input(4, 0.4, 0.5, 2));

        AssertClose(reference.E, Mm(flows.Evaporation), "E");
        AssertClose(reference.T, Mm(flows.Transpiration), "T");
        AssertClose(reference.P, Mm(flows.Percolation), "P");
        AssertClose(reference.W, ground.WaterMm, "W");
    }

    // CA-10f: gravel; percolation never takes the soil under its field capacity.
    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    public void Percolation_NeverLeavesTheSoilUnderItsFieldCapacity(int days)
    {
        var ground = new Ground(Layer(40, 30), waterMm: 30);
        var reference = Continuous(30, 40, 20, 0, 0, 0, 0, 30, days);

        var flows = RunDay(ground, Input(0, 0, 0, 0), days);

        AssertClose(reference.P, Mm(flows.Percolation), "P");
        AssertClose(reference.W, ground.WaterMm, "W");
        Assert.True(ground.WaterMm >= 20 - 0.001);
    }

    // CA-10b: nothing is taken that is not there, and what is taken adds up exactly.
    [Fact]
    public void Limits_OfMoreWantedThanThereIs_TakeAllTheWaterAndNoMore()
    {
        var wanted = new BucketFlows(Fine(7), Fine(3), Fine(2));

        var flows = BucketFlows.Limited(Fine(3), fieldWater: Fine(1), wanted, aquiferRoom: long.MaxValue);

        Assert.Equal(Fine(3), flows.Evaporation + flows.Transpiration + flows.Percolation);
        Assert.Equal(Fine(3), flows.Evaporation);
        Assert.Equal(0, flows.Transpiration);
        Assert.Equal(0, flows.Percolation);
    }

    // CA-10d.
    [Fact]
    public void Percolation_UnderTheFieldCapacity_IsZero()
    {
        var ground = new Ground(Layer(180, 20), waterMm: 80);

        var flows = RunDay(ground, Input(0, 0, 0, 0), days: 3);

        Assert.Equal(0, flows.Percolation);
        Assert.Equal(80, ground.WaterMm, 3);
    }

    // CA-10e: with a full aquifer the water stays in the soil.
    [Fact]
    public void Percolation_WithAFullAquifer_IsZeroAndTheWaterStays()
    {
        var ground = new Ground(Layer(180, 20), waterMm: 150);

        var flows = RunDay(ground, Input(0, 0, 0, 0) with { AquiferRoom = 0 }, days: 2);

        Assert.Equal(0, flows.Percolation);
        Assert.Equal(150, ground.WaterMm, 3);
    }

    [Fact]
    public void Percolation_NeverPassesTheRoomOfTheAquifer()
    {
        var ground = new Ground(Layer(180, 20), waterMm: 170);

        var flows = ground.Bucket.Step(Cell, 4 * One, Input(0, 0, 0, 0) with { AquiferRoom = Fine(1) });

        Assert.Equal(Fine(1), flows.Percolation);
    }

    // CA-10c: more plants never percolate less, whatever they ask to transpire.
    [Theory]
    [InlineData(0.5)]
    [InlineData(1.0)]
    public void Cover_NeverPercolatesLessThanBareGround(double cover)
    {
        var bare = new Ground(Layer(180, 20), waterMm: 180);
        var planted = new Ground(Layer(180, 20), waterMm: 180);
        long bareP = 0, plantedP = 0;

        for (var day = 0; day < 120; day++)
        {
            bareP += RunDay(bare, Input(5, 0.4, 0, 3)).Percolation;
            plantedP += RunDay(planted, Input(5, 0.4, cover, 3)).Percolation;
            Assert.True(planted.Soil.WaterAt(Cell) >= bare.Soil.WaterAt(Cell), $"day {day}");
        }

        Assert.True(plantedP >= bareP);
    }

    // CA-45 (soil side): a cell with a sheet does not evaporate as soil in that substep.
    [Fact]
    public void Run_OnACellWithASheet_DoesNotEvaporateItsSoil()
    {
        var ground = new Ground(Layer(180, 20), waterMm: 100);
        ground.Sheet.SetWater(new CellIndex(1), 40);
        var conditions = new BucketConditions(Fine(8), ShadeVegQ16: 0);

        ground.Bucket.Run(One / SubstepsPerDay, ground.Sheet, conditions);

        var wet = ground.Soil.WaterAt(new CellIndex(1));
        var dry = ground.Soil.WaterAt(new CellIndex(2));
        Assert.True(wet > dry, "the cell with a sheet keeps its soil water");
        Assert.True(dry < Fine(100));
    }

    // Hydrology 056: the twin sums the percolation by chunk; a long per cell was 32 MB at 4 km that nobody read.
    [Fact]
    public void ABucket_KeepsNothingPerCell()
    {
        var ground = new Ground(Layer(180, 20), waterMm: 150);
        var before = GC.GetAllocatedBytesForCurrentThread();

        var bucket = new SoilBucket(ground.Layers, ground.Soil, Tables, 0);

        Assert.True(GC.GetAllocatedBytesForCurrentThread() - before < Cells);
        GC.KeepAlive(bucket);
    }

    [Fact]
    public void Run_AccumulatesThePercolationOfEachCell()
    {
        var ground = new Ground(Layer(180, 20), waterMm: 150);
        var conditions = new BucketConditions(0, ShadeVegQ16: 0);

        ground.Bucket.Run(One / SubstepsPerDay, ground.Sheet, conditions);

        var percolated = ground.Bucket.PercolatedAt(Cell);
        Assert.True(percolated > 0);
        Assert.Equal(Fine(150) - ground.Soil.WaterAt(Cell), percolated);
    }
}
