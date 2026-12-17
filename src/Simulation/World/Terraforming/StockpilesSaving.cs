using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;

namespace TheGrass.Simulation.World.Terraforming;

public sealed partial class Stockpiles : ISavableState
{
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
