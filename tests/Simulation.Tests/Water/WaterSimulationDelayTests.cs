using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>The read delay R and the exportable state (historia hidrologia-008).</summary>
public sealed class WaterSimulationDelayTests
{
    private const int Delay = 3;

    // Short steps, so that a dam break is still moving after many of them and the substep count keeps changing.
    private static readonly WaterSolverParameters Parameters = WaterTestValley.Parameters with
    {
        StepSeconds = 5,
        ActivationPeriodSubsteps = 4,
    };

    private static readonly GridShape Shape = new(32, 8, 4);

    [Theory]
    [InlineData(1)]
    [InlineData(Delay)]
    [InlineData(8)]
    public void EachStep_PlansWithTheSummaryOfTheStepRBefore(int delay)
    {
        // Every step reports a different depth, so that the count tells which summary was used.
        var solver = new ScriptedSolver();
        var initial = ScriptedSolver.SummaryOf(-1, depth: 500);
        var water = new WaterSimulation(
            solver, Parameters, WaterSnapshot.Initial(new WaterState(Shape), initial, delay));

        for (var step = 0; step < 20; step++)
        {
            Run(water);
            var expected = step < delay ? initial : ScriptedSolver.SummaryOf(step - delay);

            Assert.Equal(WaterSubstepPlanner.Plan(expected, Parameters), solver.Substeps[step]);
            Assert.Equal(expected.Step, water.Published!.Step);
        }

        Assert.Equal(Enumerable.Range(0, 20).Select(step => (long)step), solver.Steps);
    }

    [Fact]
    public void NothingIsPublished_BeforeTheFirstStep()
    {
        using var solver = Solver();
        var water = new WaterSimulation(solver, Parameters, DamBreak());

        Assert.Null(water.Published);
    }

    [Fact]
    public void LateSummary_IsWaitedForWhenItsTurnComes()
    {
        var solver = new ScriptedSolver { Late = true };
        var water = new WaterSimulation(
            solver, Parameters, WaterSnapshot.Initial(new WaterState(Shape), ScriptedSolver.SummaryOf(-1), Delay));

        for (var step = 0; step < 10; step++)
        {
            Run(water);

            // Step k waits for k − R and for nothing newer.
            Assert.Equal(Enumerable.Range(0, Math.Max(0, step - Delay + 1)).Select(s => (long)s), solver.Waited);
        }
    }

    [Fact]
    public void SolverThatDeliversLate_GivesTheSameResult()
    {
        using var onTime = Solver();
        using var twin = Solver();
        var late = new LateSolver(twin);
        var expected = new WaterSimulation(onTime, Parameters, DamBreak());
        var actual = new WaterSimulation(late, Parameters, DamBreak());

        for (var step = 0; step < 30; step++)
        {
            Run(expected);
            Run(actual);
        }

        Assert.Equal(30 - Delay, late.Waits);
        AssertSame(expected.Export(), actual.Export());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(Delay)]
    [InlineData(11)]
    public void ExportedAtABoundaryAndLoadedInANewSolver_ContinuesAsWithoutStopping(int stop)
    {
        using var wholeSolver = Solver();
        using var firstSolver = Solver();
        using var secondSolver = Solver();
        var whole = new WaterSimulation(wholeSolver, Parameters, DamBreak());
        var first = new WaterSimulation(firstSolver, Parameters, DamBreak());
        for (var step = 0; step < stop; step++)
        {
            Run(whole);
            Run(first);
        }

        var saved = first.Export();
        var resumed = new WaterSimulation(secondSolver, Parameters, saved);

        Assert.Equal(stop, saved.NextStep);
        Assert.Equal(Delay, saved.PendingSummaries.Count);
        for (var step = stop; step < stop + 12; step++)
        {
            Run(whole);
            Run(resumed);
            Assert.Equal(whole.Published!.Step, resumed.Published!.Step);
        }

        AssertSame(whole.Export(), resumed.Export());
    }

    // Guards the test above: with the same count at every step, any summary would do.
    [Fact]
    public void DamBreakOfTheseTests_ChangesItsSubstepCountWithinTheDelay()
    {
        using var solver = Solver();
        var water = new WaterSimulation(solver, Parameters, DamBreak());
        var counts = new List<int>();
        for (var step = 0; step < 12; step++)
        {
            Run(water);
            counts.Add(WaterSubstepPlanner.Plan(water.Published!, Parameters));
        }

        Assert.True(counts.Distinct().Count() > 3, string.Join(", ", counts));
    }

    [Fact]
    public void Export_InTheMiddleOfAStep_IsRejected()
    {
        using var solver = Solver();
        var water = new WaterSimulation(solver, Parameters, DamBreak());
        water.BeginStep(new WaterStepInput());

        Assert.Throws<InvalidOperationException>(() => water.Export());
    }

    [Fact]
    public void RejectedStep_DoesNotConsumeASummary()
    {
        var solver = new ScriptedSolver();
        var water = new WaterSimulation(
            solver, Parameters, WaterSnapshot.Initial(new WaterState(Shape), ScriptedSolver.SummaryOf(-1), 1));
        Run(water);
        solver.RejectNextStep = true;

        Assert.Throws<NotSupportedException>(() => water.BeginStep(new WaterStepInput()));
        Run(water);

        Assert.Equal(0, water.Published!.Step);
        Assert.Equal([0L, 1L], solver.Steps);
    }

    // With R = 1 the next step needs the summary of the one under way, which the twin cannot give yet.
    [Fact]
    public void StepBegunInTheMiddleOfAnother_LeavesTheSimulationAbleToContinue()
    {
        using var solver = Solver();
        using var reference = Solver();
        var water = new WaterSimulation(solver, Parameters, DamBreak(delay: 1));
        var expected = new WaterSimulation(reference, Parameters, DamBreak(delay: 1));
        water.BeginStep(new WaterStepInput());

        Assert.Throws<InvalidOperationException>(() => water.BeginStep(new WaterStepInput()));
        water.Advance(int.MaxValue);
        Run(water);

        Run(expected);
        Run(expected);
        AssertSame(expected.Export(), water.Export());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void DelayBelowOneStep_IsRejected(int delay)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => WaterSnapshot.Initial(new WaterState(Shape), ScriptedSolver.SummaryOf(-1), delay));
    }

    private static CpuWaterSolver Solver() =>
        new(Shape, WaterTestValley.Bed(Shape, (_, _) => 0), Parameters, WaterTestValley.Runner);

    // Two metres of water held on one end of a flat floor, and the summary that describes it.
    private static WaterSnapshot DamBreak(int delay = Delay)
    {
        var state = new WaterState(Shape);
        for (var i = 0; i < Shape.CellCount; i++)
        {
            if (Shape.CellAt(new CellIndex(i)).X < 8)
            {
                state.SetWater(new CellIndex(i), 2 * WaterTestValley.UnitsPerMetre);
            }
        }

        var summary = ScriptedSolver.SummaryOf(-1, depth: 20_000);

        return WaterSnapshot.Initial(state, summary, delay);
    }

    private static void Run(WaterSimulation water)
    {
        water.BeginStep(new WaterStepInput());
        while (water.Advance(50) > 0)
        {
        }
    }

    private static void AssertSame(WaterSnapshot expected, WaterSnapshot actual)
    {
        Assert.Equal(expected.NextStep, actual.NextStep);
        for (var i = 0; i < Shape.CellCount; i++)
        {
            Assert.Equal(expected.State.WaterAt(new CellIndex(i)), actual.State.WaterAt(new CellIndex(i)));
        }

        for (var i = 0; i < Shape.FaceCount; i++)
        {
            var face = new FaceIndex(i);
            Assert.Equal(expected.State.FlowAt(face), actual.State.FlowAt(face));
            Assert.Equal(expected.State.RemainderAt(face), actual.State.RemainderAt(face));
        }

        Assert.Equal(expected.PendingSummaries.Count, actual.PendingSummaries.Count);
        foreach (var (first, second) in expected.PendingSummaries.Zip(actual.PendingSummaries))
        {
            Assert.Equal(first.Step, second.Step);
            for (var chunk = 0; chunk < first.ChunkCount; chunk++)
            {
                Assert.Equal(first.At(new TerrainChunk(chunk)), second.At(new TerrainChunk(chunk)));
            }
        }
    }

    // Runs nothing: each step ends at once with a summary whose depth names the step.
    private sealed class ScriptedSolver : IWaterSolver
    {
        private readonly Dictionary<long, WaterChunkSummary> _ready = [];

        public bool Late { get; init; }

        public bool RejectNextStep { get; set; }

        public List<long> Steps { get; } = [];

        public List<int> Substeps { get; } = [];

        public List<long> Waited { get; } = [];

        public static WaterChunkSummary SummaryOf(long step, int? depth = null) =>
            new(step, [new ChunkWater(depth ?? (int)((step + 1) * 1_000), 1, 1, new Elevation(0))]);

        public void Load(WaterState state)
        {
        }

        public void BeginStep(long worldStep, WaterStepInput input, int substeps)
        {
            if (RejectNextStep)
            {
                RejectNextStep = false;
                throw new NotSupportedException();
            }

            Steps.Add(worldStep);
            Substeps.Add(substeps);
            _ready[worldStep] = SummaryOf(worldStep);
        }

        public int Advance(int maxSubsteps) => 0;

        public bool TryTakeSummary(long worldStep, out WaterChunkSummary summary)
        {
            summary = null!;

            return !Late && _ready.Remove(worldStep, out summary!);
        }

        public WaterChunkSummary WaitSummary(long worldStep)
        {
            Waited.Add(worldStep);
            _ready.Remove(worldStep, out var summary);

            return summary!;
        }

        public void RequestSheet(long worldStep) => throw new NotSupportedException();

        public bool TryTakeSheet(out WaterSheet sheet) => throw new NotSupportedException();

        public WaterSheet WaitSheet(long worldStep) => throw new NotSupportedException();

        public WaterState ExportState() => new(Shape);

        public void Dispose()
        {
        }
    }

    // The twin behind a read-back that never arrives in time.
    private sealed class LateSolver(IWaterSolver inner) : IWaterSolver
    {
        public int Waits { get; private set; }

        public void Load(WaterState state) => inner.Load(state);

        public void BeginStep(long worldStep, WaterStepInput input, int substeps) =>
            inner.BeginStep(worldStep, input, substeps);

        public int Advance(int maxSubsteps) => inner.Advance(maxSubsteps);

        public bool TryTakeSummary(long worldStep, out WaterChunkSummary summary)
        {
            summary = null!;

            return false;
        }

        public WaterChunkSummary WaitSummary(long worldStep)
        {
            Waits++;

            return inner.WaitSummary(worldStep);
        }

        public void RequestSheet(long worldStep) => inner.RequestSheet(worldStep);

        public bool TryTakeSheet(out WaterSheet sheet) => inner.TryTakeSheet(out sheet);

        public WaterSheet WaitSheet(long worldStep) => inner.WaitSheet(worldStep);

        public WaterState ExportState() => inner.ExportState();

        public void Dispose()
        {
        }
    }
}
