using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using TheGrass.Simulation.Content;

namespace TheGrass.Content;

/// <summary>Combines the layers of a table into its entries (ADR-0007, Decision 5).</summary>
public static class LayerComposer
{
    public static bool TryCompose(
        IReadOnlyList<ContentLayer> layers,
        out IReadOnlyList<ContentEntry<JsonObject>> entries,
        out IReadOnlyList<ContentError> errors) => throw new NotImplementedException();
}
