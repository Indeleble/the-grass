using System;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Loop;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>The validation mode (terraforming, rules 2 and 3): without settlers, every confirmed segment is
/// applied in the next step.</summary>
public sealed class ValidationModeExecutor(WorkOrders orders, ICommandSink commands, byte substrate, bool hasSoil)
    : IStepProcess
{
    public ProcessDescriptor Descriptor { get; } =
        new("terraforming.validation_executor", StepPhase.Commands, Cadence.EveryStep, [], []);

    public void Run(in StepContext context) =>
        throw new NotImplementedException($"{orders}{commands}{substrate}{hasSoil}");
}
