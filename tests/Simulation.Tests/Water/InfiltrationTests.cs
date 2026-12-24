using System;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

// Rain and standing water going into the soil (hydrology story 018).
public sealed class InfiltrationTests
{
    private const int Side = 16;
    private const int ChunkSide = 8;
    private const int Cells = Side * Side;
    private const int Reference = 100_000;

    // 1 mm over a cell is 40 units of 0.1 L, of 65,536 units f each.
    private const int UnitsPerMm = 40;
    private const long Fine = 65_536;
    private const int One = 65_536;
    private const int Half = One / 2;

    private static readonly GridShape Shape = new(Side, Side, ChunkSide);
    private static readonly CellIndex Cell = new(0);
    private static readonly InfiltrationConditions Bare = new(Half);

    // Silt: 50 mm a day and 180 mm of retention in the metre of its layer.
    private static readonly Substrate Silt = new()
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
        public Ground(int moistureMm = 0)
        {
            static T[] Filled<T>(T value) => [.. Enumerable.Repeat(value, Cells)];

            var terrain = new TerrainGrid(new InitialTerrain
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
            Soil = new SoilWater(Shape);
            for (var cell = 0; cell < Cells; cell++)
            {
                Soil.SetWater(new CellIndex(cell), (uint)(moistureMm * UnitsPerMm * Fine));
            }

            Infiltration = new Infiltration(new SoilLayers(terrain, [Silt], 1), Soil);
        }

        public SoilWater Soil { get; }

        public Infiltration Infiltration { get; }

        public WaterState Sheet { get; } = new(Shape);

        public long UnitsInSoil => Soil.WaterAt(Cell) / Fine;

        public (int, uint, int) State(CellIndex cell) =>
            (Sheet.WaterAt(cell), Soil.WaterAt(cell), Soil.RemainderAt(cell));

        // Everything the cells hold, in units f.
        public long Total() => Enumerable.Range(0, Cells).Select(i => new CellIndex(i)).Sum(cell =>
            ((Sheet.WaterAt(cell) + (long)Soil.PendingRainAt(cell)) * Fine) + Soil.WaterAt(cell)
            + Soil.RemainderAt(cell));
    }

    private static StormStep Storm(int rainMm, int beforeQ16, int afterQ16) =>
        new(rainMm * UnitsPerMm, beforeQ16, afterQ16, IsFirstStep: beforeQ16 == 0);

    private static InfiltrationConditions Covered(int coverQ16) =>
        Bare with { CoverQ16 = Enumerable.Repeat(coverQ16, Cells).ToArray() };

    // CA-09a and CA-29: the storm is an event, the same whatever the length of the seasons.
    [Theory]
    [InlineData(6.09)]
    [InlineData(1.01)]
    public void Storm_OfTheExampleOfF2_InfiltratesItsCapacityAndLeavesTheRestPending(double calendarFactor)
    {
        var ground = new Ground(moistureMm: 100);

        ground.Infiltration.RunStorm(Storm(70, 0, 0), ground.Sheet, Covered(Half));
        ground.Infiltration.RunSheet((int)(calendarFactor * One / 4), ground.Sheet, Covered(Half), WaterTestValley.Runner);

        Assert.Equal((uint)((100 * UnitsPerMm + 2500) * Fine), ground.Soil.WaterAt(Cell));
        Assert.Equal(300, ground.Soil.PendingRainAt(Cell));
        Assert.Equal(0, ground.Sheet.WaterAt(Cell));
    }

    // CA-09b.
    [Fact]
    public void Storm_OnAFullLayer_IsAllExcess()
    {
        var ground = new Ground(moistureMm: 180);

        ground.Infiltration.RunStorm(Storm(20, 0, One), ground.Sheet, Bare);

        Assert.Equal(180 * UnitsPerMm, ground.UnitsInSoil);
        Assert.Equal(20 * UnitsPerMm, ground.Sheet.WaterAt(Cell));
    }

    // CA-09c.
    [Fact]
    public void Sheet_ShallowerThanCapacityAndRoom_InfiltratesAll()
    {
        var ground = new Ground();
        ground.Sheet.SetWater(Cell, 2 * UnitsPerMm);

        ground.Infiltration.RunSheet(One, ground.Sheet, Bare, WaterTestValley.Runner);

        Assert.Equal(2 * UnitsPerMm, ground.UnitsInSoil);
        Assert.Equal(0, ground.Sheet.WaterAt(Cell));
    }

    // CA-09d.
    [Theory]
    [InlineData(0, 0)]
    [InlineData(Half, 25 * UnitsPerMm)]
    [InlineData(One, 50 * UnitsPerMm)]
    public void Sheet_UnderARoad_InfiltratesItsShareOfTheCapacity(int roadFactorQ16, int expected)
    {
        var ground = new Ground();
        ground.Sheet.SetWater(Cell, 100 * UnitsPerMm);
        var road = Bare with { RoadFactorQ16 = Enumerable.Repeat(roadFactorQ16, Cells).ToArray() };

        ground.Infiltration.RunSheet(One, ground.Sheet, road, WaterTestValley.Runner);

        Assert.Equal(expected, ground.UnitsInSoil);
    }

    [Fact]
    public void Sheet_DeepEnoughToBeVisible_HasNoCover()
    {
        var ground = new Ground();
        ground.Sheet.SetWater(Cell, 100 * UnitsPerMm);

        ground.Infiltration.RunSheet(
            One, ground.Sheet, Covered(One) with { VisibleWaterUnits = 50 * UnitsPerMm }, WaterTestValley.Runner);

        Assert.Equal(50 * UnitsPerMm, ground.UnitsInSoil);
    }

    // CA-42: a permanent sheet takes capacity times the natural days of each substep, to the unit f.
    [Theory]
    [InlineData(One / 4)]
    [InlineData(15_971)]
    [InlineData(1)]
    public void Sheet_Standing_InfiltratesCapacityOverTheTimeOfTheSubstep(int naturalDaysQ16)
    {
        var ground = new Ground();
        ground.Sheet.SetWater(Cell, 100 * UnitsPerMm);

        ground.Infiltration.RunSheet(naturalDaysQ16, ground.Sheet, Bare, WaterTestValley.Runner);

        var expected = 50L * UnitsPerMm * naturalDaysQ16;
        Assert.Equal((uint)expected, ground.Soil.WaterAt(Cell));
        Assert.Equal(
            100 * UnitsPerMm * Fine, (ground.Sheet.WaterAt(Cell) * Fine) + expected + ground.Soil.RemainderAt(Cell));
    }

    // CA-42: the excess follows the hyetograph and adds up exactly.
    [Fact]
    public void Storm_Excess_IsPouredByTheHyetographAndAddsUp()
    {
        var ground = new Ground(moistureMm: 100);
        int[] cumulative = [0, 21_000, 50_001, One];
        var poured = new int[cumulative.Length - 1];

        for (var step = 0; step < poured.Length; step++)
        {
            var before = ground.Sheet.WaterAt(Cell);
            ground.Infiltration.RunStorm(Storm(70, cumulative[step], cumulative[step + 1]), ground.Sheet, Covered(Half));
            poured[step] = ground.Sheet.WaterAt(Cell) - before;
        }

        // 300 units of excess: floor(300 x 21000 / 65536) = 96 and floor(300 x 50001 / 65536) = 228.
        Assert.Equal([96, 132, 72], poured);
        Assert.Equal(0, ground.Soil.PendingRainAt(Cell));
    }

    // A second storm may not lose what the first one left.
    [Fact]
    public void Storm_WithRainStillPending_KeepsIt()
    {
        var ground = new Ground(moistureMm: 180);

        ground.Infiltration.RunStorm(Storm(10, 0, 0), ground.Sheet, Bare);
        ground.Infiltration.RunStorm(Storm(10, 0, One), ground.Sheet, Bare);

        Assert.Equal(20 * UnitsPerMm, ground.Sheet.WaterAt(Cell));
    }

    [Fact]
    public void Balance_OfSheetSoilRemaindersAndPendingRain_IsExact()
    {
        var ground = new Ground(moistureMm: 90);
        for (var cell = 0; cell < Cells; cell++)
        {
            ground.Sheet.SetWater(new CellIndex(cell), cell * 7 % 301);
        }

        var covered = Covered(21_845);
        var expected = ground.Total();
        for (var step = 0; step < 4; step++)
        {
            ground.Infiltration.RunStorm(Storm(70, step * One / 4, (step + 1) * One / 4), ground.Sheet, covered);
            expected += step == 0 ? 70L * UnitsPerMm * Fine * Cells : 0;
            ground.Infiltration.RunSheet(1_234, ground.Sheet, covered, WaterTestValley.Runner);
            Assert.Equal(expected, ground.Total());
        }

        Assert.Contains(Enumerable.Range(0, Cells), cell => ground.Soil.RemainderAt(new CellIndex(cell)) > 0);
    }

    // D19: the films of the chunks the surface leaves out infiltrate as if every chunk were computed.
    [Fact]
    public void Sheet_InChunksTheSurfaceDoesNotCompute_InfiltratesAsInTheOthers()
    {
        var (films, filmChunks) = AfterOneStep(computeEveryChunk: false);
        var (every, _) = AfterOneStep(computeEveryChunk: true);

        Assert.Equal(0, filmChunks);
        Assert.Equal(every.Total(), films.Total());
        Assert.All(Enumerable.Range(0, Cells).Select(i => new CellIndex(i)), cell =>
        {
            Assert.Equal(0, films.Sheet.WaterAt(cell));
            Assert.Equal(every.Soil.WaterAt(cell), films.Soil.WaterAt(cell));
        });
    }

    // Hydrology 056: the rows go to the runner, and neither their order nor the threads change a cell.
    [Fact]
    public void Sheet_SharedOutByRows_InfiltratesTheSameInAnyOrderAndWith1Or16Threads()
    {
        var order = new ReversedRunner();
        var reversed = Scattered();
        var one = Scattered();
        var many = Scattered();

        for (var substep = 0; substep < 20; substep++)
        {
            reversed.Infiltration.RunSheet(1_234, reversed.Sheet, Covered(21_845), order);
            one.Infiltration.RunSheet(1_234, one.Sheet, Covered(21_845), new PooledPartitionRunner(1));
            many.Infiltration.RunSheet(1_234, many.Sheet, Covered(21_845), new PooledPartitionRunner(16));
        }

        Assert.All(Enumerable.Range(0, Cells).Select(i => new CellIndex(i)), cell =>
        {
            Assert.Equal(one.State(cell), reversed.State(cell));
            Assert.Equal(one.State(cell), many.State(cell));
        });
        Assert.NotEqual(Scattered().UnitsInSoil, one.UnitsInSoil);
        Assert.All(order.Sections, partitions => Assert.Equal(Side, partitions));
        Assert.Equal(20, order.Sections.Count);
    }

    private static Ground Scattered()
    {
        var ground = new Ground(moistureMm: 90);
        for (var cell = 0; cell < Cells; cell++)
        {
            ground.Sheet.SetWater(new CellIndex(cell), 40 + (cell * 7 % 301));
        }

        return ground;
    }

    // Four units are a film at the minimum flow depth of the test parameters.
    private static (Ground Ground, int ActiveChunks) AfterOneStep(bool computeEveryChunk)
    {
        var ground = new Ground();
        var bed = WaterTestValley.Bed(Shape, (_, _) => 1);
        using var solver = new CpuWaterSolver(
            Shape, bed, WaterTestValley.Parameters with { ActivationPeriodSubsteps = 1 }, WaterTestValley.Runner)
        {
            ComputeEveryChunk = computeEveryChunk,
        };
        var films = new WaterState(Shape);
        for (var cell = 0; cell < Cells; cell++)
        {
            films.SetWater(new CellIndex(cell), 4);
        }

        solver.Load(films);
        solver.BeginStep(1, new WaterStepInput(), 2);
        solver.Advance(2);
        solver.WaitSummary(1);
        var state = solver.ExportState();
        for (var cell = 0; cell < Cells; cell++)
        {
            ground.Sheet.SetWater(new CellIndex(cell), state.WaterAt(new CellIndex(cell)));
        }

        ground.Infiltration.RunSheet(One, ground.Sheet, Bare, WaterTestValley.Runner);

        return (ground, solver.ActiveChunkList().Length);
    }
}
