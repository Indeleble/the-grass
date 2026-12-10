using System;
using System.Collections.Immutable;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>The edits of a <see cref="TerrainGrid"/>. An edit is refused or applied as a whole, and its
/// cells are walked by index whatever the order they arrive in (ADR-0008 D7).</summary>
public sealed class TerrainEditor(TerrainGrid grid) : ITerrainEditor
{
    public bool CanApply(in TerrainEdit edit, out ReasonCode reason)
    {
        reason = ReasonToRefuse(edit);

        return reason == ReasonCode.None;
    }

    public ImmutableArray<MaterialVolume> Apply(in TerrainEdit edit)
    {
        var tally = new MaterialTally();
        var cells = InCanonicalOrder(edit.Cells);
        if (edit.IsFill)
        {
            Lay(edit, cells, tally);
        }
        else
        {
            grid.Dig(cells, tally);
        }

        return tally.ToVolumes();
    }

    private void Lay(in TerrainEdit edit, CellThickness[] cells, MaterialTally tally)
    {
        var laid = new FillStratumRow[cells.Length];
        for (var i = 0; i < cells.Length; i++)
        {
            laid[i] = new FillStratumRow(cells[i].Cell, edit.Substrate, cells[i].Units, edit.HasSoil);
            tally.Add(edit.Substrate, edit.HasSoil, cells[i].Units);
        }

        grid.Lay(laid);
    }

    private static CellThickness[] InCanonicalOrder(ReadOnlyMemory<CellThickness> cells)
    {
        var sorted = cells.ToArray();

        // By thickness too, so that a repeated cell is read the same way in any arrival order.
        Array.Sort(sorted, (left, right) =>
            (left.Cell.Value, left.Units).CompareTo((right.Cell.Value, right.Units)));

        return sorted;
    }

    private ReasonCode ReasonToRefuse(in TerrainEdit edit)
    {
        if (edit.IsFill && edit.Substrate >= grid.SubstrateCount)
        {
            return TerrainEditReasons.UnknownSubstrate;
        }

        var cells = InCanonicalOrder(edit.Cells);
        for (var i = 0; i < cells.Length; i++)
        {
            var isRepeated = i > 0 && cells[i - 1].Cell == cells[i].Cell;
            var reason = isRepeated ? TerrainEditReasons.RepeatedCell : ReasonToRefuse(cells[i], edit.IsFill);
            if (reason != ReasonCode.None)
            {
                return reason;
            }
        }

        return ReasonCode.None;
    }

    private ReasonCode ReasonToRefuse(CellThickness change, bool isFill)
    {
        var (cell, units) = change;
        if (cell.Value >= grid.Shape.CellCount)
        {
            return TerrainEditReasons.OffMap;
        }

        if (units <= 0)
        {
            return TerrainEditReasons.ThicknessNotPositive;
        }

        // The cell of a ditch is locked (N1).
        if (grid.Occupancy(cell).HasFlag(CellOccupancy.ChannelCell))
        {
            return TerrainEditReasons.CellBlocked;
        }

        var surface = grid.Surface(cell).Units + (isFill ? (long)units : -(long)units);

        return surface is < int.MinValue or > int.MaxValue
            ? TerrainEditReasons.ElevationOutOfRange
            : ReasonCode.None;
    }
}

/// <summary>The volume of each material an edit moves, in a fixed order: substrate and then soil.</summary>
internal sealed class MaterialTally
{
    // A universal conversion over the technical constants of ADR-0008 D1 and D2: a unit of elevation is
    // 0.1 mm, so over the area of a cell it holds 400 cm3.
    private const int ElevationUnitsPerCm = 100;
    private const int MmPerCm = 10;
    private const long CubicCentimetresPerUnit =
        (long)(GridResolve.CellSizeMm / MmPerCm) * (GridResolve.CellSizeMm / MmPerCm) / ElevationUnitsPerCm;

    private const int SoilStates = 2;

    private readonly long[] _units = new long[(byte.MaxValue + 1) * SoilStates];

    public void Add(byte substrate, bool hasSoil, int units) =>
        _units[(substrate * SoilStates) + (hasSoil ? 1 : 0)] += units;

    public ImmutableArray<MaterialVolume> ToVolumes()
    {
        var volumes = ImmutableArray.CreateBuilder<MaterialVolume>();
        for (var material = 0; material < _units.Length; material++)
        {
            if (_units[material] != 0)
            {
                volumes.Add(new MaterialVolume(
                    (byte)(material / SoilStates),
                    material % SoilStates != 0,
                    new Volume(checked(_units[material] * CubicCentimetresPerUnit))));
            }
        }

        return volumes.ToImmutable();
    }
}
