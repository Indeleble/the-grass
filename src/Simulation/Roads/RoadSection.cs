using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

public readonly record struct RoadId : IEntityId<RoadId>
{
    public RoadId(long value) => Value = EntityIdValue.Checked(value);

    public long Value { get; }

    public static RoadId FromValue(long value) => new(value);

    public int CompareTo(RoadId other) => Value.CompareTo(other.Value);

    public static bool operator <(RoadId left, RoadId right) => left.CompareTo(right) < 0;

    public static bool operator >(RoadId left, RoadId right) => left.CompareTo(right) > 0;

    public static bool operator <=(RoadId left, RoadId right) => left.CompareTo(right) <= 0;

    public static bool operator >=(RoadId left, RoadId right) => left.CompareTo(right) >= 0;
}

public readonly record struct RoadSectionId : IEntityId<RoadSectionId>
{
    public RoadSectionId(long value) => Value = EntityIdValue.Checked(value);

    public long Value { get; }

    public static RoadSectionId FromValue(long value) => new(value);

    public int CompareTo(RoadSectionId other) => Value.CompareTo(other.Value);

    public static bool operator <(RoadSectionId left, RoadSectionId right) => left.CompareTo(right) < 0;

    public static bool operator >(RoadSectionId left, RoadSectionId right) => left.CompareTo(right) > 0;

    public static bool operator <=(RoadSectionId left, RoadSectionId right) => left.CompareTo(right) <= 0;

    public static bool operator >=(RoadSectionId left, RoadSectionId right) => left.CompareTo(right) >= 0;
}

/// <summary>How the section runs seen from above (roads rule 2). Exported: never renumbered.</summary>
public enum RoadPlanMode : byte
{
    Straight = 0,
    Freehand = 1,
    Curve = 2,
}

/// <summary>How the section runs in height (roads rules 3 and 4). Exported: never renumbered.</summary>
public enum RoadProfileMode : byte
{
    FollowTerrain = 0,
    FixedGrade = 1,
}

/// <summary>Everything a section is given when it is added.</summary>
/// <param name="TypeId">The content id of the road type.</param>
/// <param name="Stroke">The canonical stroke, from the start node to the end node.</param>
public readonly record struct RoadSectionDraft(
    RoadId Road,
    RoadNodeId Start,
    RoadNodeId End,
    int TypeId,
    int WidthMm,
    RoadPlanMode PlanMode,
    RoadProfileMode ProfileMode,
    Stroke Stroke);

/// <summary>A row of the sections table.</summary>
public readonly record struct RoadSection(
    RoadSectionId Id,
    RoadId Road,
    RoadNodeId Start,
    RoadNodeId End,
    int TypeId,
    int WidthMm,
    RoadPlanMode PlanMode,
    RoadProfileMode ProfileMode,
    Stroke Stroke,
    RoadSectionCondition Condition);
