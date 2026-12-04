using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Loop;

/// <summary>The single order of the processes of a game, built once at start-up (ADR-0002 D4).</summary>
public sealed class ProcessSchedule
{
    /// <summary>
    /// Orders the processes of each phase topologically, ties broken by ordinal comparison of the id.
    /// Throws <see cref="InvalidOperationException"/>, naming the processes, on an invalid set.
    /// </summary>
    public static ProcessSchedule Build(IEnumerable<ProcessDescriptor> descriptors) =>
        throw new NotImplementedException();

    /// <summary>The processes of <paramref name="phase"/>, in the order they run.</summary>
    public IReadOnlyList<ProcessDescriptor> InPhase(StepPhase phase) => throw new NotImplementedException();
}
