using System;

namespace TheGrass.Simulation.Commands;

/// <summary>A type of entry or exit of resources.</summary>
public readonly record struct StockFlowId
{
    public StockFlowId(string textId) => throw new NotImplementedException();

    public string? TextId { get; }
}
