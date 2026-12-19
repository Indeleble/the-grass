using TheGrass.Simulation.Loop;

namespace TheGrass.Simulation.Roads;

/// <summary>
/// <c>roads.work</c>: takes every section being built as far as its terraforming order lets it (roads rule 6). It
/// keeps no state: the sections and the orders do. The validation mode of terraforming applies the orders in the
/// <see cref="StepPhase.Commands"/> phase, so by the time this runs in <see cref="StepPhase.PerStep"/> they are done.
/// </summary>
public sealed class RoadWorkProcess(RoadNetwork network, RoadWorkProgress progress) : IStepProcess
{
    public ProcessDescriptor Descriptor { get; } =
        new("roads.work", StepPhase.PerStep, Cadence.EveryStep, [], []);

    public void Run(in StepContext context)
    {
        // Ascending ids; the network is not changed in the loop, only the state of the section in turn.
        foreach (var id in network.SectionIds)
        {
            progress.Advance(id);
        }
    }
}
