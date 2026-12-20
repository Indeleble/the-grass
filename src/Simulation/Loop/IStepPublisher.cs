namespace TheGrass.Simulation.Loop;

/// <summary>
/// Phase 7 of a step, once phase 6 is over (ADR-0002 D2). It publishes what the step left and changes no state.
/// </summary>
public interface IStepPublisher
{
    void Publish(in StepContext context);

    /// <summary>
    /// Publishes the last step again between two steps, for a view that changed its interest in a pause. Returns false
    /// if there was nothing to publish; a publisher that cannot do it publishes nothing. It belongs to the simulation
    /// thread.
    /// </summary>
    bool PublishBetweenSteps() => false;
}
