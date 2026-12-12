using System;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Resources;

/// <summary>Writes a <see cref="StockFlowKey"/> by the text id of its flow (ADR-0012).</summary>
public sealed class StockFlowCodec
{
    public StockFlowCodec(StockFlowOwners flows) => throw new NotImplementedException();

    public void Write(StockFlowKey flow, ICanonicalWriter writer) => throw new NotImplementedException();

    public StockFlowKey Read(ICanonicalReader reader) => throw new NotImplementedException();
}
