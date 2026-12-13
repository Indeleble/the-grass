using System;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;

namespace TheGrass.Simulation.Water;

// The section of the water in a save (ADR-0012 D2; ADR-0001 D16): the bytes of the hash, read back.
internal sealed partial class WaterStateHashing : ISavableState
{
    public int StateVersion => throw new NotImplementedException();

    public ISaveSnapshot CaptureForSave(ISnapshotArena arena) => throw new NotImplementedException();

    public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context) =>
        throw new NotImplementedException();

    public void RebuildDerived(ILoadContext context) => throw new NotImplementedException();
}
