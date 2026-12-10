namespace TheGrass.Simulation.Loop;

/// <summary>
/// One process of a system, run by <see cref="SimulationStep"/> (ADR-0002 D4). It writes only the state of its own
/// system: it is given the rest through read only interfaces, and asks for a change to it with a command.
/// </summary>
public interface IStepProcess
{
    /// <summary>Read once, when the step is built.</summary>
    ProcessDescriptor Descriptor { get; }

    void Run(in StepContext context);
}
