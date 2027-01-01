using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

public readonly record struct StockpileId(long Value) : IEntityId<StockpileId>
{
    public static StockpileId FromValue(long value) => new(EntityIdValue.Checked(value));

    public int CompareTo(StockpileId other) => Value.CompareTo(other.Value);

    public static bool operator <(StockpileId left, StockpileId right) => left.CompareTo(right) < 0;

    public static bool operator >(StockpileId left, StockpileId right) => left.CompareTo(right) > 0;

    public static bool operator <=(StockpileId left, StockpileId right) => left.CompareTo(right) <= 0;

    public static bool operator >=(StockpileId left, StockpileId right) => left.CompareTo(right) >= 0;
}

/// <summary>One stockpile as it is read.</summary>
/// <param name="Cells">Ascending.</param>
public readonly record struct Stockpile(
    StockpileId Id, ImmutableArray<CellIndex> Cells, SiteId Site, bool IsPrepared, bool IsWet, bool IsAutomatic);

/// <summary>The stockpiles of the colony, as state; what they hold is in resources.</summary>
public sealed partial class Stockpiles : IHashableState
{
    private const string Id = "world.terraforming.stockpiles";
    private const int MillimetresPerMetre = 1000;

    private readonly EntityTable<StockpileId> _table = new();
    private readonly Column<ImmutableArray<CellIndex>> _cells;
    private readonly Column<long> _sites;
    private readonly Column<bool> _prepared;
    private readonly Column<bool> _wet;
    private readonly Column<bool> _automatic;
    private readonly ResourceSites _contents;
    private readonly ILoadedWalkingClosures _closures;
    private readonly Duration _preparation;
    private readonly int _leavesWaterBelowMm;
    private readonly int _entersWaterAtMm;

    /// <param name="closures">The grid, for the cells a load closes again.</param>
    public Stockpiles(
        ResourceSites sites, ILoadedWalkingClosures closures, TerraformingParameters parameters, double visibleMinDepthM)
    {
        ArgumentNullException.ThrowIfNull(sites);
        ArgumentNullException.ThrowIfNull(closures);
        ArgumentNullException.ThrowIfNull(parameters);
        (_contents, _closures) = (sites, closures);
        _preparation = parameters.StockpilePreparation;
        _leavesWaterBelowMm = Millimetres(visibleMinDepthM);
        _entersWaterAtMm = EntersWaterAtMm(_leavesWaterBelowMm, parameters);
        Capacity = parameters.StockpileCapacity;
        _cells = _table.AddColumn<ImmutableArray<CellIndex>>(Id);
        _sites = _table.AddColumn<long>(Id);
        _prepared = _table.AddColumn<bool>(Id);
        _wet = _table.AddColumn<bool>(Id);
        _automatic = _table.AddColumn<bool>(Id);
    }

    public string SystemId => Id;

    /// <summary>What each one can hold of everything together.</summary>
    public Volume Capacity { get; }

    /// <summary>Ascending.</summary>
    public IReadOnlyList<StockpileId> Ids
    {
        get
        {
            var ids = new List<StockpileId>(_table.Count);
            foreach (var row in _table.LiveRows)
            {
                ids.Add(_table.IdAt(row));
            }

            return ids;
        }
    }

    public bool TryGet(StockpileId id, out Stockpile stockpile)
    {
        var found = _table.TryGetRow(id, out var row);
        stockpile = found
            ? new Stockpile(id, _cells[row], new SiteId(_sites[row]), _prepared[row], _wet[row], _automatic[row])
            : default;
        return found;
    }

    /// <summary>Whether the cell is of a stockpile. Without allocating: it is asked cell by cell.</summary>
    public bool Covers(CellIndex cell)
    {
        foreach (var row in _table.LiveRows)
        {
            if (_cells[row].Contains(cell))
            {
                return true;
            }
        }

        return false;
    }

    public IReadOnlyList<Lot> LotsOf(StockpileId id) => _contents.LotsOf(new SiteId(_sites[RowOf(id)]));

    /// <summary>Everything it holds, set aside or not, in cubic centimetres.</summary>
    public long ContentOf(StockpileId id) => LotsOf(id).Sum(lot => lot.Quantity);

    /// <summary>The work still to be done before it receives anything.</summary>
    public Duration PreparationWorkOf(StockpileId id) => _prepared[RowOf(id)] ? default : _preparation;

    /// <summary>The cells that have to be closed to walking, ascending.</summary>
    public IReadOnlyList<CellIndex> ClosedCells() =>
        [.. Ids.Where(id => ContentOf(id) > 0).SelectMany(id => _cells[RowOf(id)]).OrderBy(cell => cell.Value)];

    /// <summary>Says which stockpiles are under water, with the hysteresis of rule 14.</summary>
    public void EvaluateWater(IStockpileWater water)
    {
        ArgumentNullException.ThrowIfNull(water);
        foreach (var id in Ids)
        {
            EvaluateWater(id, water);
        }
    }

    // It gets wet with one cell deep enough and dry when all of them are below what is seen as water.
    internal void EvaluateWater(StockpileId id, IStockpileWater water)
    {
        var row = RowOf(id);
        var threshold = _wet[row] ? _leavesWaterBelowMm : _entersWaterAtMm;
        _wet[row] = _cells[row].Any(cell => water.DepthMm(cell) >= threshold);
    }

    internal StockpileId? OfSite(SiteId site) => Ids.Cast<StockpileId?>()
        .FirstOrDefault(id => _sites[RowOf(id!.Value)] == site.Value);

    internal StockpileId Add(ImmutableArray<CellIndex> cells, SiteId site)
    {
        var id = _table.Add();
        var row = RowOf(id);
        _cells[row] = [.. cells.OrderBy(cell => cell.Value)];
        _sites[row] = site.Value;
        return id;
    }

    // Born prepared: its preparation is part of the work of the segment that makes it.
    internal StockpileId AddAutomatic(CellIndex cell, SiteId site)
    {
        var id = Add([cell], site);
        _automatic[RowOf(id)] = true;
        MarkPrepared(id);
        return id;
    }

    // A stockpile cuts the way through while it holds something.
    // Only the command handlers may name the editor, so they apply what is said here.
    internal TerrainEdit OccupancyOf(StockpileId id)
    {
        ReadOnlyMemory<CellIndex> cells = _cells[RowOf(id)].ToArray();
        return ContentOf(id) > 0 ? TerrainEdit.CloseToWalking(cells) : TerrainEdit.OpenToWalking(cells);
    }

    /// <summary>Below this a cell is not seen as water, in millimetres.</summary>
    internal int VisibleDepthMm => _leavesWaterBelowMm;

    internal void MarkPrepared(StockpileId id) => _prepared[RowOf(id)] = true;

    internal void Remove(StockpileId id)
    {
        _table.MarkRemoved(RowOf(id));
        _table.Compact();
    }

    public void WriteState(ICanonicalWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        TableExport.WriteOwnedRows(writer, _table);
        foreach (var cells in _cells.Rows)
        {
            writer.WriteCount(cells.Length);
            foreach (var cell in cells)
            {
                writer.Write(cell.Value);
            }
        }

        writer.WriteBlock<long>(_sites.Rows);
        foreach (var row in _table.LiveRows)
        {
            writer.Write(_prepared[row]);
            writer.Write(_wet[row]);
            writer.Write(_automatic[row]);
        }
    }

    /// <summary>The depth of water, in millimetres, from which a cell counts as under water: what is seen as water
    /// plus the hysteresis (rule 14), each rounded on its own.</summary>
    internal static int EntersWaterAtMm(int visibleDepthMm, TerraformingParameters parameters) =>
        visibleDepthMm + Millimetres(parameters.UnderwaterHysteresisM);

    internal static int Millimetres(double metres) => (int)Math.Round(metres * MillimetresPerMetre);

    private int RowOf(StockpileId id) =>
        _table.TryGetRow(id, out var row)
            ? row
            : throw new KeyNotFoundException($"There is no stockpile {id.Value}.");
}
