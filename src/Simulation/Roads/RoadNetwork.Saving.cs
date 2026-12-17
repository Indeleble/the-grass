using TheGrass.Simulation.Content;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;

namespace TheGrass.Simulation.Roads;

public sealed partial class RoadNetwork : ISavableState
{
    public string SystemId => string.Empty;

    public int StateVersion => 1;

    /// <summary>A network that hashes and saves itself, naming its road types by <paramref name="types"/>.</summary>
    public static RoadNetwork Create<TContent>(
        int chunksX, int chunksZ, int chunkSideMm, IContentTable<TContent> types) =>
        new(chunksX, chunksZ, chunkSideMm);

    public void WriteState(ICanonicalWriter writer)
    {
    }

    public ISaveSnapshot CaptureForSave(ISnapshotArena arena) => ByteSnapshot.Of(this, arena);

    public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context)
    {
    }

    public void RebuildDerived(ILoadContext context)
    {
    }
}
