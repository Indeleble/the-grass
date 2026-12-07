using System;

namespace TheGrass.Simulation.Geometry;

public enum AnchorKind
{
    None,
    Node,
    Segment,
}

public readonly record struct Anchor
{
    public Anchor(AnchorKind kind, long entityId) => throw new NotImplementedException();

    public AnchorKind Kind { get; }

    public long EntityId { get; }
}
