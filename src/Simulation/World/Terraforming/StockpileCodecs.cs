using System;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Resources;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>The codecs of the commands of stockpiles (ADR-0003 D11).</summary>
public static class StockpileCodecs
{
    public static void AddTo(CommandCodecs codecs, LotVariantCodec variants) =>
        throw new NotImplementedException();
}
