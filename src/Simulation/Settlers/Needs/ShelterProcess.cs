using System;
using System.Collections.Generic;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary><c>needs.shelter</c>: the daily close of needs.</summary>
/// <param name="parts">Read on every run: they are only built when a game starts or is loaded.</param>
/// <param name="dying">Those drawn to die by <c>lifecycle.daily</c> in this same step.</param>
public sealed class ShelterProcess(
    SettlerTable settlers, Func<NeedsParts> parts, Func<IReadOnlyList<SettlerId>> dying) : IStepProcess
{
    public ProcessDescriptor Descriptor => ShelterAssignment.Descriptor;

    public void Run(in StepContext context) =>
        throw new NotImplementedException($"{settlers} {parts} {dying}");
}
