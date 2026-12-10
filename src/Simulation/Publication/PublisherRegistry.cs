using System;
using TheGrass.Simulation.Loop;

namespace TheGrass.Simulation.Publication;

/// <summary>Phase 7 of a step: calls every state publisher in ordinal order of its id.</summary>
public sealed class PublisherRegistry : IStepPublisher
{
    /// <summary>
    /// The sealed publication of the last step. There is a single buffer, which the next step writes again.
    /// </summary>
    public StepPublication Latest => throw new NotImplementedException();

    /// <summary>
    /// Throws <see cref="InvalidOperationException"/> if a publisher with the same id is already registered.
    /// </summary>
    public void Register(IStatePublisher publisher) => throw new NotImplementedException();

    public void Publish(in StepContext context) => throw new NotImplementedException();
}
