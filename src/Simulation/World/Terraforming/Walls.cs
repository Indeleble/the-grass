using System;
using System.Collections.Immutable;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>A retaining wall as an order asks for it.</summary>
/// <param name="Material">The position of the material in the wall materials of the parameters.</param>
public readonly record struct WallLine(ImmutableArray<CellIndex> Cells, StepDirection HighSide, byte Material);

public readonly record struct WallId(long Value) : IEntityId<WallId>
{
    public static WallId FromValue(long value) => new(EntityIdValue.Checked(value));

    public int CompareTo(WallId other) => Value.CompareTo(other.Value);

    public static bool operator <(WallId left, WallId right) => left.CompareTo(right) < 0;

    public static bool operator >(WallId left, WallId right) => left.CompareTo(right) > 0;

    public static bool operator <=(WallId left, WallId right) => left.CompareTo(right) <= 0;

    public static bool operator >=(WallId left, WallId right) => left.CompareTo(right) >= 0;
}

public readonly record struct WallSection(CellIndex Cell, Elevation Base, Elevation Crown, SegmentId Segment);

public readonly record struct Wall(
    WallId Id,
    WorkOrderId Order,
    StepDirection HighSide,
    byte Material,
    ImmutableArray<CellIndex> Cells,
    ImmutableArray<WallSection> Sections);

/// <summary>The walls of every work order.</summary>
public sealed class Walls
{
    public ReadOnlySpan<WallId> Of(WorkOrderId order) => throw new NotImplementedException();

    public bool TryGet(WallId id, out Wall wall) => throw new NotImplementedException();
}
