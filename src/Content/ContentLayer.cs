using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace TheGrass.Content;

/// <summary>What a change of a layer does to the entry with its id (ADR-0007, Decision 5).</summary>
public enum LayerOperation
{
    /// <summary>'add': a new entry.</summary>
    Add,

    /// <summary>'replace': a whole existing entry gives way to this one.</summary>
    Replace,

    /// <summary>'patch': a merge patch (RFC 7396) on an existing entry.</summary>
    Patch,

    /// <summary>'add_to': values for lists of scalar values of an existing entry (ADR-0021, D12).</summary>
    AddTo,

    /// <summary>'remove_from': values to take out of lists of scalar values of an existing entry.</summary>
    RemoveFrom,
}

/// <summary>One change to a table. Its target is named by the 'id' of <paramref name="Entry"/>.</summary>
public sealed record ContentChange(LayerOperation Operation, JsonObject Entry);

/// <summary>The changes one origin, the base game or a mod, makes to a table, in the order they apply.</summary>
public sealed record ContentLayer(string Origin, IReadOnlyList<ContentChange> Changes);
