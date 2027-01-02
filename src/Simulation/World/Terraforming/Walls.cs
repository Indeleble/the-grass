using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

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
