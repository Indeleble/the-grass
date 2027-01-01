using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>Story 032a of hidrología: the normal soil moisture substep inside the step of the twin.</summary>
public sealed class SoilStepTests
{
    private const long Fine = SoilTestWorld.Fine;

    private static readonly SoilSubstepInput Summer = SoilTestWorld.Summer;

    // The same calculations by hand, in the order of F0, on the sheet a twin without soil leaves in the step.
    [Fact]
    public void Substep_RunsInfiltrationBucketAndLateral_OnTheSheetOfTheStep()
    {
        using var world = new SoilTestWorld();
        using var bare = new SoilTestWorld(withSoil: false);
        world.Step(world.Input with { SoilSubstep = Summer });
        bare.Step(new WaterStepInput());

        var sheet = bare.Export();
        var soil = SoilTestWorld.InitialSoil(world.Layers);
        new Infiltration(world.Layers, soil).RunSheet(
            Summer.NaturalDaysQ16, sheet, default, WaterTestValley.Runner);
        RunBucketByHand(world.Layers, soil, sheet);
        new OpenWaterEvaporation(soil).Run(
            Summer.NaturalDaysQ16, sheet, new EvaporationConditions(Summer.Et0PerDay, 0), WaterTestValley.Runner);
        new LateralMoisture(world.Layers, soil, SoilTestWorld.DryQ16).Run(
            Summer.NaturalDaysQ16, sheet, world.Closed, WaterTestValley.Runner);

        SoilTestWorld.AssertSameWater(sheet, soil, world.Export());
    }

    [Fact]
    public void Step_WithoutASubstep_DoesNotTouchTheSoil()
    {
        using var world = new SoilTestWorld();
        world.Step(world.Input with { SoilSubstep = Summer });
        var before = world.Export().Soil!;
        Assert.NotEqual(SoilTestWorld.InitialSoil(world.Layers).Water, before.Water);

        world.Step(new WaterStepInput());

        var after = world.Export().Soil!;
        Assert.Equal(before.Water, after.Water);
        Assert.Equal(before.Remainders, after.Remainders);
    }

    // CA-45: a film too thin for the demand evaporates whole as free water, and its soil waits for the next substep.
    [Fact]
    public void Cell_EvaporatesAsFreeWaterOrAsSoil_NeverBothInASubstep()
    {
        const int film = 4;
        using var world = new SoilTestWorld(bed: (_, _) => 1, sheet: (_, _) => film, moisture: _ => 1);

        world.Step(world.Input with { SoilSubstep = Summer });
        var withSheet = world.Solver.SoilLosses.Evaporated;
        var dried = world.Export();
        world.Step(new WaterStepInput { SoilSubstep = Summer });
        var withoutSheet = world.Solver.SoilLosses.Evaporated - withSheet;

        Assert.Equal(film * Fine * SoilTestWorld.Shape.CellCount, withSheet);
        Assert.Equal(0, SoilTestWorld.SheetUnits(dried));
        Assert.True(withoutSheet > withSheet);
    }

    [Theory]
    [InlineData(16, int.MaxValue)]
    [InlineData(1, 1)]
    [InlineData(16, 3)]
    public void Result_IsTheSame_WhateverTheThreadsAndTheCutOfTheStep(int threads, int slice)
    {
        using var one = new PartitionRunner(1);
        using var many = new PartitionRunner(threads);
        using var expected = new SoilTestWorld(runner: one);
        using var actual = new SoilTestWorld(runner: many);
        for (var step = 0; step < 12; step++)
        {
            var input = expected.InputOfStep(step);
            expected.Step(input);
            actual.Step(input, slice);
        }

        Assert.NotEqual(default, actual.Solver.SoilLosses);
        Assert.Equal(expected.Solver.SoilLosses, actual.Solver.SoilLosses);
        var state = expected.Export();
        SoilTestWorld.AssertSameWater(state, state.Soil!, actual.Export());
    }

    [Fact]
    public void Water_IsConservedExactly_StepByStep()
    {
        using var world = new SoilTestWorld();
        var expected = SoilTestWorld.Held(world.Export());
        for (var step = 0; step < 40; step++)
        {
            var input = world.InputOfStep(step);
            expected += SoilTestWorld.Entering(input) * Fine;
            world.Step(input);

            var losses = world.Solver.SoilLosses;
            Assert.Equal(expected, SoilTestWorld.Held(world.Export()) + losses.Evaporated + losses.Percolated);
        }

        Assert.True(world.Solver.SoilLosses is { Evaporated: > 0, Percolated: > 0 });
    }

    // Dropping the work of the soil would lose its water without a word.
    [Fact]
    public void SoilWork_WithoutItsLayers_IsRefusedAndTheSurfaceGoesOnAsBefore()
    {
        using var bare = new SoilTestWorld(withSoil: false);
        using var refused = new SoilTestWorld(withSoil: false);

        Assert.Throws<ArgumentException>(() => refused.Step(new WaterStepInput { SoilSubstep = Summer }));
        Assert.Throws<ArgumentException>(
            () => refused.Step(new WaterStepInput { SoilAdditions = [new WaterDeposit(new CellIndex(0), 1)] }));

        bare.Step(new WaterStepInput());
        refused.Step(new WaterStepInput());
        Assert.Equal(SoilTestWorld.Sheet(bare.Export()), SoilTestWorld.Sheet(refused.Export()));
        Assert.Null(refused.Export().Soil);
    }

    // CA-15e: a gap of 40 units and an addition of 100, with a remainder of soil water under the whole unit.
    [Fact]
    public void AdditionToTheSoil_FillsTheGapAndTheRestGoesToTheSheet()
    {
        const int gap = 40;
        const int added = 100;
        const uint fraction = 123;
        var cell = SoilTestWorld.CellAt(20, 20);
        using var world = new SoilTestWorld(bed: (_, _) => 1, sheet: (_, _) => 0, moisture: _ => 1);
        var start = world.Export();
        var full = world.Layers.At(cell).MaxWater;
        start.Soil!.SetWater(cell, (uint)(full - (gap * Fine) - fraction));
        world.Solver.Load(start);
        var held = SoilTestWorld.Held(start);

        world.Step(world.Input with { SoilAdditions = [new WaterDeposit(cell, added)] });

        var end = world.Export();
        Assert.Equal(full - fraction, end.Soil!.WaterAt(cell));
        Assert.Equal(added - gap, SoilTestWorld.SheetUnits(end));
        Assert.Equal(held + (added * Fine), SoilTestWorld.Held(end));
        // The chunk was still: the excess has to wake it up to move.
        Assert.True(end.WaterAt(SoilTestWorld.CellAt(21, 20)) > 0);
    }

    [Theory]
    [InlineData(100, int.MaxValue, typeof(ArgumentException))]
    [InlineData(SoilTestWorld.Side * SoilTestWorld.Side, 1, typeof(ArgumentOutOfRangeException))]
    public void AdditionThatOverflowsOrFallsBeyondTheMap_IsRefusedBeforeAnyWaterMoves(int cell, int units, Type error)
    {
        using var world = new SoilTestWorld(sheet: (_, _) => 10_000_000, moisture: _ => 1);
        var before = SoilTestWorld.Held(world.Export());
        var input = world.Input with { SoilAdditions = [new WaterDeposit(new CellIndex(cell), units)] };

        Assert.Throws(error, () => world.Step(input));

        Assert.Equal(before, SoilTestWorld.Held(world.Export()));
    }

    [Fact]
    public void ARiverlessGame_ReceivesEveryInputButTheRiver()
    {
        using var world = new SoilTestWorld();
        var input = EveryInput(world);
        var solver = DispatchProxy.Create<IWaterSolver, InputRecorder>();

        SessionWater.WithoutRiver((_, _, _) => solver)(SoilTestWorld.Shape, [], WaterTestValley.Parameters)
            .BeginStep(1, input, 1);

        var received = ((InputRecorder)solver).Input!;
        Assert.Empty(received.RiverInflows);
        foreach (var property in typeof(WaterStepInput).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.Name != nameof(WaterStepInput.RiverInflows)))
        {
            Assert.True(IsGiven(property.GetValue(input)), $"{property.Name} is new: give it a value here.");
            Assert.Equal(property.GetValue(input), property.GetValue(received));
        }
    }

    [Fact]
    public void ARiverlessGame_RunsTheSoilMoistureOfItsSolver()
    {
        using var world = new SoilTestWorld();
        using var plain = new SoilTestWorld();
        using var riverless = SessionWater.WithoutRiver((_, _, _) => world.Solver)(
            SoilTestWorld.Shape, [], WaterTestValley.Parameters);
        world.Step(world.Input with { SoilSubstep = Summer });
        plain.Step(plain.Input with { SoilSubstep = Summer });

        Assert.True(riverless.RunsSoilMoisture);
        Assert.Equal(plain.Solver.TakePercolation(), riverless.TakePercolation());
        Assert.All(world.Solver.TakePercolation(), sum => Assert.Equal(0u, sum));
    }

    // Review r768: a negative amount would make water, or fail half way through the step.
    [Theory]
    [InlineData(-1, 1)]
    [InlineData(1, -1)]
    public void ASubstepWithANegativeAmount_IsRefusedBeforeAnyWaterMoves(int naturalDaysQ16, long et0PerDay)
    {
        using var world = new SoilTestWorld();

        AssertRefusedAndNothingMoves<ArgumentOutOfRangeException>(
            world, () => world.Input with { SoilSubstep = new SoilSubstepInput(naturalDaysQ16, et0PerDay) });
    }

    [Theory]
    [InlineData(-1, 0, 1)]
    [InlineData(1, -1, 1)]
    [InlineData(1, 2, 1)]
    [InlineData(1, 0, 65_537)]
    public void AStormThatIsNotOne_IsRefusedBeforeAnyWaterMoves(long depth, int beforeQ16, int afterQ16)
    {
        using var world = new SoilTestWorld();

        AssertRefusedAndNothingMoves<ArgumentOutOfRangeException>(
            world, () => world.Input with { Storm = new StormStep(depth, beforeQ16, afterQ16, IsFirstStep: true) });
    }

    // One world, and the ground of a second one on another grid: its layers, its faces or its reaches.
    [Fact]
    public void AGroundOfAnotherGrid_IsRefusedBeforeAnyWaterMoves()
    {
        using var world = new SoilTestWorld();
        var other = new GridShape(SoilTestWorld.Side * 2, SoilTestWorld.Side / 2, SoilTestWorld.ChunkSide);
        var terrain = SoilTestWorld.FlatTerrain(other);
        var larger = new GridShape(SoilTestWorld.Side * 2, SoilTestWorld.Side, SoilTestWorld.ChunkSide);
        SoilGround[] grounds =
        [
            world.Ground with { Layers = SoilTestWorld.LayersOf(terrain) },
            world.Ground with { Closed = ClosedFaces.Derive(terrain, [], Elevation.UnitsPerMetre) },
            world.Ground with { Reaches = new AquiferReaches(larger, [new Mm2(0, 0), new Mm2(1_000, 0)], [], 1) },
        ];

        Assert.All(grounds, ground => AssertRefusedAndNothingMoves<ArgumentException>(
            world, () => new WaterStepInput { SoilGround = ground, SoilSubstep = Summer }));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(65_537)]
    public void ADryMoistureThatIsNotAFraction_IsRefusedBeforeAnyWaterMoves(int dryMoistureQ16)
    {
        using var world = new SoilTestWorld();

        AssertRefusedAndNothingMoves<ArgumentException>(
            world, () => new WaterStepInput { SoilGround = world.Ground with { DryMoistureQ16 = dryMoistureQ16 } });
    }

    private static void AssertRefusedAndNothingMoves<TError>(SoilTestWorld world, Func<WaterStepInput> input)
        where TError : Exception
    {
        var before = world.Export();

        Assert.Throws<TError>(() => world.Step(input()));

        SoilTestWorld.AssertSameWater(before, before.Soil!, world.Export());
    }

    // CA-H032a-R1: the films of a still chunk evaporate and its summary, and the water it wakes up with, are the new ones.
    [Fact]
    public void StillChunk_WhoseWaterEvaporates_IsSummarizedWithTheNewValue()
    {
        const int film = 4;
        var weak = new SoilSubstepInput(65_536 / 4, 2 * SoilTestWorld.UnitsPerMm * Fine / 10);
        using var world = new SoilTestWorld(bed: (_, _) => 1, sheet: (_, _) => film, moisture: _ => 1);
        using var every = new SoilTestWorld(
            bed: (_, _) => 1, sheet: (_, _) => film, moisture: _ => 1, computeEveryChunk: true);
        world.Step(new WaterStepInput());
        every.Step(new WaterStepInput());
        Assert.Empty(world.Solver.ActiveChunkList());

        var summary = world.Step(world.Input with { SoilSubstep = weak });
        every.Step(every.Input with { SoilSubstep = weak });

        Assert.Equal(2L * SoilTestWorld.Shape.CellCount, SoilTestWorld.SheetUnits(world.Export()));
        Assert.All(Enumerable.Range(0, summary.ChunkCount), chunk => Assert.Equal(
            2L * SoilTestWorld.ChunkSide * SoilTestWorld.ChunkSide, summary.At(new TerrainChunk(chunk)).VolumeUnits));

        // An odd number of substeps, so that a stale copy of the still chunks would come back.
        var wake = new WaterStepInput { Deposits = [new WaterDeposit(SoilTestWorld.CellAt(12, 12), 40_000)] };
        world.Step(wake, substeps: 3);
        every.Step(wake, substeps: 3);
        Assert.Equal(SoilTestWorld.Sheet(every.Export()), SoilTestWorld.Sheet(world.Export()));
    }

    // The percolation leaves in sixteenths of 0.1 L, and what does not make one stays in the soil (ADR-0013 D3).
    private static void RunBucketByHand(SoilLayers layers, SoilWater soil, WaterState sheet)
    {
        var bucket = new SoilBucket(layers, soil, new BucketTables(), 0);
        for (var index = 0; index < SoilTestWorld.Shape.CellCount; index++)
        {
            var cell = new CellIndex(index);
            var input = new BucketCell(Summer.Et0PerDay, 0) { HasSheet = sheet.WaterAt(cell) > 0 };
            var percolation = bucket.Step(cell, Summer.NaturalDaysQ16, input).Percolation;
            soil.SetWater(cell, soil.WaterAt(cell) + (uint)(percolation % 4_096));
        }
    }

    private static WaterStepInput EveryInput(SoilTestWorld world)
    {
        var cell = new CellIndex(1);
        return world.Input with
        {
            ElevationEdits = [new BedElevationEdit(cell, new Elevation(5))],
            ChannelEdits = [new ChannelEdit(new FaceIndex(1), null)],
            Withdrawals = [new WaterWithdrawal(cell, 0, 1, 2)],
            Transfers = [new WaterTransfer(cell, new CellIndex(2), 0, 1, 2)],
            Deposits = [new WaterDeposit(cell, 3)],
            RiverInflows = [new WaterDeposit(cell, 4)],
            Outlets = [cell],
            Rain = [new RegionalRain(0, 5)],
            SoilSubstep = Summer,
            SoilAdditions = [new WaterDeposit(cell, 6)],
            Storm = new StormStep(7, 0, 1, true),
            PercolationFactorsQ16 = [8],
        };
    }

    private static bool IsGiven(object? value) => value is IEnumerable list ? list.Cast<object>().Any() : value is not null;

#pragma warning disable CA1852 // DispatchProxy derives from it.
    private class InputRecorder : DispatchProxy
#pragma warning restore CA1852
    {
        public WaterStepInput? Input { get; private set; }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            Input = args!.OfType<WaterStepInput>().Single();

            return null;
        }
    }
}

/// <summary>A small valley over silt run by the twin with soil water: a pond at the top of a slope, wet and dry soil.</summary>
internal sealed class SoilTestWorld : IDisposable
{
    public const int Side = 32;
    public const int ChunkSide = 8;
    public const int UnitsPerMm = 40;
    public const long Fine = 65_536;
    public const int DryQ16 = 65_536 / 5;

    private const int SubstepsPerStep = 6;
    private const int Reference = 100_000;

    public static readonly GridShape Shape = new(Side, Side, ChunkSide);

    /// <summary>A quarter of a natural day at the 7 mm a day of the summer.</summary>
    public static readonly SoilSubstepInput Summer = new(65_536 / 4, 7 * UnitsPerMm * Fine);

    private static readonly Substrate Silt = Soil(infiltrationMm: 50, retentionMm: 180);
    private static readonly Substrate Gravel = Soil(infiltrationMm: 500, retentionMm: 40);

    private static Substrate Soil(int infiltrationMm, int retentionMm) => new()
    {
        Type = SubstrateType.Soil,
        InfiltrationMmPerDay = new Ratio(infiltrationMm, 1),
        RetentionMmPerM = new Ratio(retentionMm, 1),
        PercolationMmPerDay = new Ratio(5, 1),
        LateralMmPerDay = new Ratio(10, 1),
        FieldCapacityPct = new Ratio(60, 1),
        MaxBatterAngleDeg = 25,
    };

    private readonly bool _withSoil;
    private long _step;

    /// <param name="moisture">The moisture of each cell as a fraction; the default alternates wet and dry soil.</param>
    public SoilTestWorld(
        Func<int, int, double>? bed = null,
        Func<int, int, int>? sheet = null,
        Func<int, double>? moisture = null,
        IPartitionRunner? runner = null,
        bool withSoil = true,
        bool computeEveryChunk = false)
    {
        Terrain = FlatTerrain(Shape);
        Layers = LayersOf(Terrain);
        Closed = ClosedFaces.Derive(Terrain, [], Elevation.UnitsPerMetre);
        Solver = new CpuWaterSolver(
            Shape,
            WaterTestValley.Bed(Shape, bed ?? ((x, z) => ((Side - x) * 0.02) + (((x * 7) + (z * 5)) % 4 * 0.05))),
            WaterTestValley.Parameters with { ActivationPeriodSubsteps = 4 },
            runner ?? WaterTestValley.Runner)
        {
            ComputeEveryChunk = computeEveryChunk,
        };

        var state = new WaterState(Shape) { Soil = withSoil ? InitialSoil(Layers, moisture) : null };
        for (var index = 0; index < Shape.CellCount; index++)
        {
            state.SetWater(new CellIndex(index), (sheet ?? Pond)(index % Side, index / Side));
        }

        Solver.Load(state);
        _withSoil = withSoil;
    }

    public TerrainGrid Terrain { get; }

    public SoilLayers Layers { get; }

    public ClosedFaces Closed { get; }

    public CpuWaterSolver Solver { get; }

    public SoilGround Ground => new(Layers, Closed, DryQ16);

    /// <summary>An input that brings the ground and nothing else.</summary>
    public WaterStepInput Input => new() { SoilGround = Ground };

    public static CellIndex CellAt(int x, int z) => new((z * Side) + x);

    public static SoilWater InitialSoil(SoilLayers layers, Func<int, double>? moisture = null)
    {
        var soil = new SoilWater(Shape);
        for (var index = 0; index < Shape.CellCount; index++)
        {
            var cell = new CellIndex(index);
            soil.SetWater(cell, (uint)(layers.At(cell).MaxWater * (moisture ?? Patches)(index)));
        }

        return soil;
    }

    /// <summary>A soil substep every third step, with rain, a deposit and additions to the soil in between.</summary>
    public WaterStepInput InputOfStep(int step) => (step == 0 ? Input : new WaterStepInput()) with
    {
        SoilSubstep = step % 3 == 0 ? Summer : null,
        Rain = step % 5 == 1 ? [new RegionalRain(0, 7)] : [],
        Deposits = step % 4 == 2 ? [new WaterDeposit(CellAt(25, 25), 5_000)] : [],
        SoilAdditions = step % 2 == 0 ? [new WaterDeposit(CellAt(9, 9), 77), new WaterDeposit(CellAt(30, 30), 9_000)] : [],
    };

    /// <summary>The water an input brings, in units of 0.1 L.</summary>
    public static long Entering(WaterStepInput input) =>
        input.Rain.Sum(rain => (long)rain.UnitsPerCell * Shape.CellCount)
        + input.Deposits.Concat(input.SoilAdditions).Sum(entry => (long)entry.Units);

    public WaterChunkSummary Step(WaterStepInput input, int slice = int.MaxValue, int substeps = SubstepsPerStep)
    {
        _step++;
        Solver.BeginStep(_step, input, substeps);
        while (Solver.Advance(slice) > 0)
        {
        }

        return Solver.WaitSummary(_step);
    }

    /// <summary>Lays a metre of gravel on a cell and derives its layers again.</summary>
    /// <returns>The chunks whose layers have changed.</returns>
    public IReadOnlyList<TerrainChunk> LayGravel(CellIndex cell)
    {
        new TerrainEditor(Terrain).Apply(
            TerrainEdit.Fill(new CellThickness[] { new(cell, Elevation.UnitsPerMetre) }, 1, hasSoil: false));
        var context = default(StepContext) with { Step = 1 };
        Terrain.ChangeRecorder.Run(in context);

        return Layers.Refresh();
    }

    public WaterState Export()
    {
        var state = Solver.ExportState();
        Assert.Equal(_withSoil, state.Soil is not null);

        return state;
    }

    public static int[] Sheet(WaterState state) =>
        [.. Enumerable.Range(0, Shape.CellCount).Select(cell => state.WaterAt(new CellIndex(cell)))];

    public static long SheetUnits(WaterState state) => Sheet(state).Sum(units => (long)units);

    /// <summary>All the water of a state, in units f: sheet, soil, remainders and the rain still to fall.</summary>
    public static long Held(WaterState state) => (SheetUnits(state) * Fine)
        + state.Soil!.Water.Sum(water => (long)water)
        + state.Soil.Remainders.Sum(remainder => (long)remainder)
        + (state.Soil.PendingRain.Sum(units => (long)units) * Fine);

    public static void AssertSameWater(WaterState sheet, SoilWater soil, WaterState actual)
    {
        Assert.Equal(Sheet(sheet), Sheet(actual));
        Assert.Equal(soil.Water, actual.Soil!.Water);
        Assert.Equal(soil.Remainders, actual.Soil.Remainders);
        Assert.Equal(soil.PendingRain, actual.Soil.PendingRain);
    }

    public void Dispose() => Solver.Dispose();

    private static int Pond(int x, int z) => x is > 1 and < 6 && z is > 1 and < 12 ? 20_000 : 0;

    private static double Patches(int cell) => cell % 7 < 3 ? 0.95 : 0.3;

    public static SoilLayers LayersOf(TerrainGrid terrain) => new(terrain, [Silt, Gravel], 1);

    public static TerrainGrid FlatTerrain(GridShape shape)
    {
        T[] Filled<T>(T value) => [.. Enumerable.Repeat(value, shape.CellCount)];

        return new TerrainGrid(new InitialTerrain
        {
            Shape = shape,
            SubstrateIds = ["silt", "gravel"],
            Surface = Filled(Reference),
            ReferenceSurface = Filled(Reference),
            TopLayerSubstrate = Filled((byte)0),
            BottomSubstrate = Filled((byte)0),
            BottomTop = Filled(Reference - Elevation.UnitsPerMetre),
            Occupancy = Filled((byte)0),
        });
    }
}
