using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Tests.Guardado;
using TheGrass.Simulation.Time;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// The water processes of the step and the hash of the water (historia hidrologia-015): a walled valley of 8 x 8
/// cells with a river that enters at two cells and leaves at one, run by the CPU twin in a test world.
/// </summary>
public sealed class WaterProcessesTests
{
    internal const int Delay = 3;
    private const int Side = 8;
    private const int Metre = 10_000;
    private const int Floor = 10 * Metre;
    private const int Rim = 15 * Metre;
    private const int StepSeconds = 60;
    private const int DaysPerSeason = 15;

    // Half of a storm of 400 units per cell falls in its one step.
    private const long StormDepth = 400;
    private const int HalfInQ16 = 1 << 15;

    // Day 1 begins four steps before midnight: step 4 closes it, and its deferred daily step runs at step 4 + R.
    private const int ClosingStep = 4;
    private const int SecondsPerDay = 86_400;

    private const double VisibleMinDepthM = 0.05;
    private const double DryMaxMoisturePct = 20;
    private const int MudStripDays = 10;

    private static readonly int WaterUnitsPerMetre = (int)CpuWaterSolver.UnitsPerElevationUnit * Metre;

    private static readonly GridShape Shape = new(Side, Side, 4);
    private static readonly CellIndex[] Inlets = [new(At(1, 1)), new(At(2, 1))];
    private static readonly CellIndex Outlet = new(At(6, 6));

    // A golden list: a change of order shows up in the review (ADR-0002 D4).
    [Fact]
    public void Processes_RunFirstInPhaseTwo_InTheOrderInputsStepPublish()
    {
        using var world = new TestWorld();
        var reader = new ProcessDescriptor(
            "buildings.waterlogged", StepPhase.PerStep, Cadence.EveryStep, ["water.publish"], []);

        var order = ProcessSchedule.Build(world.Water.All.Select(process => process.Descriptor).Append(reader))
            .InPhase(StepPhase.PerStep)
            .Select(process => process.Id);

        Assert.Equal(["water.inputs", "water.step", "water.publish", "buildings.waterlogged"], order);
        Assert.All(
            world.Water.All.Where(process => process.Descriptor.Phase == StepPhase.PerStep),
            process => Assert.Equal(Cadence.EveryStep, process.Descriptor.Cadence));
    }

    [Fact]
    public void Step_RunsTheWaterOfTheWorldStep_AndPublishesAfterIt()
    {
        using var world = new TestWorld();

        world.Run(4);

        Assert.Equal([1L, 2L, 3L, 4L], world.Solver.Inputs.Keys);
        Assert.Equal(0, world.Solver.PendingSubsteps);
    }

    [Fact]
    public void CommandsOfPhaseOne_AreInTheWaterOfTheSameStep()
    {
        using var world = new TestWorld();
        var raised = new CellIndex(At(3, 3));
        world.OnCommands = step =>
        {
            if (step == 2)
            {
                world.Raise(raised, Metre);
                world.Water.Requests.Deposit(new WaterDeposit(new CellIndex(At(4, 4)), 500));
            }
        };

        world.Run(3);

        Assert.Equal([new BedElevationEdit(raised, new Elevation(Floor + Metre))], world.Solver.Inputs[2].ElevationEdits);
        Assert.Equal([new WaterDeposit(new CellIndex(At(4, 4)), 500)], world.Solver.Inputs[2].Deposits);
        Assert.All([1L, 3L], step => Assert.Empty(world.Solver.Inputs[step].ElevationEdits));
        Assert.All([1L, 3L], step => Assert.Empty(world.Solver.Inputs[step].Deposits));
    }

    [Fact]
    public void RequestsInAnyOrder_CloseInCanonicalOrder_WithTheDepositsSummedByCell()
    {
        using var forwards = new TestWorld();
        using var backwards = new TestWorld();
        var requests = new Action<WaterRequests>[]
        {
            water => water.Withdraw(new WaterWithdrawal(new CellIndex(At(4, 4)), 2, 7, 30)),
            water => water.Withdraw(new WaterWithdrawal(new CellIndex(At(3, 3)), 1, 9, 20)),
            water => water.Withdraw(new WaterWithdrawal(new CellIndex(At(3, 3)), 1, 8, 10)),
            water => water.Transfer(new WaterTransfer(new CellIndex(At(5, 5)), new CellIndex(At(2, 2)), 1, 4, 40)),
            water => water.Transfer(new WaterTransfer(new CellIndex(At(2, 5)), new CellIndex(At(2, 2)), 1, 4, 40)),
            water => water.Deposit(new WaterDeposit(new CellIndex(At(5, 2)), 100)),
            water => water.Deposit(new WaterDeposit(new CellIndex(At(2, 5)), 50)),
            water => water.Deposit(new WaterDeposit(new CellIndex(At(5, 2)), 25)),
        };
        Array.ForEach(requests, ask => ask(forwards.Water.Requests));
        Array.ForEach(requests.Reverse().ToArray(), ask => ask(backwards.Water.Requests));
        Assert.Equal(forwards.Hash(), backwards.Hash());

        forwards.Run(1);
        backwards.Run(1);

        var input = forwards.Solver.Inputs[1];
        Assert.Equal([(At(3, 3), 8L), (At(3, 3), 9L), (At(4, 4), 7L)], input.Withdrawals.Select(take => (take.Cell.Value, take.Requester)));
        Assert.Equal([At(2, 5), At(5, 5)], input.Transfers.Select(move => move.Source.Value));
        Assert.Equal([new WaterDeposit(new(At(5, 2)), 125), new WaterDeposit(new(At(2, 5)), 50)], input.Deposits.OrderByDescending(deposit => deposit.Units));
        Assert.Equal([At(5, 2), At(2, 5)], input.Deposits.Select(deposit => deposit.Cell.Value));
        Assert.Equal(forwards.Hash(), backwards.Hash());
    }

    [Fact]
    public void RequestsOfAStep_AreClosedOnce()
    {
        using var world = new TestWorld();
        world.Water.Requests.Deposit(new WaterDeposit(new CellIndex(At(4, 4)), 500));

        world.Run(2);

        Assert.Single(world.Solver.Inputs[1].Deposits);
        Assert.Empty(world.Solver.Inputs[2].Deposits);
    }

    // Historia 048: a load compares every cell with the bed the solver was built on, so that bed has one per cell.
    [Fact]
    public void Build_WithAMountedBedOfAnotherGrid_Throws()
    {
        var error = Assert.Throws<ArgumentException>(() => new TestWorld(mountedBed: [new Elevation(0)]));

        Assert.Equal("sources", error.ParamName);
    }

    // Historia 048 (m1 of its review): a save with works in course, and phase 1 edits more cells in the first step
    // after the load. That input carries both, in cell order, and a cell in both only once.
    [Fact]
    public void FirstInputAfterALoad_JoinsTheLoadedEditsAndThoseOfPhaseOne()
    {
        var loaded = new CellIndex(At(2, 3));
        var both = new CellIndex(At(4, 4));
        var edited = new CellIndex(At(3, 3));
        var mounted = TestWorld.GridBed();
        mounted[loaded.Value] = new Elevation(Floor - Metre);
        mounted[both.Value] = new Elevation(Floor - Metre);
        using var world = new TestWorld(mountedBed: mounted);
        world.Water.State.RebuildDerived(null!);
        world.OnCommands = step =>
        {
            if (step == 1)
            {
                world.Raise(edited, Metre);
                world.Raise(both, Metre);
            }
        };

        world.Run(2);

        Assert.Equal(
            [
                new BedElevationEdit(loaded, new Elevation(Floor)),
                new BedElevationEdit(edited, new Elevation(Floor + Metre)),
                new BedElevationEdit(both, new Elevation(Floor + Metre)),
            ],
            world.Solver.Inputs[1].ElevationEdits);
        Assert.Empty(world.Solver.Inputs[2].ElevationEdits);
    }

    // Historia 048 (m2 of its review): the mounted bed is used once, so the first input lets it go, loaded or not.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void FirstInput_ReleasesTheMountedBed(bool load)
    {
        var (world, mounted) = WorldWithATrackedBed(load);
        using (world)
        {
            world.Run(1);

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            Assert.False(mounted.IsAlive);
        }
    }

    // Out of line, so that no local of the test keeps the bed alive.
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static (TestWorld World, WeakReference Mounted) WorldWithATrackedBed(bool load)
    {
        var mounted = TestWorld.GridBed();
        var world = new TestWorld(mountedBed: mounted);
        if (load)
        {
            world.Water.State.RebuildDerived(null!);
        }

        return (world, new WeakReference(mounted));
    }

    // The rain of the storm reaches the input of its step (historia 014).
    [Fact]
    public void StormOfAStep_FallsInThatStep()
    {
        using var world = new TestWorld(stormStep: 2);

        world.Run(3);

        Assert.Equal([new RegionalRain(0, (int)(StormDepth / 2))], world.Solver.Inputs[2].Rain);
        Assert.Empty(world.Solver.Inputs[1].Rain);
        Assert.Empty(world.Solver.Inputs[3].Rain);
    }

    // The river enters through its inlets and leaves through its outlet in every step (historia 013).
    [Fact]
    public void River_EntersAndLeavesTheMapInEveryStep()
    {
        using var world = new TestWorld();
        var (river, boundary) = River();
        var calendar = new Calendar(StepSeconds, DaysPerSeason, 0);

        world.Run(5);

        foreach (var (step, input) in world.Solver.Inputs)
        {
            var expected = boundary.Split(river.TakeStep(calendar.DateAt(step - 1)));
            Assert.Equal(expected, input.RiverInflows);
            Assert.Equal([Outlet], input.Outlets);
        }

        Assert.True(world.Solver.Inputs[1].RiverInflows.Sum(inflow => inflow.Units) > 0);
    }

    [Fact]
    public void Publication_GivesTheSummaryOfStepKMinusR()
    {
        using var world = new TestWorld();
        Assert.Null(world.Water.Publication.Summary);

        for (var step = 1L; step <= 3 * Delay; step++)
        {
            world.Run(1);
            Assert.Equal(Math.Max(0, step - Delay), world.Water.Publication.Summary!.Step);
        }
    }

    [Fact]
    public void SheetAskedForInStepP_IsPublishedFromStepPPlusR()
    {
        using var world = new TestWorld();
        const long asked = 2;
        world.OnCommands = step =>
        {
            if (step == asked)
            {
                world.Water.Requests.Deposit(new WaterDeposit(new CellIndex(At(4, 4)), 900));
                world.Water.Publication.RequestSheet();
            }
        };

        world.Run((int)asked);
        var waterOfP = world.WaterOfCells();
        for (var step = asked + 1; step < asked + Delay; step++)
        {
            world.Run(1);
            Assert.Null(world.Water.Publication.Sheet);
        }

        world.Run(1);
        var sheet = world.Water.Publication.Sheet!;
        Assert.Equal(asked, sheet.Step);
        Assert.Equal(waterOfP, sheet.Water.ToArray());

        world.Run(2);
        Assert.Same(sheet, world.Water.Publication.Sheet);
    }

    // Historia 025: the evaluation of the day is a deferred daily step (ADR-0002 D5; hydrology F0, step 7).
    [Fact]
    public void CellStates_AreADeferredDailyStepOfTheWater()
    {
        using var world = new TestWorld();

        var daily = Assert.Single(world.Water.All, process => process.Descriptor.Phase == StepPhase.Daily);

        Assert.Equal("water.cell_states", daily.Descriptor.Id);
        Assert.Equal(Cadence.DeferredDayClose, daily.Descriptor.Cadence);
    }

    // CA-34 and CA-08d, in what is theirs: the states of day d are evaluated R steps after its close, with the photo
    // of its last step, not with the water left after it.
    [Fact]
    public void StatesOfTheDay_AreEvaluatedRStepsLater_WithThePhotoOfItsLastStep()
    {
        var centre = new CellIndex(At(4, 4));
        using var world = DayWorld(then: (world, step) =>
        {
            if (step == ClosingStep + 1)
            {
                ChangeInterior(world, -0.2);
            }
        });

        world.Run(ClosingStep + Delay - 1);
        Assert.Equal(CellWaterState.Dry, world.Water.CellStates.At(centre));
        Assert.Equal(CellWaterStates.NeverWet, world.Water.CellStates.DaysWithoutSheetAt(centre));

        world.Run(1);
        var photo = Assert.IsType<WaterSheet>(world.Water.Publication.Sheet);
        Assert.Equal(ClosingStep, photo.Step);
        Assert.True(photo.Water.Span[centre.Value] >= VisibleMinDepthM * WaterUnitsPerMetre);
        Assert.True(world.WaterOfCells()[centre.Value] < VisibleMinDepthM * WaterUnitsPerMetre);
        Assert.Equal(CellWaterState.Wet, world.Water.CellStates.At(centre));
        Assert.Equal(0, world.Water.CellStates.DaysWithoutSheetAt(centre));
    }

    // The sheet has one slot: a sheet asked for just before the close keeps the photo of the day from arriving.
    [Fact]
    public void PhotoOfTheDayNotPublished_FailsTheDeferredStep()
    {
        using var world = DayWorld(then: (world, step) =>
        {
            if (step == ClosingStep - 1)
            {
                world.Water.Publication.RequestSheet();
            }
        });

        world.Run(ClosingStep + Delay - 1);

        var error = Assert.Throws<InvalidOperationException>(() => world.Run(1));
        Assert.Contains($"photo of step {ClosingStep}", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Hash_IncludesTheCellStates()
    {
        var dry = DayWorld(moisturePct: 0);
        var damp = DayWorld(moisturePct: 100);
        dry.Run(ClosingStep + Delay);
        damp.Run(ClosingStep + Delay);

        AssertHashesDiffer(dry, damp);
    }

    // CA-22a, within one process: the same world and the same orders give the same hash.
    [Fact]
    public void SameWorldAndOrders_GiveTheSameHash()
    {
        using var first = Scripted();
        using var second = Scripted();

        first.Run(30);
        second.Run(30);

        Assert.Equal(first.Hash(), second.Hash());
        Assert.NotEqual(new TestWorld().Hash(), first.Hash());
        Assert.Equal("water", first.Water.State.SystemId);
    }

    [Fact]
    public void Hash_IncludesTheWaterOfEveryCell()
    {
        var state = new WaterState(Shape);
        state.SetWater(new CellIndex(At(4, 4)), 1);

        AssertHashesDiffer(new TestWorld(), new TestWorld(state));
    }

    // -0 and 0 differ by their bits (ADR-0002 D11).
    [Fact]
    public void Hash_ReadsTheFlowsByTheirBits()
    {
        var positive = new WaterState(Shape);
        var negative = new WaterState(Shape);
        positive.SetFlow(new FaceIndex(10), 0.0);
        negative.SetFlow(new FaceIndex(10), -0.0);

        AssertHashesDiffer(new TestWorld(positive), new TestWorld(negative));
    }

    // Decision D9 of 2026-12-12.
    [Fact]
    public void Hash_IncludesTheRemainderOfEveryFace()
    {
        var state = new WaterState(Shape);
        state.SetRemainder(new FaceIndex(10), 1);

        AssertHashesDiffer(new TestWorld(), new TestWorld(state));
    }

    [Fact]
    public void Hash_IncludesThePendingSummaries()
    {
        var other = new WaterChunkSummary(0, Enumerable.Repeat(new ChunkWater(1, 1, 1, new Elevation(Floor)), Shape.ChunkCount).ToArray())
        {
            RiverInflowUnits = 1,
        };

        AssertHashesDiffer(new TestWorld(), new TestWorld(pending: other));
    }

    [Fact]
    public void Hash_IncludesTheRequestsNotYetClosed()
    {
        var asked = new TestWorld();
        asked.Water.Requests.Withdraw(new WaterWithdrawal(new CellIndex(At(4, 4)), 1, 1, 1));

        AssertHashesDiffer(new TestWorld(), asked);
    }

    // Historias 012 and 013.
    [Fact]
    public void Hash_IncludesTheRemaindersOfTheRiverAndOfItsInlets()
    {
        var inflow = new TestWorld();
        inflow.River.Restore(1);
        var inlets = new TestWorld();
        inlets.Boundary.Restore(1);

        AssertHashesDiffer(new TestWorld(), inflow);
        AssertHashesDiffer(new TestWorld(), inlets);
        AssertHashesDiffer(inflow, inlets);
    }

    [Fact]
    public void Hash_IncludesTheSheetAskedFor()
    {
        var asked = new TestWorld();
        asked.Water.Publication.RequestSheet();

        AssertHashesDiffer(new TestWorld(), asked);
    }

    // The water numbers its steps as the world does: the summary k − R is that of world step k − R.
    [Fact]
    public void WaterOfAnotherStep_IsRejected()
    {
        using var world = new TestWorld(nextWaterStep: 5);

        Assert.Throws<InvalidOperationException>(() => world.Run(1));
    }

    internal static int At(int x, int z) => (z * Side) + x;

    /// <summary>
    /// A world whose day 1 closes at <see cref="ClosingStep"/>, with 0.2 m on every inner cell from step 1 and then
    /// the commands of the test.
    /// </summary>
    internal static TestWorld DayWorld(double moisturePct = 0, Action<TestWorld, long>? then = null)
    {
        var world = new TestWorld(startSecondOfDay: SecondsPerDay - (ClosingStep * StepSeconds), moisturePct: moisturePct);
        world.OnCommands = step =>
        {
            if (step == 1)
            {
                ChangeInterior(world, 0.2);
            }

            then?.Invoke(world, step);
        };

        return world;
    }

    // Deposits or withdraws the same depth on every cell inside the rim.
    internal static void ChangeInterior(TestWorld world, double depthM)
    {
        var units = (int)Math.Round(Math.Abs(depthM) * WaterUnitsPerMetre);
        for (var z = 1; z < Side - 1; z++)
        {
            for (var x = 1; x < Side - 1; x++)
            {
                var cell = new CellIndex(At(x, z));
                if (depthM > 0)
                {
                    world.Water.Requests.Deposit(new WaterDeposit(cell, units));
                }
                else
                {
                    world.Water.Requests.Withdraw(new WaterWithdrawal(cell, 1, cell.Value, units));
                }
            }
        }
    }

    private static void AssertHashesDiffer(TestWorld first, TestWorld second)
    {
        using (first)
        using (second)
        {
            Assert.NotEqual(first.Hash(), second.Hash());
        }
    }

    // Rain, a raise of the bed, a deposit, a withdrawal and a sheet, all through the processes.
    private static TestWorld Scripted()
    {
        var world = new TestWorld(stormStep: 4);
        world.OnCommands = step =>
        {
            switch (step)
            {
                case 2:
                    world.Raise(new CellIndex(At(3, 3)), Metre / 10);
                    world.Water.Requests.Deposit(new WaterDeposit(new CellIndex(At(4, 4)), 2_000));
                    break;
                case 6:
                    world.Water.Requests.Withdraw(new WaterWithdrawal(new CellIndex(At(4, 4)), 1, 1, 300));
                    world.Water.Publication.RequestSheet();
                    break;
            }
        };

        return world;
    }

    private static (RiverInflow River, RiverBoundary Boundary) River()
    {
        // 600.06 units per step: the river owes a fraction of a unit, and its remainder moves.
        var inflow = new HydrologyInflowParameters
        {
            SpringM3PerS = Ratio.ParseDecimal("0.0010001"),
            SummerM3PerS = Ratio.ParseDecimal("0.0010001"),
            AutumnM3PerS = Ratio.ParseDecimal("0.0010001"),
            WinterM3PerS = Ratio.ParseDecimal("0.0010001"),
            DryYearFactor = Ratio.ParseDecimal("0.5"),
            WetYearFactor = Ratio.ParseDecimal("1.6"),
        };
        var flood = new HydrologyFloodParameters
        {
            PeakInflowFactor = new Ratio(4, 1),
            PeakDays = 3,
            MarginM = 0.2,
            HysteresisM = 0.05,
            BankToleranceM = 60,
            MudStripDays = 10,
        };
        var purposes = new HydrologyRollPurposes(RollPurposeRegistry.Validate(HydrologyRollPurposes.TextIds));
        var peak = new FloodPeak(new KeyedRandom(new WorldSeed(7)), purposes, flood, DaysPerSeason);
        var river = new RiverInflow(inflow, peak, new RiverClock(new Ratio(1, 1), StepSeconds), new NormalYears());

        return (river, new RiverBoundary(Inlets, [Outlet]));
    }

    private sealed class NormalYears : IYearTypeSource
    {
        public YearType CurrentYearType => YearType.Normal;
    }

    private sealed class OneStorm(long stormStep) : IRainSource
    {
        public bool TryGetStormStep(long worldStep, out StormStep storm)
        {
            storm = new StormStep(StormDepth, 0, HalfInQ16, IsFirstStep: true);

            return worldStep == stormStep;
        }
    }

    // A process of phase 1 that runs what the test gives it, as a command would.
    private sealed class CommandProbe(Action<long> run) : IStepProcess
    {
        public ProcessDescriptor Descriptor { get; } =
            new("test.commands", StepPhase.Commands, Cadence.EveryStep, [], []);

        public void Run(in StepContext context) => run(context.Step);
    }

    /// <summary>A world of the water processes alone, with the terrain recorder closing phase 1.</summary>
    internal sealed class TestWorld : IDisposable
    {
        private readonly TerrainGrid _grid;
        private readonly SimulationStep _step;

        public TestWorld(
            WaterState? state = null,
            WaterChunkSummary? pending = null,
            long stormStep = -1,
            long nextWaterStep = 1,
            int startSecondOfDay = 0,
            double moisturePct = 0,
            IReadOnlyList<string>? systemIds = null,
            Elevation[]? mountedBed = null)
        {
            _grid = Grid();
            var bed = Enumerable.Range(0, Shape.CellCount).Select(cell => _grid.Effective(new CellIndex(cell))).ToArray();
            Solver = new RecordingSolver(
                new CpuWaterSolver(Shape, bed, WaterTestValley.Parameters, WaterTestValley.Runner));

            var dry = new WaterChunkSummary(
                0, Enumerable.Repeat(new ChunkWater(0, 0, 0, new Elevation(0)), Shape.ChunkCount).ToArray());
            var pendingSummaries = Enumerable.Repeat(dry, Delay - 1).Prepend(pending ?? dry).ToArray();
            var snapshot = new WaterSnapshot(nextWaterStep, state ?? new WaterState(Shape), pendingSummaries);
            var simulation = new WaterSimulation(
                Solver, WaterTestValley.Parameters, snapshot, systemIds ?? ["colonists", "irrigation", "waterworks"]);
            Simulation = simulation;

            (River, Boundary) = WaterProcessesTests.River();
            Water = new WaterProcesses(
                simulation,
                new WaterInputSources(
                    _grid, _grid.ChangeRecorder.Changes, new OneStorm(stormStep), River, Boundary, mountedBed ?? bed),
                new CellWaterStates(Shape, VisibleMinDepthM, DryMaxMoisturePct, MudStripDays),
                new CellWaterStatesTests.FixedMoisture(moisturePct));

            IStepProcess[] processes = [new CommandProbe(step => OnCommands?.Invoke(step)), _grid.ChangeRecorder, .. Water.All];
            var time = new WorldTimeParameters(StepSeconds, 2_400, DaysPerSeason, startSecondOfDay);
            _step = new SimulationStep(time, Queue(), processes, deferred: new DeferredDayState(time, Delay));
        }

        public RecordingSolver Solver { get; }

        public WaterProcesses Water { get; }

        public WaterSimulation Simulation { get; }

        public RiverInflow River { get; }

        public RiverBoundary Boundary { get; }

        public Action<long>? OnCommands { get; set; }

        public void Run(int steps)
        {
            for (var i = 0; i < steps; i++)
            {
                _step.Run();
            }
        }

        public ulong Hash() => new StateHasher([Water.State]).Compute().Total;

        public long CompletedSteps => _step.StepCount;

        /// <summary>Loads the water a save holds and resumes the clock where it stopped, as a load does.</summary>
        public void Load(byte[] savedWater, long completedSteps)
        {
            SavableStateRoundTrip.Load(Water.State, savedWater, Water.State.StateVersion);
            _step.Resume(completedSteps);
        }

        public int[] WaterOfCells()
        {
            var state = Solver.ExportState();

            return Enumerable.Range(0, Shape.CellCount).Select(cell => state.WaterAt(new CellIndex(cell))).ToArray();
        }

        public void Raise(CellIndex cell, int units)
        {
            var edit = TerrainEdit.ObstacleRise(new[] { new CellThickness(cell, units) });
            var editor = new TerrainEditor(_grid);

            Assert.True(editor.CanApply(edit, out _));
            Assert.Empty(editor.Apply(edit));
        }

        public void Deposit(CellIndex cell, int units) => Water.Requests.Deposit(new WaterDeposit(cell, units));

        public void Excavate(CellIndex cell, int units)
        {
            var edit = TerrainEdit.Excavation(new[] { new CellThickness(cell, units) });
            var editor = new TerrainEditor(_grid);

            Assert.True(editor.CanApply(edit, out _));
            editor.Apply(edit);
        }

        /// <summary>The grid of the world, for a save of the terrain (obras hidráulicas 002).</summary>
        public TerrainGrid Terrain => _grid;

        public void PlaceChannels(params FaceChannelRow[] channels) => Edit(TerrainEdit.ChannelPlacement(channels));

        public void RemoveChannels(params FaceIndex[] faces) => Edit(TerrainEdit.ChannelRemoval(faces));

        public void Dispose() => Solver.Dispose();

        private void Edit(TerrainEdit edit)
        {
            var editor = new TerrainEditor(_grid);

            Assert.True(editor.CanApply(edit, out _));
            Assert.Empty(editor.Apply(edit));
        }

        /// <summary>A new copy of the effective bed of every cell of the valley, as the solver is built on.</summary>
        public static Elevation[] GridBed()
        {
            var grid = Grid();

            return Enumerable.Range(0, Shape.CellCount).Select(cell => grid.Effective(new CellIndex(cell))).ToArray();
        }

        private static bool IsRim(int cell) => cell % Side is 0 or Side - 1 || cell / Side is 0 or Side - 1;

        private static T[] Filled<T>(T value) => Enumerable.Repeat(value, Shape.CellCount).ToArray();

        private static TerrainGrid Grid()
        {
            var surface = Enumerable.Range(0, Shape.CellCount)
                .Select(cell => IsRim(cell) ? Rim : Floor)
                .ToArray();

            return new TerrainGrid(new InitialTerrain
            {
                Shape = Shape,
                SubstrateIds = ["substrate.earth"],
                Surface = surface,
                ReferenceSurface = surface,
                TopLayerSubstrate = Filled((byte)0),
                BottomSubstrate = Filled((byte)0),
                BottomTop = Filled(Floor - (3 * Metre)),
                Occupancy = Filled((byte)0),
            });
        }

        private static CommandQueue Queue()
        {
            var types = new CommandTypeRegistry();
            types.Close();

            return new CommandQueue(types, new EmitterTable([], []));
        }
    }

    /// <summary>The twin, noting the input of every step it begins.</summary>
    internal sealed class RecordingSolver(CpuWaterSolver inner) : IWaterSolver
    {
        private int _pending;

        // A sheet already read back but not yet handed over: it arrives only when waited for.
        private WaterSheet? _held;

        public SortedDictionary<long, WaterStepInput> Inputs { get; } = [];

        public int PendingSubsteps => _pending;

        /// <summary>Historia 029f: the sheet asked for never arrives before it is waited for, as a slow GPU.</summary>
        public bool HoldSheets { get; set; }

        public int SheetWaits { get; private set; }

        public void Load(WaterState state) => inner.Load(state);

        public void BeginStep(long worldStep, WaterStepInput input, int substeps)
        {
            inner.BeginStep(worldStep, input, substeps);
            Inputs.Add(worldStep, input);
            _pending = substeps;
        }

        public int Advance(int maxSubsteps) => _pending = inner.Advance(maxSubsteps);

        public bool TryTakeSummary(long worldStep, out WaterChunkSummary summary) =>
            inner.TryTakeSummary(worldStep, out summary);

        public WaterChunkSummary WaitSummary(long worldStep) => inner.WaitSummary(worldStep);

        public void RequestSheet(long worldStep) => inner.RequestSheet(worldStep);

        public bool TryTakeSheet(out WaterSheet sheet)
        {
            if (!HoldSheets)
            {
                return inner.TryTakeSheet(out sheet);
            }

            if (inner.TryTakeSheet(out var arrived))
            {
                _held = arrived;
            }

            sheet = null!;

            return false;
        }

        public WaterSheet WaitSheet(long worldStep)
        {
            SheetWaits++;
            if (HoldSheets)
            {
                TryTakeSheet(out _);
                if (_held is { } held && held.Step == worldStep)
                {
                    _held = null;

                    return held;
                }
            }

            return inner.WaitSheet(worldStep);
        }

        public WaterState ExportState() => inner.ExportState();

        public void Dispose() => inner.Dispose();
    }
}
