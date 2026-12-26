using System;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;

namespace TheGrass.Simulation.Vegetation;

// The three layers whole, one after the other, in the canonical order of the cells (ADR-0002 D11, ADR-0008 D1). The
// save has the bytes of the hash.
public sealed partial class HerbaceousLayer : ISavableState
{
    public string SystemId => "vegetation.herbaceous";

    public int StateVersion => 1;

    public void WriteState(ICanonicalWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);

        writer.WriteCount(_cover.Length);
        writer.WriteBlock<ushort>(_cover);
        writer.WriteBlock<ushort>(_dry);
        writer.WriteBlock<ushort>(_effectiveMoisture);
    }

    public ISaveSnapshot CaptureForSave(ISnapshotArena arena) => throw new NotImplementedException();

    public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context) =>
        throw new NotImplementedException();

    public void RebuildDerived(ILoadContext context) => throw new NotImplementedException();
}
