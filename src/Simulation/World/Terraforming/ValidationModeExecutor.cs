using System.Collections.Generic;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Loop;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>The validation mode (terraforming, rules 2 and 3): without settlers, every confirmed segment is
/// applied in the next step, by order and segment id.</summary>
public sealed class ValidationModeExecutor(WorkOrders orders, ICommandSink commands, byte substrate, bool hasSoil)
    : IStepProcess
{
    private readonly List<SegmentId> _segments = [];

    public ProcessDescriptor Descriptor { get; } =
        new("terraforming.validation_executor", StepPhase.Commands, Cadence.EveryStep, [], []);

    // What it sends applies in phase 1 of the next step, before it runs again, so nothing is sent twice.
    public void Run(in StepContext context)
    {
        _segments.Clear();
        orders.AppendInServiceOrder(_segments);
        foreach (var id in _segments)
        {
            orders.Segments.TryGet(id, out var segment);
            if (segment is
                {
                    State: SegmentState.Pending,
                    Task: SegmentTask.Cut or SegmentTask.Fill or SegmentTask.Wall or SegmentTask.Demolition
                        or SegmentTask.Emptying,
                })
            {
                commands.Emit(new ApplySegmentCommand(id, substrate, hasSoil));
            }
        }
    }
}
