using System;
using System.Collections.Generic;
using System.Linq;

namespace TheGrass.Simulation.Loop;

/// <summary>
/// Phase 3 (ADR-0002 D5): the daily steps of the closing step, and the deferred ones some steps later.
/// A system hooks a daily step into it by giving <see cref="SimulationStep"/> a process of that phase.
/// </summary>
internal sealed class DailyScheduler
{
    private readonly IStepProcess[] _atClose;
    private readonly IStepProcess[] _deferred;
    private readonly DeferredDayState? _state;

    /// <summary>
    /// <paramref name="processes"/> are those of phase 3, already in order. Throws
    /// <see cref="ArgumentException"/> if one is deferred and there is no state to hold its day.
    /// </summary>
    public DailyScheduler(
        IReadOnlyList<(ProcessDescriptor Descriptor, IStepProcess Process)> processes, DeferredDayState? state)
    {
        _atClose = Of(processes, Cadence.DayClose);
        _deferred = Of(processes, Cadence.DeferredDayClose);
        _state = state;
        var unheld = processes.FirstOrDefault(entry => entry.Descriptor.Cadence == Cadence.DeferredDayClose);
        if (state is null && unheld.Descriptor is not null)
        {
            throw new ArgumentException(
                $"Process '{unheld.Descriptor.Id}' is deferred and the step has no deferred day state.",
                nameof(state));
        }
    }

    public void Run(in StepContext context)
    {
        if (context.ClosesDay)
        {
            RunAll(_atClose, in context);
            if (context.Announcement is { } closed)
            {
                _state?.Hold(in closed, context.Step);
            }
        }
        else if (_state is not null && _state.TryRelease(context.Step, out var pending))
        {
            // A copy: the close is not announced again to the other phases.
            var late = context with { Announcement = pending };
            RunAll(_deferred, in late);
        }
    }

    private static IStepProcess[] Of(
        IReadOnlyList<(ProcessDescriptor Descriptor, IStepProcess Process)> processes, Cadence cadence) =>
        processes.Where(entry => entry.Descriptor.Cadence == cadence).Select(entry => entry.Process).ToArray();

    private static void RunAll(IStepProcess[] processes, in StepContext context)
    {
        foreach (var process in processes)
        {
            process.Run(in context);
        }
    }
}
