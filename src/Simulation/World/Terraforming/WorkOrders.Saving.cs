using System.Collections.Generic;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Saving;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>What the load integers in the state of the work orders stand for: a save writes them as text ids
/// (ADR-0012 D1).</summary>
/// <param name="SubstrateIds">In the order of the substrate bytes of the terrain.</param>
/// <param name="WallMaterialResourceIds">In the order of the wall materials of the parameters.</param>
public sealed record WorkOrderSaveContent(
    IContentTable<ResourceDefinition> Resources,
    IReadOnlyList<string> SubstrateIds,
    IReadOnlyList<string> WallMaterialResourceIds);

public sealed partial class WorkOrders : ISavableState
{
    private readonly WorkOrderSaveContent? _content;

    public WorkOrders(WorkOrderSaveContent content)
        : this() => _content = content;

    public int StateVersion => 1;

    public void ExportState(ICanonicalWriter writer)
    {
    }

    public ISaveSnapshot CaptureForSave(ISnapshotArena arena) => new Snapshot();

    public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context)
    {
    }

    public void RebuildDerived(ILoadContext context)
    {
    }

    private sealed class Snapshot : ISaveSnapshot
    {
        public void WriteState(ICanonicalWriter writer)
        {
        }
    }
}
