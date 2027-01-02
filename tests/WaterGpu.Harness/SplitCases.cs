using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.WaterGpu.Harness;

/// <summary>
/// The substeps of a step spread over frames (hydrology 046b). Each case runs on a worker, which pumps as the main
/// thread of a game does; whoever waits as the simulation thread would does it on a thread of its own. The cost of a
/// substep is injected, so that which substeps a frame runs does not depend on the GPU.
/// </summary>
internal static class SplitCases
{
    private const int Steps = 32;
    private const int StepsOfTheGame = 200;
    private const int ReadDelaySteps = 4;
    private const int SheetEvery = 4;
    private const int EditStep = 10;
    private const int EditedX = 8;
    private const int EditedZ = 12;
    private const int MillisecondsToEnd = 60_000;

    // Long enough for a wait that does not block to have returned.
    private const int MillisecondsStillWaiting = 200;

    private static readonly int[] Irregular = [3, 1, 4, 1, 5, 9, 2, 6, 5, 3, 5];

    public static IReadOnlyDictionary<string, Func<string?>> Threaded { get; } = new Dictionary<string, Func<string?>>
    {
        ["split-equals-whole"] = EqualsWhole,
        ["split-hash"] = Hash,
        ["split-budget"] = Budget,
        ["split-order"] = Order,
        ["split-save"] = Save,
        ["split-failure"] = Failure,
        ["split-exit"] = Exit,
        ["measure-split"] = Measure,
    };

    // CA-HID046-1: one, seven and an irregular number of substeps a frame give, bit by bit, the state, the summaries
    // and the sheets of the steps run whole. The substeps of the steps are even and odd, and one substep a frame cuts
    // before and after every activation.
    private static string? EqualsWhole()
    {
        var valley = CoreValley.DamBreak();
        var whole = Run(valley, splits: false, _ => 0);
        foreach (var (name, budget) in new (string, Func<int, int>)[]
            { ("1", _ => 1), ("7", _ => 7), ("irregular", frame => Irregular[frame % Irregular.Length]) })
        {
            var split = Run(valley, splits: true, budget);
            var difference = split.Frames <= Steps ? $"{split.Frames} frames pumped: no step was split"
                : Difference(whole, split);
            if (difference is not null)
            {
                return $"{name} substeps a frame: {difference}";
            }
        }

        return null;
    }

    // CA-HID046-2: the loop of the simulation, with its lagged summaries, over a solver whose steps are all split
    // and over one that splits none: the same state and pending summaries at steps 1, R, R + 1 and 200.
    private static string? Hash()
    {
        var valley = CoreValley.DamBreak();
        var whole = Play(valley, budgetSubsteps: int.MaxValue);
        var split = Play(valley, budgetSubsteps: 5);
        if (split.Frames <= StepsOfTheGame)
        {
            return $"{split.Frames} frames pumped: no step was split";
        }

        for (var i = 0; i < whole.Saves.Count; i++)
        {
            var (a, b) = (whole.Saves[i], split.Saves[i]);
            var difference = HarnessCases.Difference(a.State, b.State, $"at step {a.NextStep}")
                ?? a.PendingSummaries.Zip(b.PendingSummaries, Difference).FirstOrDefault(found => found is not null);
            if (difference is not null)
            {
                return difference;
            }
        }

        return null;
    }

    // CA-HID046-3, without the GPU: max(1, floor(B / c)) substeps a frame or those left, and several short steps in
    // one frame without passing B.
    private static string? Budget()
    {
        var thread = new GpuRenderThread();

        return Frames([10], 2.8, 1, [2, 2, 2, 2, 2, 0])
            ?? Frames([3], 2.8, 5, [1, 1, 1, 0])
            ?? Frames([1, 1, 1, 1, 1], 3, 1, [3, 2, 0])
            ?? Frames([2, 5], 3, 1, [3, 3, 1, 0])
            ?? Frames([4], 2, double.PositiveInfinity, [1, 1, 1, 1, 0]);

        string? Frames(int[] steps, double budget, double cost, int[] expected)
        {
            var solver = new RenderThreadWaterSolver(thread, new FakeSolver(), splitsSteps: true);
            Queue(solver, steps);
            var ran = expected.Select(_ => GpuWaterPort.PumpFrame(solver, budget, cost)).ToArray();

            return ran.SequenceEqual(expected) ? null
                : $"steps of {string.Join(',', steps)} at {cost} ms with {budget} ms ran {string.Join(',', ran)}";
        }
    }

    // CA-HID046-4: no step begins before the last substep of the one before; a wait for a step half way ends with
    // what it gives run whole.
    private static string? Order()
    {
        var fake = new FakeSolver();
        var solver = new RenderThreadWaterSolver(new GpuRenderThread(), fake, splitsSteps: true);
        Queue(solver, [3, 2, 1]);
        while (GpuWaterPort.PumpFrame(solver, 2, 1) > 0)
        {
        }

        const string Expected = "begin 1, run 2, run 1, begin 2, run 1, run 1, begin 3, run 1";
        var log = string.Join(", ", fake.Log);
        if (log != Expected)
        {
            return $"the solver was asked '{log}'";
        }

        var valley = CoreValley.DamBreak();
        using var whole = new Game(valley, splits: false);
        using var split = new Game(valley, splits: true);
        foreach (var game in (Game[])[whole, split])
        {
            game.Queue(1, 2, 3);
        }

        split.Port.Pump(1);
        split.Solver.RequestSheet(3);
        whole.Solver.RequestSheet(3);
        var waiting = Task.Run(() => (split.Solver.WaitSummary(2), split.Solver.WaitSheet(3)));
        if (waiting.Wait(MillisecondsStillWaiting))
        {
            return "a wait for a step still queued did not wait";
        }

        return !split.PumpUntil(waiting) ? "the waits never ended"
            : Difference(whole.Solver.WaitSummary(2), waiting.Result.Item1)
                ?? (whole.Solver.WaitSheet(3).Water.Span.SequenceEqual(waiting.Result.Item2.Water.Span)
                    ? null : "the sheet differs");
    }

    // CA-HID046-5: saving with a step half way and others queued waits for all of them; loading drops them, and no
    // old substep touches what was loaded.
    private static string? Save()
    {
        var valley = CoreValley.DamBreak();
        using var whole = new Game(valley, splits: false);
        using var split = new Game(valley, splits: true);
        whole.Queue(1, 2, 3);
        split.Queue(1, 2, 3);
        split.Port.Pump(1);
        var saving = Task.Run(split.Solver.ExportState);
        if (saving.Wait(MillisecondsStillWaiting))
        {
            return "the save did not wait for the queue";
        }

        if (!split.PumpUntil(saving))
        {
            return "the save never ended";
        }

        var difference = HarnessCases.Difference(whole.Solver.ExportState(), saving.Result, "saved");
        if (difference is not null)
        {
            return difference;
        }

        // On the render thread, the main one of a game, there is nobody else to pump: it drains the queue itself.
        whole.Queue(4, 5);
        split.Queue(4, 5);
        split.Port.Pump(1);
        var drained = split.Thread.Run(split.Solver.ExportState);
        difference = HarnessCases.Difference(whole.Solver.ExportState(), drained, "saved on the render thread");
        if (difference is not null)
        {
            return difference;
        }

        split.Queue(6, 7);
        split.Port.Pump(1);
        split.Solver.Load(valley.Start);
        var ran = split.Port.Pump(int.MaxValue);

        return ran != 0 ? $"{ran} old substeps ran after the load"
            : HarnessCases.Difference(valley.Start, split.Solver.ExportState(), "loaded with work queued")
                ?? AllOf(
                    RejectedLoad(valley, new WaterState(new GridShape(8, 8, 8)), "another grid"),
                    RejectedLoad(valley, TooDeepForTheEdit(valley), "too much water for the edited bed"),
                    LoadKeepsTheQueuedEdits(valley), LoadKeepsTheEditsAfterAFailure(valley), RejectedInput(valley));
    }

    private static string? AllOf(params string?[] outcomes) =>
        outcomes.All(outcome => outcome is null) ? null : string.Join("; ", outcomes.OfType<string>());

    // A rejected load changes nothing: neither the step half way nor the ones queued.
    private static string? RejectedLoad(CoreValley valley, WaterState state, string what)
    {
        using var whole = new Game(valley, splits: false);
        using var split = new Game(valley, splits: true);
        whole.Queue(1, EditStep);
        split.Queue(1, EditStep);
        split.Port.Pump(1);
        if (!Throws<ArgumentException>(() => split.Solver.Load(state)))
        {
            return $"a load of {what} was not rejected";
        }

        var saving = Task.Run(split.Solver.ExportState);

        return !split.PumpUntil(saving) ? "the save after a rejected load never ended"
            : HarnessCases.Difference(whole.Solver.ExportState(), saving.Result, $"after rejecting {what}");
    }

    // It fits the bed without the edit of the step queued: a load is checked against the bed it will have.
    private static WaterState TooDeepForTheEdit(CoreValley valley)
    {
        var state = new WaterState(valley.Shape);
        state.SetWater(EditedCell(valley), int.MaxValue - 600_000);

        return state;
    }

    // TD-489: the terrain keeps the edits of the steps dropped, so the bed does too; the ditch is hung from it.
    private static string? LoadKeepsTheQueuedEdits(CoreValley valley)
    {
        using var whole = new Game(valley, splits: false);
        using var split = new Game(valley, splits: true);
        foreach (var game in (Game[])[whole, split])
        {
            game.Queue(1, EditStep);
            game.Port.Pump(1);
            game.Solver.Load(valley.Start);
        }

        return AfterTheLoad(valley, whole.Solver, split.Solver, () => split.Port.Pump(int.MaxValue), "queued edits");
    }

    // The same when the step before the edit fails: the queue it drops keeps its edits for the load.
    private static string? LoadKeepsTheEditsAfterAFailure(CoreValley valley)
    {
        using var whole = new Game(valley, splits: false);
        whole.Queue(1, EditStep);
        whole.Solver.Load(valley.Start);

        var fails = true;
        var thread = new GpuRenderThread();
        var gpu = thread.Run(() => new GpuWaterSolver(valley.Shape, valley.Bed, valley.Parameters)
        {
            AfterSources = () =>
            {
                if (fails)
                {
                    throw new InvalidOperationException("The sources failed.");
                }
            },
        });
        using var solver = new RenderThreadWaterSolver(thread, gpu, splitsSteps: true);
        solver.Load(valley.Start);
        solver.BeginStep(1, InputOf(valley, 1), 2);
        solver.BeginStep(EditStep, InputOf(valley, EditStep), 2);
        Pump();
        if (!Throws<InvalidOperationException>(() => solver.ExportState()))
        {
            return "the failing step did not fail";
        }

        fails = false;
        solver.Load(valley.Start);

        return AfterTheLoad(valley, whole.Solver, solver, Pump, "edits queued behind a failure");

        void Pump() => thread.Run(() => GpuWaterPort.PumpFrame(solver, int.MaxValue, 1));
    }

    private static string? AfterTheLoad(
        CoreValley valley, IWaterSolver whole, IWaterSolver split, Action pump, string what)
    {
        const long Next = EditStep + 1;
        var substeps = valley.SubstepsAfter(valley.Start);
        var ditch = ChannelWaterMaps.East(valley, EditedX, EditedZ);
        var input = InputOf(valley, Next) with
        {
            Deposits = [new WaterDeposit(EditedCell(valley), 50_000)],
            ChannelEdits = [new ChannelEdit(ditch, new ChannelFace(50, 3_000, 200, 1_000, false))],
        };
        whole.BeginStep(Next, input, substeps);
        whole.Advance(int.MaxValue);
        split.BeginStep(Next, input, substeps);
        pump();

        return HarnessCases.Difference(whole.ExportState(), split.ExportState(), $"a load with {what}");
    }

    // What a load keeps has to fit the GPU: an input it cannot take is refused at once and never queued.
    private static string? RejectedInput(CoreValley valley)
    {
        using var split = new Game(valley, splits: true);
        var beyond = new CellIndex(valley.Shape.CellCount);
        foreach (var input in new WaterStepInput[]
            {
                new() { ElevationEdits = [new BedElevationEdit(beyond, new Elevation(0))] },
                new() { ElevationEdits = [new BedElevationEdit(EditedCell(valley), new Elevation(int.MaxValue))] },
            })
        {
            if (!Throws<ArgumentOutOfRangeException>(() => split.Solver.BeginStep(1, input, 2)))
            {
                return "an input the GPU cannot take was queued";
            }
        }

        return split.Port.Pump(1) == 0 ? null : "a rejected input ran";
    }

    // CA-HID046-6: a substep that fails in the pump reaches whoever waits and every call after it, until a load.
    private static string? Failure()
    {
        var fake = new FakeSolver { FailingStep = 2 };
        var solver = new RenderThreadWaterSolver(new GpuRenderThread(), fake, splitsSteps: true);
        Queue(solver, [2, 2, 2]);
        var waiting = Task.Run(() => solver.WaitSummary(3));
        if (waiting.Wait(MillisecondsStillWaiting))
        {
            return "the wait did not wait";
        }

        while (GpuWaterPort.PumpFrame(solver, 1, 1) > 0)
        {
        }

        if (!Ends(waiting) || waiting.Exception?.GetBaseException() is not InvalidOperationException)
        {
            return "whoever waited did not get the failure";
        }

        if (!Throws<InvalidOperationException>(() => solver.BeginStep(4, new WaterStepInput(), 1))
            || !Throws<InvalidOperationException>(() => solver.ExportState()) || solver.HasWork)
        {
            return "the solver went on after the failure";
        }

        fake.FailingStep = 0;
        solver.Load(new WaterState(new GridShape(8, 8, 8)));
        Queue(solver, [1]);

        return GpuWaterPort.PumpFrame(solver, 1, 1) == 1 ? null : "a load did not bring the solver back";
    }

    // CA-HID046-6: closing with work queued ends the waits, and nothing more is queued or owed.
    private static string? Exit()
    {
        var thread = new GpuRenderThread();
        var solver = new RenderThreadWaterSolver(thread, new FakeSolver(), splitsSteps: true);
        Queue(solver, [2, 2]);
        var waiting = Task.Run(() => solver.WaitSummary(2));
        if (waiting.Wait(MillisecondsStillWaiting))
        {
            return "the wait did not wait";
        }

        thread.Close();

        return !Ends(waiting) ? "the wait went on after closing"
            : waiting.Exception?.GetBaseException() is not OperationCanceledException ? "the wait was not cancelled"
            : !Throws<OperationCanceledException>(() => solver.BeginStep(3, new WaterStepInput(), 1))
                ? "a step was queued after closing"
            : thread.Owed != 0 ? $"{thread.Owed} calls owed"
            : null;
    }

    // A step of the reservoir of 30 m at 4 km (TD-490) pumped with the budget of data/ and the cost the GPU measures:
    // the substeps each frame runs, its GPU time and how long the frame takes.
    private static string? Measure()
    {
        const double BudgetMs = 2.8;
        const int MostFrames = 1_500;
        var shape = new GridShape(ReadbackCases.MapSideCells, ReadbackCases.MapSideCells, ReadbackCases.MapChunkSide);
        var (bed, start) = ReadbackCases.Reservoir(shape);
        var thread = new GpuRenderThread();
        using var port = new GpuWaterPort(thread, splitsSteps: true);
        using var solver = port.Into(new SessionPorts()).WaterSolver(shape, bed, CoreValley.TwinParameters);
        solver.Load(start);
        var substeps = new CoreValley(shape, bed, start, CoreValley.TwinParameters).SubstepsAfter(start);
        solver.BeginStep(1, new WaterStepInput(), substeps);

        var (ran, frameMs, gpuMs) = (new List<int>(), new List<double>(), new List<double>());
        var marks = new PumpMarks(gpuMs);
        var clock = Stopwatch.StartNew();
        var left = substeps;
        while (left > 0 && ran.Count < MostFrames)
        {
            var before = clock.Elapsed.TotalMilliseconds;
            var done = thread.Run(() =>
            {
                marks.Collect();

                return port.Pump(BudgetMs);
            });
            frameMs.Add(clock.Elapsed.TotalMilliseconds - before);
            ran.Add(done);
            left -= done;
        }

        GD.Print(string.Create(CultureInfo.InvariantCulture,
            $"measure: reservoir of 30 m, 4 km, {substeps} substeps a step, {substeps - left} run in {ran.Count} "
            + $"frames and {clock.Elapsed.TotalSeconds:F1} s; substeps a frame {Describe([.. ran.Select(n => (double)n)])}; "
            + $"ms of GPU of the pump {Describe(gpuMs)}; ms of frame {Describe(frameMs)}"));

        return gpuMs.Count == 0 ? "no time of the GPU was captured" : null;

        static string Describe(List<double> values)
        {
            var sorted = values.Order().ToArray();

            return sorted.Length == 0 ? "none" : string.Create(CultureInfo.InvariantCulture,
                $"median {sorted[(sorted.Length - 1) / 2]:F2}, p99 {sorted[(sorted.Length - 1) * 99 / 100]:F2}, "
                + $"max {sorted[^1]:F2}");
        }
    }

    private static void Queue(RenderThreadWaterSolver solver, int[] substeps)
    {
        for (var step = 1; step <= substeps.Length; step++)
        {
            solver.BeginStep(step, new WaterStepInput(), substeps[step - 1]);
            solver.Advance(int.MaxValue);
        }
    }

    private static CellIndex EditedCell(CoreValley valley) => valley.Cell(EditedX, EditedZ);

    private static bool Ends(Task task) => ((IAsyncResult)task).AsyncWaitHandle.WaitOne(MillisecondsToEnd);

    private static bool Throws<T>(Action call)
        where T : Exception
    {
        try
        {
            call();
        }
        catch (T)
        {
            return true;
        }

        return false;
    }

    // River, rain, a withdrawal, outlets and, once, an edit of the bed.
    private static WaterStepInput InputOf(CoreValley valley, long step) => new()
    {
        RiverInflows = [new WaterDeposit(valley.Cell(3, 1), 4_000), new WaterDeposit(valley.Cell(20, 1), 2_500)],
        Rain = step % 5 == 0 ? [new RegionalRain(0, 40)] : [],
        Withdrawals = [new WaterWithdrawal(valley.Cell(4, 2), 0, step, 900)],
        ElevationEdits = step == EditStep ? [new BedElevationEdit(EditedCell(valley), new Elevation(200_000))] : [],
        Outlets = CoreValley.EastColumn(valley.Shape),
    };

    /// <summary>The GPU time the marks of the pump take, frame by frame; on the render thread.</summary>
    private sealed class PumpMarks(List<double> milliseconds)
    {
        private const double NanosecondsPerMillisecond = 1_000_000;

        private ulong _seen;

        public void Collect()
        {
            var device = RenderingServer.GetRenderingDevice();
            if (device.GetCapturedTimestampsFrame() == _seen)
            {
                return;
            }

            _seen = device.GetCapturedTimestampsFrame();
            var begun = 0UL;
            for (uint i = 0; i < device.GetCapturedTimestampsCount(); i++)
            {
                var name = device.GetCapturedTimestampName(i);
                if (name.EndsWith("pump.begin", StringComparison.Ordinal))
                {
                    begun = device.GetCapturedTimestampGpuTime(i);
                }
                else if (name.Contains("pump.end", StringComparison.Ordinal))
                {
                    milliseconds.Add((device.GetCapturedTimestampGpuTime(i) - begun) / NanosecondsPerMillisecond);
                }
            }
        }
    }

    private sealed record Outcome(
        WaterState State, List<WaterChunkSummary> Summaries, List<WaterSheet> Sheets, int Frames);

    private static Outcome Run(CoreValley valley, bool splits, Func<int, int> budget)
    {
        using var game = new Game(valley, splits);
        var summaries = new List<WaterChunkSummary>();
        var sheets = new List<WaterSheet>();
        var frames = 0;
        for (var step = 1; step <= Steps; step++)
        {
            if (step % SheetEvery == 0)
            {
                game.Solver.RequestSheet(step);
            }

            game.Queue(step);
            while (splits && game.Port.Pump(budget(frames)) > 0)
            {
                frames++;
            }

            summaries.Add(game.Solver.WaitSummary(step));
            if (step % SheetEvery == 0)
            {
                sheets.Add(game.Solver.WaitSheet(step));
            }
        }

        return new Outcome(game.Solver.ExportState(), summaries, sheets, frames);
    }

    private static (List<WaterSnapshot> Saves, int Frames) Play(CoreValley valley, int budgetSubsteps)
    {
        using var game = new Game(valley, splits: true);
        var simulation = new WaterSimulation(
            game.Solver, valley.Parameters,
            WaterSnapshot.Initial(valley.Start, valley.StartSummary(), ReadDelaySteps));
        var playing = Task.Run(() =>
        {
            var saves = new List<WaterSnapshot>();
            for (var step = 0; step < StepsOfTheGame; step++)
            {
                simulation.BeginStep(InputOf(valley, step) with { Withdrawals = [] });
                simulation.Advance(int.MaxValue);
                if (step + 1 is 1 or ReadDelaySteps or ReadDelaySteps + 1 or StepsOfTheGame)
                {
                    saves.Add(simulation.Export());
                }
            }

            return saves;
        });
        var frames = 0;
        while (!Ends(playing, 0))
        {
            frames += game.Port.Pump(budgetSubsteps) > 0 ? 1 : 0;
        }

        return (playing.Result, frames);
    }

    private static bool Ends(Task task, int milliseconds) =>
        ((IAsyncResult)task).AsyncWaitHandle.WaitOne(milliseconds);

    private static string? Difference(Outcome whole, Outcome split) =>
        HarnessCases.Difference(whole.State, split.State, "the state")
        ?? whole.Summaries.Zip(split.Summaries, Difference).FirstOrDefault(found => found is not null)
        ?? (whole.Sheets.Zip(split.Sheets).All(pair => pair.First.Water.Span.SequenceEqual(pair.Second.Water.Span))
            ? null : "a sheet differs");

    private static string? Difference(WaterChunkSummary whole, WaterChunkSummary split)
    {
        var chunk = Enumerable.Range(0, whole.ChunkCount)
            .FirstOrDefault(i => whole.At(new TerrainChunk(i)) != split.At(new TerrainChunk(i)), -1);

        return chunk >= 0 ? $"the summary of step {whole.Step} differs in chunk {chunk}"
            : !whole.ServedWithdrawals.SequenceEqual(split.ServedWithdrawals)
                ? $"step {whole.Step} served other withdrawals"
            : null;
    }

    /// <summary>A GPU water as a game holds it, loaded, whose substeps cost a millisecond each.</summary>
    private sealed class Game : IDisposable
    {
        private readonly CoreValley _valley;

        public Game(CoreValley valley, bool splits)
        {
            _valley = valley;
            Port = new GpuWaterPort(Thread, splits) { SubstepCostMs = 1 };
            Solver = Port.Into(new SessionPorts()).WaterSolver(valley.Shape, valley.Bed, valley.Parameters);
            Solver.Load(valley.Start);
        }

        public GpuRenderThread Thread { get; } = new();

        public GpuWaterPort Port { get; }

        public IWaterSolver Solver { get; }

        // Even and odd numbers of substeps.
        public void Queue(params long[] steps)
        {
            foreach (var step in steps)
            {
                Solver.BeginStep(step, InputOf(_valley, step), _valley.SubstepsAfter(_valley.Start) + (int)(step % 2));
                Solver.Advance(int.MaxValue);
            }
        }

        /// <returns>False if the task has not ended after far more frames than the steps need.</returns>
        public bool PumpUntil(Task task)
        {
            for (var frame = 0; frame < 10_000 && !task.IsCompleted; frame++)
            {
                Port.Pump(7);
            }

            return SplitCases.Ends(task, MillisecondsToEnd);
        }

        public void Dispose() => Port.Dispose();
    }

    /// <summary>A solver without a GPU, which notes what the pump asks of it.</summary>
    private sealed class FakeSolver : ISplitWaterSolver
    {
        private long _step;
        private int _pending;

        public List<string> Log { get; } = [];

        public long FailingStep { get; set; }

        public void Load(WaterState state) => _pending = 0;

        public void LoadDropping(WaterState state, IReadOnlyList<BedElevationEdit> edits) => Load(state);

        public void ThrowIfRejected(WaterStepInput input)
        {
        }

        public void BeginStep(long worldStep, WaterStepInput input, int substeps)
        {
            (_step, _pending) = (worldStep, substeps);
            Log.Add($"begin {worldStep}");
        }

        public int Advance(int maxSubsteps)
        {
            if (_step == FailingStep)
            {
                throw new InvalidOperationException("A substep of the fake failed.");
            }

            var run = Math.Min(maxSubsteps, _pending);
            _pending -= run;
            Log.Add($"run {run}");

            return _pending;
        }

        public bool TryTakeSummary(long worldStep, out WaterChunkSummary summary)
        {
            summary = new WaterChunkSummary(worldStep, []);

            return true;
        }

        public WaterChunkSummary WaitSummary(long worldStep) => new(worldStep, []);

        public void RequestSheet(long worldStep)
        {
        }

        public bool TryTakeSheet(out WaterSheet sheet)
        {
            sheet = null!;

            return false;
        }

        public WaterSheet WaitSheet(long worldStep) => new(worldStep, default);

        public WaterState ExportState() => new(new GridShape(8, 8, 8));

        public void Dispose()
        {
        }
    }
}
