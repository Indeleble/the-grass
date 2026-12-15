using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Water;

namespace TheGrass.WaterGpu.Harness;

/// <summary>
/// The GPU water when the game quits (hydrology 045, TD-514): every call the engine owes to it, the asynchronous
/// reads and the work queued on the render thread, is made before the engine shuts .NET down. They run on the main
/// thread, which is the render thread, as the host releases the water.
/// </summary>
internal static class ExitCases
{
    private const int FramesToSettle = 30;
    private const int MillisecondsToQueue = 5_000;

    public static IReadOnlyDictionary<string, Func<string?>> All { get; } = new Dictionary<string, Func<string?>>
    {
        ["owed-on-exit"] = OwedOnExit,
        ["closed-queues-nothing"] = ClosedQueuesNothing,
    };

    // CA-HID045-1: with reads in flight and work queued from another thread, released as the host releases it, the
    // port owes calls; letting the frames go by settles every one of them.
    private static string? OwedOnExit()
    {
        var thread = new GpuRenderThread();
        var port = new GpuWaterPort(thread);
        var valley = CoreValley.DamBreak();
        var solver = port.Into(new SessionPorts()).WaterSolver(valley.Shape, valley.Bed, valley.Parameters);
        solver.Load(valley.Start);
        solver.RequestSheet(1);
        solver.BeginStep(1, new WaterStepInput(), valley.SubstepsAfter(valley.Start));
        solver.Advance(int.MaxValue);
        var reads = port.OwedCalls;
        var queued = Task.Run(() => thread.Run(() => 0));
        if (!SpinWaitFor(() => port.OwedCalls > reads))
        {
            return "the work of the other thread was never queued";
        }

        thread.Close();
        port.Dispose();
        var owed = port.OwedCalls;
        if (reads == 0 || owed <= reads)
        {
            return $"the port owed {reads} reads and {owed} calls in all: the case proves nothing";
        }

        var settled = port.SettleOwedCalls(FramesToSettle);
        var canceled = Ends(queued) && queued.Exception?.GetBaseException() is OperationCanceledException;

        return !settled || port.OwedCalls != 0
            ? $"{port.OwedCalls} calls still owed after {FramesToSettle} frames, {thread.Owed} on the render thread"
            : !canceled ? "the queued work did not end as canceled"
            : null;
    }

    // CA-HID045-2: once closed, a call from another thread is refused at once and leaves nothing queued.
    private static string? ClosedQueuesNothing()
    {
        var thread = new GpuRenderThread();
        thread.Close();
        var refused = Task.Run(() => thread.Run(() => 0));
        return !Ends(refused) ? "the call waited"
            : refused.Exception?.GetBaseException() is not OperationCanceledException ? "the call was not refused"
            : thread.Owed != 0 ? $"{thread.Owed} calls were queued on a closed render thread"
            : null;
    }

    private static bool Ends(Task task) => ((IAsyncResult)task).AsyncWaitHandle.WaitOne(MillisecondsToQueue);

    private static bool SpinWaitFor(Func<bool> condition) =>
        System.Threading.SpinWait.SpinUntil(condition, MillisecondsToQueue);
}
