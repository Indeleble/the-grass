using System;
using System.Collections.Generic;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using static TheGrass.Simulation.Resources.ResourceCommandFields;

namespace TheGrass.Simulation.Resources;

/// <summary>
/// Writes a <see cref="StockFlowKey"/> by the text id of its flow, never by its number, which depends on which flows
/// were declared (ADR-0012). "No type" is written as an empty text, which no flow can have.
/// </summary>
public sealed class StockFlowCodec(StockFlowOwners flows)
{
    private const string NoType = "";

    /// <summary>Throws <see cref="InvalidOperationException"/> on a number that names no flow.</summary>
    public void Write(StockFlowKey flow, ICanonicalWriter writer)
    {
        if (flow == default)
        {
            writer.Write(NoType);
            return;
        }

        var id = flows.FlowOf(flow);
        writer.Write(id.TextId ?? throw Unnamed($"the stock flow {flow.Value}"));
    }

    public StockFlowKey Read(ICanonicalReader reader)
    {
        var textId = reader.ReadString();
        if (textId.Length == 0)
        {
            return default;
        }

        try
        {
            return flows.KeyOf(new StockFlowId(textId));
        }
        catch (Exception error) when (error is ArgumentException or KeyNotFoundException)
        {
            throw Corrupt($"this game has no stock flow '{textId}'", error);
        }
    }
}
