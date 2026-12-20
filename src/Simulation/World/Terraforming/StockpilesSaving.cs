using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

// The section names no content: what a stockpile holds is saved by resources, under its site.
public sealed partial class Stockpiles : ISavableState
{
    private const int CurrentVersion = 1;

    public int StateVersion => CurrentVersion;

    public void ExportState(ICanonicalWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        Write(writer, CopyRows());
    }

    public ISaveSnapshot CaptureForSave(ISnapshotArena arena) => new Snapshot(CopyRows());

    public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context)
    {
        ArgumentNullException.ThrowIfNull(reader);
        this.ThrowIfUnreadable(savedStateVersion, CurrentVersion);
        var rows = ReadRows(reader);

        // Last, so that a load that fails changes nothing.
        Restore(rows);
    }

    // What a stockpile holds closes its cells (OccupancyOf); the bit is not saved, being derived (ADR-0008 D10).
    public void RebuildDerived(ILoadContext context)
    {
        // The sites are saved by resources, which have been imported by now.
        if (_sites.Rows.ToArray().Any(site => !_contents.Exists(new SiteId(site))))
        {
            throw new InvalidDataException("The saved stockpiles cannot be loaded: one has a site resources lack.");
        }

        _closures.CloseToWalkingOnLoad([.. ClosedCells()]);
    }

    private SavedRows CopyRows()
    {
        _table.EnsureNoMarkedRows();
        return new SavedRows(
            new OwnedRows<StockpileId>(_table.NextId, _table.Ids.ToArray()),
            _cells.Rows.ToArray(),
            _sites.Rows.ToArray(),
            _prepared.Rows.ToArray(),
            _wet.Rows.ToArray(),
            _automatic.Rows.ToArray());
    }

    private static void Write(ICanonicalWriter writer, SavedRows rows)
    {
        WorkOrderContentWriter.WriteTable(writer, rows.Table);
        foreach (var cells in rows.Cells)
        {
            writer.WriteCount(cells.Length);
            foreach (var cell in cells)
            {
                writer.Write(cell.Value);
            }
        }

        foreach (var site in rows.Sites)
        {
            writer.Write(site);
        }

        for (var row = 0; row < rows.Table.Ids.Length; row++)
        {
            writer.Write(rows.Prepared[row]);
            writer.Write(rows.Wet[row]);
            writer.Write(rows.Automatic[row]);
        }
    }

    private static SavedRows ReadRows(ICanonicalReader reader)
    {
        var table = TableImport.ReadOwnedRows<StockpileId>(reader);
        var count = table.Ids.Length;
        var rows = new SavedRows(
            table, new ImmutableArray<CellIndex>[count], new long[count], new bool[count], new bool[count],
            new bool[count]);
        for (var row = 0; row < count; row++)
        {
            rows.Cells[row] = ReadCells(reader);
        }

        for (var row = 0; row < count; row++)
        {
            rows.Sites[row] = reader.ReadInt64();
        }

        for (var row = 0; row < count; row++)
        {
            rows.Prepared[row] = reader.ReadBoolean();
            rows.Wet[row] = reader.ReadBoolean();
            rows.Automatic[row] = reader.ReadBoolean();
        }

        return rows;
    }

    private static ImmutableArray<CellIndex> ReadCells(ICanonicalReader reader)
    {
        var cells = new CellIndex[reader.ReadCount()];
        for (var i = 0; i < cells.Length; i++)
        {
            var value = reader.ReadInt32();
            if (value < 0 || (i > 0 && value < cells[i - 1].Value))
            {
                throw new InvalidDataException(
                    "The saved stockpiles cannot be loaded: the cells of one are out of order.");
            }

            cells[i] = new CellIndex(value);
        }

        return [.. cells];
    }

    private void Restore(SavedRows rows)
    {
        TableImport.Restore(_table, rows.Table);
        for (var row = 0; row < rows.Table.Ids.Length; row++)
        {
            _cells[row] = rows.Cells[row];
            _sites[row] = rows.Sites[row];
            _prepared[row] = rows.Prepared[row];
            _wet[row] = rows.Wet[row];
            _automatic[row] = rows.Automatic[row];
        }
    }

    private sealed record SavedRows(
        OwnedRows<StockpileId> Table,
        ImmutableArray<CellIndex>[] Cells,
        long[] Sites,
        bool[] Prepared,
        bool[] Wet,
        bool[] Automatic);

    private sealed class Snapshot(SavedRows rows) : ISaveSnapshot
    {
        public void WriteState(ICanonicalWriter writer) => Write(writer, rows);
    }
}
