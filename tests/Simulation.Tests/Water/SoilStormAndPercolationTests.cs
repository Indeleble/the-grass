using System;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>Story 032b of hidrología: the storm, the factor of each reach and the percolation sums in the twin.</summary>
public sealed class SoilStormAndPercolationTests
{
    private const long Fine = SoilTestWorld.Fine;
    private const int One = 65_536;

    // The percolation moves in sixteenths of a unit of 0.1 L (ADR-0013 D3).
    private const int Grain = 4_096;

    private const long StormUnits = 70 * SoilTestWorld.UnitsPerMm;

    private static readonly int[] Hyetograph = [0, 20_000, 50_000, One];

    private static readonly SoilSubstepInput Summer = SoilTestWorld.Summer;

    // CA-09a inside the step: the soil takes its part of the whole storm at once and the rest falls by its fractions.
    [Fact]
    public void Storm_InfiltratesOnItsFirstStepAndPoursTheRestByItsFractions()
    {
        using var world = new SoilTestWorld();
        var pond = SoilTestWorld.SheetUnits(world.Export());
        var soil = SoilTestWorld.InitialSoil(world.Layers);
        var fallen = new WaterState(SoilTestWorld.Shape);
        var byHand = new Infiltration(world.Layers, soil);

        for (var step = 0; step < Hyetograph.Length - 1; step++)
        {
            world.Step((step == 0 ? world.Input : new WaterStepInput()) with { Storm = StormOf(step) });

            byHand.RunStorm(StormOf(step), fallen, default);
            var state = world.Export();
            Assert.Equal(soil.Water, state.Soil!.Water);
            Assert.Equal(soil.PendingRain, state.Soil.PendingRain);
            Assert.Equal(pond + SoilTestWorld.SheetUnits(fallen), SoilTestWorld.SheetUnits(state));
        }

        Assert.All(world.Export().Soil!.PendingRain, pending => Assert.Equal(0, pending));
    }

    [Fact]
    public void Storm_KeepsTheBalanceExact()
    {
        using var world = new SoilTestWorld();
        var start = SoilTestWorld.Held(world.Export());
        for (var step = 0; step < 6; step++)
        {
            world.Step(StormyInput(world, step));

            var losses = world.Solver.SoilLosses;
            var added = SoilTestWorld.Shape.CellCount * StormUnits * Fine;
            Assert.Equal(start + added, SoilTestWorld.Held(world.Export()) + losses.Evaporated + losses.Percolated);
        }
    }

    // Review of 018: water poured on a chunk nobody computes would stay where it fell.
    [Fact]
    public void Storm_WakesTheStillChunksItRainsOn()
    {
        using var world = new SoilTestWorld(sheet: (_, _) => 0, moisture: _ => 1);
        using var every = new SoilTestWorld(sheet: (_, _) => 0, moisture: _ => 1, computeEveryChunk: true);
        world.Step(world.Input);
        every.Step(every.Input);
        Assert.Empty(world.Solver.ActiveChunkList());

        for (var step = 0; step < Hyetograph.Length - 1; step++)
        {
            world.Step(new WaterStepInput { Storm = StormOf(step) });
            every.Step(new WaterStepInput { Storm = StormOf(step) });
        }

        var state = world.Export();
        Assert.NotEmpty(world.Solver.ActiveChunkList());
        Assert.True(SoilTestWorld.Sheet(state).Distinct().Count() > 1);
        SoilTestWorld.AssertSameWater(every.Export(), every.Export().Soil!, state);
    }

    [Fact]
    public void StormThatCannotGoIn_IsRefusedBeforeAnyWaterMoves()
    {
        using var world = new SoilTestWorld();
        using var bare = new SoilTestWorld(withSoil: false);
        var before = SoilTestWorld.Held(world.Export());
        var storm = world.Input with { Storm = StormOf(0) };

        Assert.Throws<ArgumentException>(() => bare.Step(new WaterStepInput { Storm = StormOf(0) }));
        Assert.Throws<ArgumentException>(() => world.Step(storm with { Rain = [new RegionalRain(0, 1)] }));
        Assert.Throws<ArgumentException>(
            () => world.Step(storm with { Storm = StormOf(0) with { TotalDepth = int.MaxValue + 1L } }));

        Assert.Equal(before, SoilTestWorld.Held(world.Export()));
    }

    [Fact]
    public void Percolation_IsScaledByTheFactorOfItsReach()
    {
        using var world = new SoilTestWorld(sheet: (_, _) => 0);
        int[] factors = [One / 3, 0];
        var reaches = Reaches();
        var soil = SoilTestWorld.InitialSoil(world.Layers);
        var bucket = new SoilBucket(world.Layers, soil, new BucketTables(), 0);
        var expected = new long[SoilTestWorld.Shape.ChunkCount];
        for (var index = 0; index < SoilTestWorld.Shape.CellCount; index++)
        {
            var cell = new CellIndex(index);
            var wanted = bucket.Step(cell, Summer.NaturalDaysQ16, new BucketCell(Summer.Et0PerDay, 0)).Percolation;
            expected[SoilTestWorld.Shape.ChunkOf(cell).Value] += (wanted * factors[reaches.ReachOf(cell)] >> 16) / Grain;
        }

        world.Step(new WaterStepInput
        {
            SoilGround = world.Ground with { Reaches = reaches },
            SoilSubstep = Summer,
            PercolationFactorsQ16 = factors,
        });

        var sums = world.Solver.TakePercolation();
        Assert.Equal(expected, sums.Select(sum => (long)sum));
        Assert.Contains(sums, sum => sum > 0);
        Assert.Contains(sums, sum => sum == 0);
    }

    [Fact]
    public void Factors_ThatAreNotOnePerReach_AreRefused()
    {
        using var world = new SoilTestWorld();
        var withReaches = new WaterStepInput { SoilGround = world.Ground with { Reaches = Reaches() }, SoilSubstep = Summer };

        Assert.Throws<ArgumentException>(() => new WaterStepInput { PercolationFactorsQ16 = [One + 1] });
        Assert.Throws<ArgumentException>(() => world.Step(withReaches with { PercolationFactorsQ16 = [One] }));
        Assert.Throws<ArgumentException>(
            () => world.Step(world.Input with { SoilSubstep = Summer, PercolationFactorsQ16 = [One, One] }));
    }

    // The sums are state: they add up over the substeps, go with an export and start again once taken.
    [Fact]
    public void PercolationSums_AddUpGoWithTheStateAndStartAgainWhenTaken()
    {
        using var world = new SoilTestWorld();
        using var loaded = new SoilTestWorld();
        world.Step(world.Input with { SoilSubstep = Summer });
        loaded.Solver.Load(world.Export());
        world.Step(new WaterStepInput { SoilSubstep = Summer });
        loaded.Step(loaded.Input with { SoilSubstep = Summer });

        var sums = world.Solver.TakePercolation();

        Assert.Equal(world.Solver.SoilLosses.Percolated, sums.Sum(sum => (long)sum) * Grain);
        Assert.Equal(sums, loaded.Solver.TakePercolation());
        Assert.All(world.Solver.TakePercolation(), sum => Assert.Equal(0u, sum));
    }

    [Fact]
    public void OnlyASolverThatSaysSo_RunsTheSoilMoisture()
    {
        using var world = new SoilTestWorld();
        var other = new WaterProcessesTests.RecordingSolver(world.Solver);

        Assert.True(RunsSoilMoisture(world.Solver));
        Assert.False(RunsSoilMoisture(other));
        Assert.Throws<NotSupportedException>(() => ((IWaterSolver)other).TakePercolation());
    }

    private static bool RunsSoilMoisture(IWaterSolver solver) => solver.RunsSoilMoisture;

    // D9: a solver reads the layers it was given, and an edit reaches it with its dirty chunk.
    [Fact]
    public void EditedLayers_ReachTheSubstepWithTheirDirtyChunks()
    {
        using var stale = new SoilTestWorld();
        using var sent = new SoilTestWorld();
        using var untouched = new SoilTestWorld();
        using var edited = new SoilTestWorld();
        stale.Step(stale.Input);
        sent.Step(sent.Input);
        untouched.Step(untouched.Input);
        _ = stale.LayGravel(SoilTestWorld.CellAt(9, 9));
        var dirty = sent.LayGravel(SoilTestWorld.CellAt(9, 9));
        _ = edited.LayGravel(SoilTestWorld.CellAt(9, 9));
        edited.Step(edited.Input);

        var substep = new WaterStepInput { SoilSubstep = Summer };
        stale.Step(substep);
        untouched.Step(substep);
        edited.Step(substep);
        sent.Step(substep with { SoilGround = sent.Ground with { DirtyChunks = dirty } });

        Assert.Single(dirty);
        Assert.Equal(untouched.Export().Soil!.Water, stale.Export().Soil!.Water);
        Assert.Equal(edited.Export().Soil!.Water, sent.Export().Soil!.Water);
        Assert.NotEqual(stale.Export().Soil!.Water, sent.Export().Soil!.Water);
    }

    [Fact]
    public void DirtyChunkBeyondTheMap_IsRefused()
    {
        using var world = new SoilTestWorld();
        var beyond = world.Ground with { DirtyChunks = [new TerrainChunk(SoilTestWorld.Shape.ChunkCount)] };

        Assert.Throws<ArgumentOutOfRangeException>(() => world.Step(new WaterStepInput { SoilGround = beyond }));
    }

    // D19: films under the still chunks, dry and wet soil, against the twin that computes every chunk.
    [Fact]
    public void Substep_OnTheChunksTheSurfaceLeavesOut_GivesTheSameAsComputingThemAll()
    {
        using var world = new SoilTestWorld(sheet: (x, _) => x % 5);
        using var every = new SoilTestWorld(sheet: (x, _) => x % 5, computeEveryChunk: true);
        for (var step = 0; step < 5; step++)
        {
            var input = (step == 0 ? world.Input : new WaterStepInput()) with { SoilSubstep = Summer };
            var summary = world.Step(input);
            var expected = every.Step(input);

            Assert.True(world.Solver.ActiveChunkList().Length < SoilTestWorld.Shape.ChunkCount);
            SoilTestWorld.AssertSameWater(every.Export(), every.Export().Soil!, world.Export());
            Assert.All(
                Enumerable.Range(0, summary.ChunkCount).Select(chunk => new TerrainChunk(chunk)),
                chunk => Assert.Equal(expected.At(chunk), summary.At(chunk)));
        }

        Assert.Equal(every.Solver.TakePercolation(), world.Solver.TakePercolation());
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
        for (var step = 0; step < 6; step++)
        {
            var input = StormyInput(expected, step);
            expected.Step(input);
            actual.Step(input, slice);
        }

        SoilTestWorld.AssertSameWater(expected.Export(), expected.Export().Soil!, actual.Export());
        var sums = expected.Solver.TakePercolation();
        Assert.Contains(sums, sum => sum > 0);
        Assert.Equal(sums, actual.Solver.TakePercolation());
    }

    // CA-H032b-R1: with the room of the reach read only at the close, a day may percolate more than fits. Nothing is
    // lost: the aquifer stays full and the excess is discharged the same day.
    [Fact]
    public void PercolationOverTheRoomOfTheReach_IsDischargedAtTheClose()
    {
        var parameters = new HydrologyAquiferParameters
        {
            ZoneLengthM = 32,
            CapacityM3PerHa = 1,
            DischargePerDay = new Ratio(1, 100),
            InitialLevelFraction = new Ratio(1, 1),
        };
        var aquifer = new Aquifer(parameters, new Ratio(1, 1), [SoilTestWorld.Shape.CellCount]);
        aquifer.Restore([aquifer.CapacityOf(0)]);
        using var world = new SoilTestWorld(moisture: _ => 1);
        world.Step(world.Input with { SoilSubstep = Summer });
        var percolated = world.Solver.TakePercolation().Sum(sum => (long)sum) * Grain;
        var held = aquifer.VolumeOf(0) + percolated;
        Assert.True(percolated > aquifer.RoomOf(0));

        var discharge = aquifer.CloseDay([percolated])[0];

        Assert.Equal(aquifer.CapacityOf(0), aquifer.VolumeOf(0));
        Assert.Equal(held, aquifer.VolumeOf(0) + discharge);
    }

    private static StormStep StormOf(int step) =>
        new(StormUnits, Hyetograph[step], Hyetograph[step + 1], IsFirstStep: step == 0);

    // The storm on the first three steps, with a soil substep on every other one, two reaches and an addition.
    private static WaterStepInput StormyInput(SoilTestWorld world, int step) => new()
    {
        SoilGround = step == 0 ? world.Ground with { Reaches = Reaches() } : null,
        Storm = step < Hyetograph.Length - 1 ? StormOf(step) : null,
        SoilSubstep = step % 2 == 1 ? Summer : null,
        PercolationFactorsQ16 = [One / 2, One],
    };

    // Two reaches, the west and the east half of the map.
    private static AquiferReaches Reaches()
    {
        const int middleMm = SoilTestWorld.Side * GridResolve.CellSizeMm / 2;

        return new AquiferReaches(
            SoilTestWorld.Shape, [new Mm2(0, middleMm), new Mm2(2 * middleMm, middleMm)], [], middleMm / 1_000.0);
    }
}
