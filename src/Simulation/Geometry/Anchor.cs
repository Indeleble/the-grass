using System;

namespace TheGrass.Simulation.Geometry;

/// <summary>What a point of a stroke is attached to.</summary>
public enum AnchorKind
{
    None,
    Node,
    Segment,
}

/// <summary>The existing node or segment a point of a stroke is attached to, if any (ADR-0016 D3).</summary>
public readonly record struct Anchor
{
    /// <exception cref="ArgumentOutOfRangeException">
    /// Unknown kind, an id on <see cref="AnchorKind.None"/>, or a node or segment without a positive id.
    /// </exception>
    public Anchor(AnchorKind kind, long entityId)
    {
        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown anchor kind.");
        }

        var isValidId = kind == AnchorKind.None ? entityId == 0 : entityId > 0;
        if (!isValidId)
        {
            throw new ArgumentOutOfRangeException(
                nameof(entityId), entityId, $"Not an id for an anchor of kind {kind}.");
        }

        Kind = kind;
        EntityId = entityId;
    }

    public AnchorKind Kind { get; }

    /// <summary>The id of the node or segment; zero when there is none.</summary>
    public long EntityId { get; }
}
