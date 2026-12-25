using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

// The lateral moisture between neighbouring cells (hydrology story 021, F7 and ADR-0013 D7).
public sealed class LateralMoistureTests
{
    private const int Width = 16;
    private const int Height = 8;
    private const int ChunkSide = 8;
    private const int Reference = 100_000;
    private const int One = 65_536;
    private const int Unit = 65_536;

    // Silt and the defaults of hydrology: k 10 mm/day, 180 mm/m over 1 m, dry under 15 %.
    private const int DryQ16 = 15 * One / 100;
    private const int SubstepsPerDay = 4;
    private const int Days = 30;
    private const int PondUnits = 4000;
    private const int ReachCells = 1;
    private const int ManyThreads = 16;

    private static readonly GridShape Shape = new(Width, Height, ChunkSide);
    private static readonly int StepThresholdUnits = 2 * Elevation.UnitsPerMetre;

    private static Substrate Silt => new()
    {
        Type = SubstrateType.Soil,
        InfiltrationMmPerDay = new Ratio(50, 1),
        RetentionMmPerM = new Ratio(180, 1),
        PercolationMmPerDay = new Ratio(5, 1),
        LateralMmPerDay = new Ratio(10, 1),
        FieldCapacityPct = new Ratio(50, 1),
        MaxBatterAngleDeg = 25,
    };

    private sealed class Ground
    {
        public Ground()
        {
            static T[] Filled<T>(T value) => [.. Enumerable.Repeat(value, Shape.CellCount)];

            Terrain = new TerrainGrid(new InitialTerrain
            {
                Shape = Shape,
                SubstrateIds = ["silt"],
                Surface = Filled(Reference),
                ReferenceSurface = Filled(Reference),
                TopLayerSubstrate = Filled((byte)0),
                BottomSubstrate = Filled((byte)0),
                BottomTop = Filled(Reference - Elevation.UnitsPerMetre),
                Occupancy = Filled((byte)0),
            });
            Layers = new SoilLayers(Terrain, [Silt], 1);
            Soil = new SoilWater(Shape);
            Lateral = new LateralMoisture(Layers, Soil, DryQ16);
            Closed = ClosedFaces.Derive(Terrain, [], StepThresholdUnits);
        }

        public TerrainGrid Terrain { get; }

        public SoilLayers Layers { get; }

        public SoilWater Soil { get; }

        public LateralMoisture Lateral { get; }

        public WaterState Sheet { get; } = new(Shape);

        public ClosedFaces Closed { get; set; }

        public long Added { get; private set; }

        public static CellIndex At(int x, int z) => Shape.IndexOf(new GridCell(x, z));

        public double MoisturePct(int x, int z) =>
            100.0 * Soil.WaterAt(At(x, z)) / Layers.At(At(x, z)).MaxWater;

        public long Total() => Enumerable.Range(0, Shape.CellCount)
            .Select(index => new CellIndex(index))
            .Sum(cell => ((long)Sheet.WaterAt(cell) * Unit) + Soil.WaterAt(cell) + Soil.RemainderAt(cell));

        public void Substep(IPartitionRunner? runner = null, int naturalDaysQ16 = One / SubstepsPerDay) =>
            Lateral.Run(naturalDaysQ16, Sheet, Closed, runner ?? new ReversedRunner());

        // A permanent pond along the west edge: it is filled again before every substep.
        public void RunBesideAPond(int days)
        {
            for (var substep = 0; substep < days * SubstepsPerDay; substep++)
            {
                for (var z = 0; z < Height; z++)
                {
                    Added += (long)(PondUnits - Sheet.WaterAt(At(0, z))) * Unit;
                    Sheet.SetWater(At(0, z), PondUnits);
                }

                Substep();
            }
        }
    }

    [Fact]
    public void BesideAPondInSilt_After30Days_TheSoilIsMoistUpToTheReachAndNotAtThreeTimesIt()
    {
        var ground = new Ground();

        ground.RunBesideAPond(Days);

        for (var x = 1; x <= ReachCells; x++)
        {
            Assert.True(ground.MoisturePct(x, 4) >= 15, $"H at {x} cells: {ground.MoisturePct(x, 4)}");
        }

        Assert.True(ground.MoisturePct(3 * ReachCells, 4) < 15, $"H at 3 reaches: {ground.MoisturePct(3, 4)}");
        Assert.Equal(ground.Added, ground.Total());
    }

    [Fact]
    public void AWall_BetweenAPondAndDrySoil_LetsNothingThrough()
    {
        var open = new Ground();
        var walled = new Ground();
        var wall = Enumerable.Range(0, Height).Select(z => new StandingWall(
            Ground.At(1, z), new Elevation(Reference), new Elevation(Reference + 100), StepDirection.West));
        walled.Closed = ClosedFaces.Derive(walled.Terrain, wall, StepThresholdUnits);

        open.RunBesideAPond(Days);
        walled.RunBesideAPond(Days);

        Assert.True(open.Soil.WaterAt(Ground.At(2, 4)) > 0, "without the wall the moisture gets there");
        for (var index = 0; index < Shape.CellCount; index++)
        {
            Assert.Equal(0u, walled.Soil.WaterAt(new CellIndex(index)));
        }
    }

    [Fact]
    public void ACell_NeverGivesUnderTheDryThreshold()
    {
        var ground = new Ground();
        var centre = Ground.At(5, 4);
        var max = ground.Layers.At(centre).MaxWater;
        var dry = (uint)((long)max * DryQ16 >> 16);
        ground.Soil.SetWater(centre, dry + 4000);

        ground.Substep();

        Assert.True(ground.Soil.WaterAt(Ground.At(6, 4)) > 0, "what is over the threshold is shared");
        Assert.Equal(dry, ground.Soil.WaterAt(centre));
    }

    [Fact]
    public void EachFace_GivesAtMostAQuarterOfWhatTheGiverCanCede()
    {
        var ground = new Ground();
        var centre = Ground.At(5, 4);
        var max = ground.Layers.At(centre).MaxWater;
        var dry = (uint)((long)max * DryQ16 >> 16);
        ground.Soil.SetWater(centre, dry + 4000);

        ground.Substep();

        Assert.Equal(1000u, ground.Soil.WaterAt(Ground.At(4, 4)));
        Assert.Equal(1000u, ground.Soil.WaterAt(Ground.At(6, 4)));
        Assert.Equal(1000u, ground.Soil.WaterAt(Ground.At(5, 3)));
        Assert.Equal(1000u, ground.Soil.WaterAt(Ground.At(5, 5)));
    }

    [Fact]
    public void EachFace_TakesAtMostAQuarterOfTheRoomOfTheReceiver()
    {
        const uint room = 4_000_000;
        var ground = new Ground();
        var centre = Ground.At(5, 4);
        var max = ground.Layers.At(centre).MaxWater;
        for (var index = 0; index < Shape.CellCount; index++)
        {
            ground.Soil.SetWater(new CellIndex(index), max - room);
        }

        ground.Soil.SetWater(Ground.At(4, 4), max);

        // A substep long enough for the room, and not the rate, to be what limits the face.
        ground.Substep(naturalDaysQ16: 64 * One);

        Assert.Equal(max - (room * 3 / 4), ground.Soil.WaterAt(centre));
    }

    [Fact]
    public void ASheet_GivesNothing_WhenAQuarterOfTheRoomIsLessThanAWholeUnit()
    {
        var ground = new Ground();
        var centre = Ground.At(5, 4);
        var max = ground.Layers.At(centre).MaxWater;
        for (var index = 0; index < Shape.CellCount; index++)
        {
            ground.Soil.SetWater(new CellIndex(index), max - (3 * Unit));
        }

        ground.Soil.SetWater(Ground.At(3, 4), 0);
        ground.Sheet.SetWater(Ground.At(4, 4), 8);

        ground.Substep(naturalDaysQ16: 64 * One);

        // Only the dry neighbour is served, with a quarter of the sheet; the other three have no room for a unit.
        Assert.Equal(6, ground.Sheet.WaterAt(Ground.At(4, 4)));
        Assert.Equal(max - (3 * Unit), ground.Soil.WaterAt(centre));
    }

    [Fact]
    public void ASheet_GivesWholeUnitsOf100Millilitres()
    {
        var ground = new Ground();
        ground.Sheet.SetWater(Ground.At(5, 4), 7);

        ground.Substep();

        Assert.Equal(3, ground.Sheet.WaterAt(Ground.At(5, 4)));
        Assert.Equal((uint)Unit, ground.Soil.WaterAt(Ground.At(6, 4)));
    }

    [Fact]
    public void TheResult_IsTheSameInAnyOrderAndWith1Or16Threads()
    {
        var reversed = Scattered();
        var single = Scattered();
        var many = Scattered();
        var before = reversed.Total();

        for (var substep = 0; substep < 40; substep++)
        {
            reversed.Substep();
            single.Substep(new PooledPartitionRunner(1));
            many.Substep(new PooledPartitionRunner(ManyThreads));
        }

        Assert.NotEqual(Fingerprint(Scattered()), Fingerprint(reversed));
        Assert.Equal(before, reversed.Total());
        Assert.Equal(Fingerprint(reversed), Fingerprint(single));
        Assert.Equal(Fingerprint(reversed), Fingerprint(many));
    }

    private static Ground Scattered()
    {
        var ground = new Ground();
        var random = new Random(21);
        for (var index = 0; index < Shape.CellCount; index++)
        {
            var cell = new CellIndex(index);
            ground.Soil.SetWater(cell, (uint)random.NextInt64(ground.Layers.At(cell).MaxWater));
            ground.Sheet.SetWater(cell, random.Next(3) == 0 ? random.Next(1, 500) : 0);
        }

        return ground;
    }

    private static string Fingerprint(Ground ground) => string.Join(
        ';',
        Enumerable.Range(0, Shape.CellCount).Select(index => new CellIndex(index))
            .Select(cell => $"{ground.Sheet.WaterAt(cell)}:{ground.Soil.WaterAt(cell)}"));
}

/// <summary>Runs the partitions of every section from the last to the first, and keeps how many each had.</summary>
internal sealed class ReversedRunner : IPartitionRunner
{
    public List<int> Sections { get; } = [];

    public void Run(int partitionCount, Action<int> body)
    {
        Sections.Add(partitionCount);
        for (var partition = partitionCount - 1; partition >= 0; partition--)
        {
            body(partition);
        }
    }
}
