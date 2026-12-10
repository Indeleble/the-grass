using System.Collections.Generic;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.Loop;

/// <summary>Delivers the day close to the external subscribers, in phase 4.</summary>
public sealed class SubscriberPhase : IStepProcess
{
    public SubscriberPhase(
        CommandQueue commands,
        CommandTypeRegistry types,
        IEnumerable<IStepSubscriber> subscribers,
        ISubscriberErrorSink errors)
    {
    }

    public ProcessDescriptor Descriptor { get; } =
        new("loop.subscribers", StepPhase.Subscribers, Cadence.EveryStep, [], []);

    public void Run(in StepContext context)
    {
        // Skeleton: delivers nothing yet.
    }
}
