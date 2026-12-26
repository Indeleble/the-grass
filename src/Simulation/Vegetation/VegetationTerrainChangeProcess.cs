using TheGrass.Simulation.Loop;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Vegetation;

/// <summary>
/// <c>vegetation.terrain_changes</c>: takes the grass away from the cells the works of this step have changed
/// (vegetation, rule 21). It cannot wait for the day to close: the terrain only keeps the changes of one step.
/// </summary>
public sealed class VegetationTerrainChangeProcess(HerbaceousDayStep grass, TerrainChangeSet changes) : IStepProcess
{
    public ProcessDescriptor Descriptor { get; } =
        new("vegetation.terrain_changes", StepPhase.PerStep, Cadence.EveryStep, [], []);

    public void Run(in StepContext context)
    {
        if (changes.Step == context.Step)
        {
            grass.Clear(changes.ChangedCells.ToArray());
        }
    }
}
