using System;
using System.Collections.Immutable;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>A straight stretch of the line drawn for a wall.</summary>
public readonly record struct WallStretch(Mm2 From, Mm2 To)
{
    /// <summary>The piece of one cell of a line of so many, all of the same share: neighbouring pieces meet at
    /// the same point.</summary>
    internal WallStretch Share(int position, int cells) =>
        new(PointAt(position, cells), PointAt(position + 1, cells));

    /// <summary>A millimetre per cell along its longer axis: with less, the piece of some cell would have no
    /// direction.</summary>
    internal bool HasAPieceForEach(int cells) =>
        Math.Max(Math.Abs((long)To.X - From.X), Math.Abs((long)To.Z - From.Z)) >= cells;

    private Mm2 PointAt(int position, int cells) =>
        new(Between(From.X, To.X, position, cells), Between(From.Z, To.Z, position, cells));

    // In 64 bits: the ends may be as far apart as an int allows.
    private static int Between(int from, int to, int position, int cells) =>
        (int)(from + (((long)to - from) * position / cells));

    // The encoding of a line, the same in the command and in the save.
    internal static void WriteOptional(ICanonicalWriter writer, WallStretch? line)
    {
        writer.Write(line is not null);
        if (line is { } present)
        {
            writer.Write(present.From.X);
            writer.Write(present.From.Z);
            writer.Write(present.To.X);
            writer.Write(present.To.Z);
        }
    }

    internal static WallStretch? ReadOptional(ICanonicalReader reader) => reader.ReadBoolean()
        ? new WallStretch(
            new Mm2(reader.ReadInt32(), reader.ReadInt32()), new Mm2(reader.ReadInt32(), reader.ReadInt32()))
        : null;
}

/// <summary>A retaining wall as an order asks for it.</summary>
/// <param name="Facing">The way the face of each cell of the line looks, in either sense.</param>
/// <param name="Material">The position of the material in the wall materials of the parameters.</param>
/// <param name="HeightUnits">The height asked for, over the base of each cell: a free wall (rule 9a). Without it
/// the wall reaches the higher of its sides.</param>
/// <param name="FlatCrown">The level a free wall with a flat top is crowned at, instead of a height; a cell whose
/// base reaches it has no section (rule 9a).</param>
/// <param name="LengthMm">The length of the straight line drawn, that all its cells share out. Without it, as in an
/// order that comes from no line, each cell measures what its facing says.</param>
public readonly record struct WallLine(
    ImmutableArray<CellIndex> Cells,
    StepDirection Facing,
    byte Material,
    int? HeightUnits = null,
    Elevation? FlatCrown = null,
    int? LengthMm = null)
{
    /// <summary>The straight line drawn, from the start of the first cell to the end of the last; only the view
    /// follows it.</summary>
    public WallStretch? Line { get; init; }
}

public readonly record struct WallId(long Value) : IEntityId<WallId>
{
    public static WallId FromValue(long value) => new(EntityIdValue.Checked(value));

    public int CompareTo(WallId other) => Value.CompareTo(other.Value);

    public static bool operator <(WallId left, WallId right) => left.CompareTo(right) < 0;

    public static bool operator >(WallId left, WallId right) => left.CompareTo(right) > 0;

    public static bool operator <=(WallId left, WallId right) => left.CompareTo(right) <= 0;

    public static bool operator >=(WallId left, WallId right) => left.CompareTo(right) >= 0;
}

/// <summary>The part of a wall in one cell, with the levels it goes from and to.</summary>
public readonly record struct PlannedSection(CellIndex Cell, Elevation Base, Elevation Crown)
{
    /// <summary>The length of its face along the line of the wall.</summary>
    public required int LengthMm { get; init; }
}

/// <summary>A wall as it would be built.</summary>
/// <param name="Cells">The cells of its line.</param>
/// <param name="Sections">In the order of the line: in every cell of a free wall that follows the ground, else
/// only where there is a drop to hold or the base is under the flat crown.</param>
public sealed record PlannedWall(
    StepDirection Facing,
    byte Material,
    ImmutableArray<CellIndex> Cells,
    ImmutableArray<PlannedSection> Sections)
{
    /// <summary>The level of its flat top; none if it does not have one.</summary>
    public Elevation? FlatCrown { get; init; }

    /// <inheritdoc cref="WallLine.Line"/>
    public WallStretch? Line { get; init; }
}

public readonly record struct WallSection(CellIndex Cell, Elevation Base, Elevation Crown, SegmentId Segment)
{
    /// <summary>The length of its face along the line of the wall.</summary>
    public required int LengthMm { get; init; }
}

public readonly record struct Wall(
    WallId Id,
    WorkOrderId Order,
    StepDirection Facing,
    byte Material,
    ImmutableArray<CellIndex> Cells,
    ImmutableArray<WallSection> Sections,
    Elevation? FlatCrown)
{
    /// <inheritdoc cref="WallLine.Line"/>
    public WallStretch? Line { get; init; }
}
