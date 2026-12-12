using System;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.Resources;

/// <summary>The codecs of the commands that move amounts between sites (ADR-0003 D11, ADR-0029 D3).</summary>
public static class TransferCommandCodecs
{
    public static void AddTo(CommandCodecs codecs, LotVariantCodec variants, StockFlowCodec flows) =>
        throw new NotImplementedException();
}
