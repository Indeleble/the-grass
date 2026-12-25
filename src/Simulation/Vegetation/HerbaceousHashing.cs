using System;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Vegetation;

// The three layers whole, one after the other, in the canonical order of the cells (ADR-0002 D11, ADR-0008 D1).
public sealed partial class HerbaceousLayer : IHashableState
{
    public string SystemId => "vegetation.herbaceous";

    public void WriteState(ICanonicalWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);

        writer.WriteCount(_cover.Length);
        writer.WriteBlock<ushort>(_cover);
        writer.WriteBlock<ushort>(_dry);
        writer.WriteBlock<ushort>(_effectiveMoisture);
    }
}
