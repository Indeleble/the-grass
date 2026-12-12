using System;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

public sealed record NeedsStepPorts(
    NeedsWear Wear, NeedService Service, ISettlerMovement Movement, ICommandSink Commands, INeedAlertSink Alerts);

public sealed class NeedsStepProcess(
    NeedsDefinition needs, SettlerTable settlers, Func<NeedsParts> parts, NeedsStepPorts ports) : IStepProcess
{
    public ProcessDescriptor Descriptor => throw new NotImplementedException();

    public void Run(in StepContext context) =>
        throw new NotImplementedException($"{needs} {settlers} {parts} {ports}");
}
