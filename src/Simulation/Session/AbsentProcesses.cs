using TheGrass.Simulation.Loop;

namespace TheGrass.Simulation.Session;

// Neutral processes with the real id of a process of a system with no code yet, so that the order the others
// declare against it stays written (ADR-0029 D5). Registering the real one as well fails as declared twice.

/// <summary>Waits for attributes and skills.</summary>
public sealed class AbsentAttributesDaily : IStepProcess
{
    // Built when read, which is once, so that a neutral holds no field.
    public ProcessDescriptor Descriptor => new("attributes.daily", StepPhase.Daily, Cadence.DayClose, [], []);

    public void Run(in StepContext context)
    {
    }
}

/// <summary>Waits for work.</summary>
public sealed class AbsentWorkAssign : IStepProcess
{
    // Built when read, which is once, so that a neutral holds no field.
    public ProcessDescriptor Descriptor => new("work.assign", StepPhase.PerStep, Cadence.EveryStep, [], []);

    public void Run(in StepContext context)
    {
    }
}
