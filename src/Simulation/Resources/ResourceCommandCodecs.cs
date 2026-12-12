using System;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;

namespace TheGrass.Simulation.Resources;

/// <summary>The codecs of the commands of entries and exits (ADR-0003 D11, ADR-0029 D3).</summary>
public static class ResourceCommandCodecs
{
    public static void AddTo(
        CommandCodecs codecs, LotVariantCodec variants, StockFlowCodec flows, IContentTable<ReturnForm> returnForms) =>
        throw new NotImplementedException();
}
