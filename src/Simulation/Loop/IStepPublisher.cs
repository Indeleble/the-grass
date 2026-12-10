namespace TheGrass.Simulation.Loop;

/// <summary>
/// Phase 7 of a step, once phase 6 is over (ADR-0002 D2). It publishes what the step left and changes no state.
/// </summary>
public interface IStepPublisher
{
    void Publish(in StepContext context);
}
