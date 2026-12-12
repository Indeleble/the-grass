using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

public readonly record struct RoadNodeId : IEntityId<RoadNodeId>
{
    public RoadNodeId(long value) => Value = EntityIdValue.Checked(value);

    public long Value { get; }

    public static RoadNodeId FromValue(long value) => new(value);

    public int CompareTo(RoadNodeId other) => Value.CompareTo(other.Value);

    public static bool operator <(RoadNodeId left, RoadNodeId right) => left.CompareTo(right) < 0;

    public static bool operator >(RoadNodeId left, RoadNodeId right) => left.CompareTo(right) > 0;

    public static bool operator <=(RoadNodeId left, RoadNodeId right) => left.CompareTo(right) <= 0;

    public static bool operator >=(RoadNodeId left, RoadNodeId right) => left.CompareTo(right) >= 0;
}

/// <summary>A node of the network; its height is in tenths of a millimetre, as in a stroke.</summary>
public readonly record struct RoadNode(RoadNodeId Id, Mm2 Position, int HeightTenthMm);
