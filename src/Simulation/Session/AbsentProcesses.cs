using System;
using TheGrass.Simulation.Loop;

namespace TheGrass.Simulation.Session;

public sealed class AbsentAttributesDaily : IStepProcess
{
    public ProcessDescriptor Descriptor => throw new NotImplementedException();

    public void Run(in StepContext context) => throw new NotImplementedException();
}

public sealed class AbsentWorkAssign : IStepProcess
{
    public ProcessDescriptor Descriptor => throw new NotImplementedException();

    public void Run(in StepContext context) => throw new NotImplementedException();
}
