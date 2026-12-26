using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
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

/// <summary>The walls of every work order; only <see cref="WorkOrders"/> writes them.</summary>
public sealed class Walls
{
    // A column does not take a nullable type.
    private readonly record struct Top(Elevation? FlatCrown);

    private readonly record struct Drawing(WallStretch? Line);

    private readonly EntityTable<WallId> _table = new();
    private readonly OwnerIndex<WallId, WorkOrderId> _orders;
    private readonly Column<StepDirection> _facings;
    private readonly Column<byte> _materials;
    private readonly Column<ImmutableArray<CellIndex>> _cells;
    private readonly Column<ImmutableArray<WallSection>> _sections;
    private readonly Column<Top> _tops;
    private readonly Column<Drawing> _drawings;

    internal Walls(string ownerSystemId)
    {
        _orders = _table.AddOwnerIndex<WorkOrderId>(ownerSystemId);
        _facings = _table.AddColumn<StepDirection>(ownerSystemId);
        _materials = _table.AddColumn<byte>(ownerSystemId);
        _cells = _table.AddColumn<ImmutableArray<CellIndex>>(ownerSystemId);
        _sections = _table.AddColumn<ImmutableArray<WallSection>>(ownerSystemId);
        _tops = _table.AddColumn<Top>(ownerSystemId);
        _drawings = _table.AddColumn<Drawing>(ownerSystemId);
    }

    /// <summary>The walls of an order by ascending id; only valid until a wall is added.</summary>
    public ReadOnlySpan<WallId> Of(WorkOrderId order) => _orders.OwnedBy(order);

    public bool TryGet(WallId id, out Wall wall)
    {
        var found = _table.TryGetRow(id, out var row);
        wall = found
            ? new Wall(
                id,
                _orders.Owners[row],
                _facings[row],
                _materials[row],
                _cells[row],
                _sections[row],
                _tops[row].FlatCrown)
            {
                Line = _drawings[row].Line,
            }
            : default;
        return found;
    }

    internal void Add(WorkOrderId order, PlannedWall planned, ImmutableArray<WallSection> sections)
    {
        _table.Add();
        var row = _table.Count - 1;
        _orders.SetOwner(row, order);
        _facings[row] = planned.Facing;
        _materials[row] = planned.Material;
        _cells[row] = planned.Cells;
        _sections[row] = sections;
        _tops[row] = new Top(planned.FlatCrown);
        _drawings[row] = new Drawing(planned.Line);
    }

    /// <summary>The sections, of any wall, in a cell with a crown.</summary>
    internal List<(WallId Wall, WallSection Section)> SectionsAt(CellIndex cell, Elevation crown)
    {
        var found = new List<(WallId, WallSection)>();
        foreach (var row in _table.LiveRows)
        {
            foreach (var section in _sections[row])
            {
                if (section.Cell == cell && section.Crown == crown)
                {
                    found.Add((_table.IdAt(row), section));
                }
            }
        }

        return found;
    }

    /// <summary>Takes a section out of its wall, and the wall away with its last one.</summary>
    internal void Remove(WallId id, SegmentId section)
    {
        if (!_table.TryGetRow(id, out var row))
        {
            return;
        }

        _sections[row] = _sections[row].RemoveAll(one => one.Segment == section);
        if (_sections[row].IsEmpty)
        {
            _table.MarkRemoved(row);
            _table.Compact();
        }
    }

    internal sealed record SavedRows(
        OwnedRows<WallId> Table,
        WorkOrderId[] Owners,
        StepDirection[] Facings,
        byte[] Materials,
        ImmutableArray<CellIndex>[] Cells,
        ImmutableArray<WallSection>[] Sections,
        Elevation?[] FlatCrowns,
        WallStretch?[] Lines);

    internal SavedRows CopyRows()
    {
        _table.EnsureNoMarkedRows();
        var crowns = new Elevation?[_table.Count];
        var lines = new WallStretch?[_table.Count];
        for (var row = 0; row < crowns.Length; row++)
        {
            crowns[row] = _tops[row].FlatCrown;
            lines[row] = _drawings[row].Line;
        }

        return new SavedRows(
            new OwnedRows<WallId>(_table.NextId, _table.Ids.ToArray()),
            _orders.Owners.Rows.ToArray(),
            _facings.Rows.ToArray(),
            _materials.Rows.ToArray(),
            _cells.Rows.ToArray(),
            _sections.Rows.ToArray(),
            crowns,
            lines);
    }

    internal static void WriteRows(ICanonicalWriter writer, SavedRows rows, WorkOrderContentWriter content)
    {
        WorkOrderContentWriter.WriteTable(writer, rows.Table);
        for (var row = 0; row < rows.Table.Ids.Length; row++)
        {
            writer.Write(rows.Owners[row].Value);
            writer.Write((byte)rows.Facings[row]);
            content.WriteWallMaterial(writer, rows.Materials[row]);
            writer.WriteCount(rows.Cells[row].Length);
            foreach (var cell in rows.Cells[row])
            {
                writer.Write(cell.Value);
            }

            writer.WriteCount(rows.Sections[row].Length);
            foreach (var section in rows.Sections[row])
            {
                writer.Write(section.Cell.Value);
                writer.Write(section.Base.Units);
                writer.Write(section.Crown.Units);
                writer.Write(section.Segment.Value);
                writer.Write(section.LengthMm);
            }

            writer.Write(rows.FlatCrowns[row] is not null);
            writer.Write(rows.FlatCrowns[row]?.Units ?? 0);
            WallStretch.WriteOptional(writer, rows.Lines[row]);
        }
    }

    /// <exception cref="InvalidDataException">No save writes this.</exception>
    internal static SavedRows ReadRows(ICanonicalReader reader, WorkOrderContentReader content, int version)
    {
        var table = TableImport.ReadOwnedRows<WallId>(reader);
        var count = table.Ids.Length;
        var rows = new SavedRows(
            table, new WorkOrderId[count], new StepDirection[count], new byte[count],
            new ImmutableArray<CellIndex>[count], new ImmutableArray<WallSection>[count], new Elevation?[count],
            new WallStretch?[count]);
        for (var row = 0; row < count; row++)
        {
            rows.Owners[row] = new WorkOrderId(reader.ReadInt64());
            rows.Facings[row] = (StepDirection)reader.ReadByte();
            WorkOrderContentReader.Require(
                Enum.IsDefined(rows.Facings[row]), $"wall {table.Ids[row].Value} faces no direction");
            rows.Materials[row] = content.ReadWallMaterial(reader);
            rows.Cells[row] = LoadCells(reader);
            int? byFacing = version >= WorkOrders.FirstVersionWithWallLengths
                ? null
                : StepGeometry.LengthMm(rows.Facings[row]);
            rows.Sections[row] = LoadSections(reader, byFacing);
            RequireInLineOrder(rows.Cells[row], rows.Sections[row]);
            var hasFlatCrown = reader.ReadBoolean();
            var crown = new Elevation(reader.ReadInt32());
            rows.FlatCrowns[row] = hasFlatCrown ? crown : null;
            rows.Lines[row] = version >= WorkOrders.FirstVersionWithWallLines
                ? LoadLine(reader, rows.Cells[row].Length)
                : null;
        }

        return rows;
    }

    // The piece of the line of each section is found by going along the cells once.
    private static void RequireInLineOrder(ImmutableArray<CellIndex> cells, ImmutableArray<WallSection> sections)
    {
        var position = 0;
        foreach (var section in sections)
        {
            while (position < cells.Length && cells[position] != section.Cell)
            {
                position++;
            }

            WorkOrderContentReader.Require(position < cells.Length, "the sections of a wall do not follow its cells");
            position++;
        }
    }

    private static WallStretch? LoadLine(ICanonicalReader reader, int cells)
    {
        var line = WallStretch.ReadOptional(reader);
        WorkOrderContentReader.Require(
            line is not { } drawn || drawn.HasAPieceForEach(cells),
            "the line of a wall is shorter than a millimetre per cell");
        return line;
    }

    private static ImmutableArray<CellIndex> LoadCells(ICanonicalReader reader)
    {
        var cells = new CellIndex[reader.ReadCount()];
        for (var i = 0; i < cells.Length; i++)
        {
            cells[i] = LoadCell(reader);
        }

        return [.. cells];
    }

    private static CellIndex LoadCell(ICanonicalReader reader)
    {
        var value = reader.ReadInt32();
        WorkOrderContentReader.Require(value >= 0, $"{value} is not a cell of a wall");
        return new CellIndex(value);
    }

    /// <param name="byFacing">The length of every section of a save that did not write it.</param>
    private static ImmutableArray<WallSection> LoadSections(ICanonicalReader reader, int? byFacing)
    {
        var sections = new WallSection[reader.ReadCount()];
        for (var i = 0; i < sections.Length; i++)
        {
            var cell = LoadCell(reader);
            var (bottom, crown) = (new Elevation(reader.ReadInt32()), new Elevation(reader.ReadInt32()));
            var segment = reader.ReadInt64();
            WorkOrderContentReader.Require(segment > 0, "a wall section is of no segment");
            var length = byFacing ?? reader.ReadInt32();
            WorkOrderContentReader.Require(length > 0, $"a wall section is {length} mm long");
            sections[i] = new WallSection(cell, bottom, crown, new SegmentId(segment)) { LengthMm = length };
        }

        return [.. sections];
    }

    internal void Restore(SavedRows rows)
    {
        TableImport.Restore(_table, rows.Table);
        for (var row = 0; row < rows.Table.Ids.Length; row++)
        {
            _orders.SetOwner(row, rows.Owners[row]);
            _facings[row] = rows.Facings[row];
            _materials[row] = rows.Materials[row];
            _cells[row] = rows.Cells[row];
            _sections[row] = rows.Sections[row];
            _tops[row] = new Top(rows.FlatCrowns[row]);
            _drawings[row] = new Drawing(rows.Lines[row]);
        }
    }
}

/// <summary>Works out the walls of an order before it exists (terraforming, rule 9 and F5).</summary>
/// <remarks>A wall stands on the level the order leaves in its cell and reaches the higher of its two sides;
/// the batters are not looked at.</remarks>
internal static class WallPlan
{
    public static bool ReachesOffTheMap(GridShape shape, ImmutableArray<WallLine> walls) => walls.Any(
        wall => wall.Cells.Any(cell => cell.Value >= shape.CellCount || !HasBothSides(shape, cell, wall.Facing)));

    public static PlannedWall[] Of(
        ITerrainReader terrain,
        TerraformingParameters parameters,
        ReadOnlySpan<TargetCell> area,
        ImmutableArray<WallLine> walls)
    {
        var levelOf = LevelsAfter(terrain, area);
        var planned = new PlannedWall[walls.Length];
        for (var at = 0; at < planned.Length; at++)
        {
            planned[at] = Plan(terrain.Shape, parameters, levelOf, walls[at]);
        }

        return planned;
    }

    private static PlannedWall Plan(
        GridShape shape, TerraformingParameters parameters, Func<CellIndex, Elevation> levelOf, in WallLine wall)
    {
        var (cells, sent, material, asked, flatCrown, _) = wall;
        var facing = WithoutSense(sent);
        var (dx, dz) = StepGeometry.Offset(facing);
        var sections = ImmutableArray.CreateBuilder<PlannedSection>();
        for (var position = 0; position < cells.Length; position++)
        {
            var cell = cells[position];
            TryStep(shape, cell, (dx, dz), out var one);
            TryStep(shape, cell, (-dx, -dz), out var other);
            var bottom = levelOf(cell);
            var drop = Math.Max(levelOf(one).Units, levelOf(other).Units) - bottom.Units;
            var height = asked ?? WallMaterial.HeightUnits(parameters.WallMaterials[material], drop);
            var crown = flatCrown ?? new Elevation(bottom.Units + height);
            if (crown.Units > bottom.Units)
            {
                sections.Add(new PlannedSection(cell, bottom, crown) { LengthMm = LengthMmAt(wall, position) });
            }
        }

        return new PlannedWall(facing, material, cells, sections.ToImmutable())
        {
            FlatCrown = flatCrown,
            Line = wall.Line,
        };
    }

    // Shared out as the faces of a ditch are: a cell without a section keeps its share.
    private static int LengthMmAt(in WallLine wall, int position)
    {
        if (wall.LengthMm is not { } length)
        {
            // A line that holds ground on a diagonal runs along the other diagonal of its cells.
            return StepGeometry.LengthMm(wall.Facing);
        }

        return (int)GridResolve.ShareOfLength(length, position, wall.Cells.Length);
    }

    /// <summary>The level of each cell once the area of the order is done.</summary>
    public static Func<CellIndex, Elevation> LevelsAfter(ITerrainReader terrain, ReadOnlySpan<TargetCell> area)
    {
        var targets = new Dictionary<CellIndex, Elevation>(area.Length);
        foreach (var (cell, target) in area)
        {
            targets.Add(cell, target);
        }

        return cell => targets.TryGetValue(cell, out var target) ? target : terrain.Surface(cell);
    }

    // Both senses of a face are the same wall, and have to weigh the same in the state. Opposite directions
    // mirror each other in the order of the enum, so the first of the two stands for both.
    private static StepDirection WithoutSense(StepDirection facing) =>
        (StepDirection)Math.Min((int)facing, (int)StepDirection.SouthEast - (int)facing);

    private static bool HasBothSides(GridShape shape, CellIndex cell, StepDirection facing)
    {
        var (dx, dz) = StepGeometry.Offset(facing);
        return TryStep(shape, cell, (dx, dz), out _) && TryStep(shape, cell, (-dx, -dz), out _);
    }

    /// <summary>One wall segment for each section, wall by wall.</summary>
    public static IEnumerable<SegmentDefinition> Segments(
        TerraformingParameters parameters, IReadOnlyList<PlannedWall> walls) => walls.SelectMany(
            wall => wall.Sections.Select(section => Segment(parameters, wall, section)));

    private static SegmentDefinition Segment(
        TerraformingParameters parameters, PlannedWall wall, PlannedSection section)
    {
        var area = WallMaterial.FaceAreaCm2(section.LengthMm, section.Crown.Units - section.Base.Units);
        var face = new WallFace(parameters.WallMaterials[wall.Material].ResourceId, area);
        var work = SegmentWork.Of(parameters, new SegmentQuantities { WallsBuilt = [face] }, plantRemovalWork: default);

        return new SegmentDefinition(SegmentTask.Wall, work, [new TargetCell(section.Cell, section.Crown)]);
    }

    internal static bool TryStep(GridShape shape, CellIndex from, (int Dx, int Dz) offset, out CellIndex to)
    {
        var position = shape.CellAt(from);
        var (x, z) = (position.X + offset.Dx, position.Z + offset.Dz);
        var isOnTheMap = x >= 0 && x < shape.WidthCells && z >= 0 && z < shape.HeightCells;
        to = isOnTheMap ? shape.IndexOf(new GridCell(x, z)) : default;
        return isOnTheMap;
    }
}
