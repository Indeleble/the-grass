using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.WaterGpu.Harness;

/// <summary>
/// A step that fails at its start, or is rejected on receipt (hydrology 054). The map is flat, with water on one
/// cell and an edit that raises the cell next to it, so that a bed kept or lost shows in the state.
/// </summary>
internal static class BeginFailureCases
{
    private const int Width = 32;
    private const int RaisedBed = 100_000;
    private const int Water = 100_000;
    private const int Substeps = 8;
    private const int FailingStep = 2;
    private const int OtherRegion = 1;

    private static readonly GridShape Shape = new(Width, Width, 16);
    private static readonly CellIndex Wet = new((10 * Width) + 10);
    private static readonly CellIndex Raised = new(Wet.Value + 1);
    private static readonly CellIndex Other = new(Wet.Value + 2);
    private static readonly CellIndex Beyond = new(Shape.CellCount);

    private static readonly Elevation[] Flat = Enumerable.Repeat(new Elevation(0), Shape.CellCount).ToArray();

    private static readonly BedElevationEdit Raise = new(Raised, new Elevation(RaisedBed));

    public static IReadOnlyDictionary<string, Func<string?>> All { get; } = new Dictionary<string, Func<string?>>
    {
        ["begin-failure-invalid"] = Invalid,
        ["begin-failure-load"] = LoadAfterFailure,
        ["rejected-keeps-the-bed"] = RejectedKeepsTheBed,
        ["begin-failure-keeps-edits"] = KeepsEdits,
        ["bed-upload-failure-keeps-edits"] = KeepsEditsNotUploaded,
        ["load-failure-invalid"] = FailedLoadIsInvalid,
    };

    // CA-H054-1: the step that failed is the one named, and nothing goes on without a load.
    private static string? Invalid()
    {
        var fails = false;
        using var gpu = NewGpu(Flat, () => ThrowIf(fails));
        gpu.Load(Start());
        Step(gpu, 1, new WaterStepInput());

        fails = true;
        if (Thrown(() => gpu.BeginStep(FailingStep, new WaterStepInput(), Substeps)) is not InjectedFailure)
        {
            return "the failing step did not throw the original exception";
        }

        fails = false;

        return AcceptedWhileInvalid(gpu, $"Step {FailingStep} ");
    }

    // CA-H054-2: a load leaves nothing of the failed step behind.
    private static string? LoadAfterFailure()
    {
        var input = new WaterStepInput { Withdrawals = [new(Wet, 1, 1, 70)], Deposits = [new(Other, 500)] };
        var fails = true;
        using var gpu = NewGpu(Flat, () => ThrowIf(fails));
        gpu.Load(Start());
        if (Thrown(() => gpu.BeginStep(1, input, Substeps)) is not InjectedFailure)
        {
            return "the failing step did not throw the original exception";
        }

        fails = false;
        gpu.Load(Start());
        Step(gpu, FailingStep, input);

        return HarnessCases.Difference(
            StateAfter(Flat, FailingStep, input), gpu.ExportState(), "a step after a failure and a load");
    }

    // CA-H054-3: a guard. A rejected input changes nothing, its valid edit included.
    private static string? RejectedKeepsTheBed()
    {
        var expected = StateAfter(Flat, 1, new WaterStepInput());
        if (HarnessCases.Difference(expected, StateAfter(Edited(), 1, new WaterStepInput()), "edit") is null)
        {
            return "the edit of the case does not show in the state: the case proves nothing";
        }

        foreach (var (name, input, rejection) in Rejected())
        {
            using var gpu = NewGpu(Flat);
            gpu.Load(Start());
            var thrown = Thrown(() => gpu.BeginStep(1, input, Substeps));
            if (thrown?.GetType() != rejection)
            {
                return $"{name}: {thrown?.GetType().Name ?? "nothing"} thrown, {rejection.Name} expected";
            }

            Step(gpu, 1, new WaterStepInput());
            var failure = HarnessCases.Difference(expected, gpu.ExportState(), $"after rejecting {name}");
            if (failure is not null)
            {
                return failure;
            }
        }

        return null;
    }

    // CA-H054-4 (TD-489): the bed follows the terrain, even if the step that edited it failed.
    private static string? KeepsEdits()
    {
        var fails = true;
        using var gpu = NewGpu(Flat, () => ThrowIf(fails));

        return LoadKeepsTheEdit(gpu, () => fails = false);
    }

    // TD-489 again, when what failed is the upload of the edit itself: the load has to send it.
    private static string? KeepsEditsNotUploaded()
    {
        var fails = false;
        using var gpu = NewGpu(Flat, beforeBedUpload: () => ThrowIf(fails));

        return LoadKeepsTheEdit(gpu, () => fails = false, () => fails = true);
    }

    // A load that fails half way leaves no state to go on from (TD-488).
    private static string? FailedLoadIsInvalid()
    {
        var fails = false;
        using var gpu = NewGpu(Flat, beforeBedUpload: () => ThrowIf(fails));
        gpu.Load(Start());

        fails = true;
        if (Thrown(() => gpu.Load(Start())) is not InjectedFailure)
        {
            return "the failing load did not throw the original exception";
        }

        fails = false;

        return AcceptedWhileInvalid(gpu, "load");
    }

    private static string? LoadKeepsTheEdit(GpuWaterSolver gpu, Action heal, Action? arm = null)
    {
        gpu.Load(Start());
        arm?.Invoke();
        if (Thrown(() => gpu.BeginStep(1, new WaterStepInput { ElevationEdits = [Raise] }, Substeps))
            is not InjectedFailure)
        {
            return "the failing step did not throw the original exception";
        }

        heal();
        gpu.Load(Start());

        // The render reads the bed before any step does.
        using var edited = NewGpu(Edited());
        if (!gpu.ReadBed().SequenceEqual(edited.ReadBed()))
        {
            return "the load left the bed of the GPU without the edit";
        }

        Step(gpu, FailingStep, new WaterStepInput());
        var actual = gpu.ExportState();

        return HarnessCases.Difference(StateAfter(Edited(), FailingStep, new WaterStepInput()), actual, "edited bed")
            ?? (HarnessCases.Difference(StateAfter(Flat, FailingStep, new WaterStepInput()), actual, "bed") is null
                ? "the state is that of the original bed: the case proves nothing"
                : null);
    }

    // The first call an invalid solver accepts, or does not explain with the cause and the way out.
    private static string? AcceptedWhileInvalid(GpuWaterSolver gpu, string cause)
    {
        var calls = new Dictionary<string, Action>
        {
            ["BeginStep"] = () => gpu.BeginStep(FailingStep + 1, new WaterStepInput(), Substeps),
            ["Advance"] = () => gpu.Advance(Substeps),
            ["WaitSummary"] = () => gpu.WaitSummary(1),
            ["ExportState"] = () => gpu.ExportState(),
        };
        foreach (var (name, call) in calls)
        {
            var thrown = Thrown(call);
            if (thrown is not InvalidOperationException
                || !thrown.Message.Contains(cause, StringComparison.OrdinalIgnoreCase)
                || !thrown.Message.Contains("Load a state", StringComparison.Ordinal))
            {
                return $"{name} after the failure: {thrown?.Message ?? "accepted"}";
            }
        }

        return null;
    }

    private static IEnumerable<(string Name, WaterStepInput Input, Type Rejection)> Rejected()
    {
        var unsupported = typeof(NotSupportedException);
        var outOfRange = typeof(ArgumentOutOfRangeException);
        var edit = new WaterStepInput { ElevationEdits = [Raise] };
        var channel = new ChannelFace(50, 3_000, 200, 1_000, false);

        yield return ("the rain of another region", edit with { Rain = [new(OtherRegion, 3)] }, unsupported);
        yield return ("a channel edit", edit with { ChannelEdits = [new(new FaceIndex(0), channel)] }, unsupported);
        yield return ("a soil substep", edit with { SoilSubstep = new SoilSubstepInput(1, 1) }, unsupported);
        yield return ("a soil addition", edit with { SoilAdditions = [new(Wet, 1)] }, unsupported);
        yield return ("a storm", edit with { Storm = new StormStep(1, 0, 1, IsFirstStep: true) }, unsupported);
        yield return ("percolation factors", edit with { PercolationFactorsQ16 = [1] }, unsupported);
        yield return (
            "a bed beyond 32 bits",
            new() { ElevationEdits = [Raise, new(Other, new Elevation(int.MaxValue))] },
            outOfRange);
        yield return (
            "an edit beyond the map",
            new() { ElevationEdits = [Raise, new(Beyond, new Elevation(0))] },
            outOfRange);
        yield return ("an outlet beyond the map", edit with { Outlets = [Beyond] }, outOfRange);
        yield return ("a withdrawal beyond the map", edit with { Withdrawals = [new(Beyond, 1, 1, 1)] }, outOfRange);
        yield return ("a deposit beyond the map", edit with { Deposits = [new(Beyond, 1)] }, outOfRange);
        yield return ("a transfer from beyond", edit with { Transfers = [new(Beyond, Wet, 1, 1, 1)] }, outOfRange);
        yield return ("a transfer to beyond", edit with { Transfers = [new(Wet, Beyond, 1, 1, 1)] }, outOfRange);
        yield return ("a river inflow beyond", edit with { RiverInflows = [new(Beyond, 1)] }, outOfRange);
    }

    private static Elevation[] Edited()
    {
        var bed = (Elevation[])Flat.Clone();
        bed[Raised.Value] = Raise.Bed;

        return bed;
    }

    private static WaterState Start()
    {
        var state = new WaterState(Shape);
        state.SetWater(Wet, Water);

        return state;
    }

    private static GpuWaterSolver NewGpu(
        Elevation[] bed, Action? afterSources = null, Action? beforeBedUpload = null) =>
        new(Shape, bed, HarnessCases.Parameters) { AfterSources = afterSources, BeforeBedUpload = beforeBedUpload };

    private static void Step(GpuWaterSolver gpu, long step, WaterStepInput input)
    {
        gpu.BeginStep(step, input, Substeps);
        gpu.Advance(Substeps);
    }

    // A solver that never failed: the state after one step from the start.
    private static WaterState StateAfter(Elevation[] bed, long step, WaterStepInput input)
    {
        using var gpu = NewGpu(bed);
        gpu.Load(Start());
        Step(gpu, step, input);

        return gpu.ExportState();
    }

    private static void ThrowIf(bool fails)
    {
        if (fails)
        {
            throw new InjectedFailure();
        }
    }

    // Whatever it throws is what the case looks at.
#pragma warning disable CA1031 // Do not catch general exception types
    private static Exception? Thrown(Action call)
    {
        try
        {
            call();
            return null;
        }
        catch (Exception failure)
        {
            return failure;
        }
    }
#pragma warning restore CA1031

    private sealed class InjectedFailure : Exception;
}
