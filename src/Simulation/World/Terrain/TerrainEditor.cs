using System;
using System.Collections.Immutable;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Water;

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
        switch (edit.Kind)
        {
            case TerrainEditKind.Excavation:
                grid.Dig(InCanonicalOrder(edit.Cells), tally);
                break;
            case TerrainEditKind.Fill:
                Lay(edit, InCanonicalOrder(edit.Cells), tally);
                break;
            case TerrainEditKind.ObstacleRise:
                grid.SetRises(InCanonicalOrder(edit.Cells));
                break;
            case TerrainEditKind.ChannelPlacement:
                grid.SetChannels(InCanonicalOrder(edit.Channels));
                break;
            case TerrainEditKind.ChannelRemoval:
                grid.RemoveChannels(InCanonicalOrder(edit.Faces));
                break;
            case TerrainEditKind.WalkingClosure:
                grid.SetNoWalking(InCanonicalOrder(edit.OccupancyCells), isClosed: true);
                break;
            case TerrainEditKind.WalkingOpening:
                grid.SetNoWalking(InCanonicalOrder(edit.OccupancyCells), isClosed: false);
                break;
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

    private static FaceChannelRow[] InCanonicalOrder(ReadOnlyMemory<FaceChannelRow> channels)
    {
        var sorted = channels.ToArray();
        Array.Sort(sorted, (left, right) => left.Face.Value.CompareTo(right.Face.Value));

        return sorted;
    }

    private static FaceIndex[] InCanonicalOrder(ReadOnlyMemory<FaceIndex> faces)
    {
        var sorted = faces.ToArray();
        Array.Sort(sorted, (left, right) => left.Value.CompareTo(right.Value));

        return sorted;
    }

    private static CellIndex[] InCanonicalOrder(ReadOnlyMemory<CellIndex> cells)
    {
        var sorted = cells.ToArray();
        Array.Sort(sorted, (left, right) => left.Value.CompareTo(right.Value));

        return sorted;
    }

    private ReasonCode ReasonToRefuse(in TerrainEdit edit) => edit.Kind switch
    {
        TerrainEditKind.ChannelPlacement => ReasonToRefuseChannels(InCanonicalOrder(edit.Channels)),
        TerrainEditKind.ChannelRemoval => ReasonToRefuseRemoval(InCanonicalOrder(edit.Faces)),
        TerrainEditKind.WalkingClosure or TerrainEditKind.WalkingOpening =>
            ReasonToRefuseOccupancy(InCanonicalOrder(edit.OccupancyCells)),
        _ => ReasonToRefuseCells(edit),
    };

    private ReasonCode ReasonToRefuseOccupancy(CellIndex[] cells)
    {
        for (var i = 0; i < cells.Length; i++)
        {
            if (i > 0 && cells[i - 1] == cells[i])
            {
                return TerrainEditReasons.RepeatedCell;
            }

            if (cells[i].Value >= grid.Shape.CellCount)
            {
                return TerrainEditReasons.OffMap;
            }
        }

        return ReasonCode.None;
    }

    private ReasonCode ReasonToRefuseChannels(FaceChannelRow[] channels)
    {
        for (var i = 0; i < channels.Length; i++)
        {
            // A repeated face is told from its first row, so that the arrival order does not change the reason.
            var isRepeated = i + 1 < channels.Length && channels[i + 1].Face == channels[i].Face;
            var reason = ReasonToRefuse(channels[i].Face, isRepeated);
            if (reason != ReasonCode.None)
            {
                return reason;
            }

            if (!IsWellFormed(channels[i]) || !FitsTheGpuRecord(channels[i]) || IsIntakeWithoutHollow(channels[i]))
            {
                return TerrainEditReasons.InvalidChannel;
            }
        }

        return ReasonCode.None;
    }

    // The water must be the same on the GPU and on the twin (ADR-0020 D3), so neither gets what the record of the
    // GPU cannot hold. The ditch is deepest in the higher cell, down to a bed told from the lower one.
    private bool FitsTheGpuRecord(in FaceChannelRow channel)
    {
        var (owner, neighbour) = grid.CellsOf(channel.Face);
        var step = Math.Abs((long)grid.Effective(owner).Units - grid.Effective(neighbour).Units);

        return channel.WidthCm <= GpuChannelRecords.MaxWidthCm
            && channel.LengthMm <= GpuChannelRecords.MaxLengthMm
            && channel.BedUnits >= GpuChannelRecords.MinBedUnits
            && step + channel.BedUnits <= GpuChannelRecords.MaxDitchDepthUnits;
    }

    // At the same elevation there is no hollow to take water from, so no side is the land one.
    private bool IsIntakeWithoutHollow(in FaceChannelRow channel)
    {
        if (!channel.IsIntake)
        {
            return false;
        }

        var (owner, neighbour) = grid.CellsOf(channel.Face);

        return grid.Surface(owner) == grid.Surface(neighbour);
    }

    private ReasonCode ReasonToRefuseRemoval(FaceIndex[] faces)
    {
        for (var i = 0; i < faces.Length; i++)
        {
            var reason = ReasonToRefuse(faces[i], i + 1 < faces.Length && faces[i + 1] == faces[i]);
            if (reason != ReasonCode.None)
            {
                return reason;
            }
        }

        return ReasonCode.None;
    }

    private ReasonCode ReasonToRefuse(FaceIndex face, bool isRepeated)
    {
        if (isRepeated)
        {
            return TerrainEditReasons.RepeatedFace;
        }

        return grid.Separates(face) ? ReasonCode.None : TerrainEditReasons.OffMap;
    }

    private static bool IsWellFormed(in FaceChannelRow channel)
    {
        // Openings are thousandths (ADR-0020 D1), so this is fully open.
        const int fullyOpen = 1000;

        return channel.WidthCm > 0
            && channel.LengthMm >= ChannelQuantisation.MinLengthMm
            && channel.OpeningPermille <= fullyOpen;
    }

    private ReasonCode ReasonToRefuseCells(in TerrainEdit edit)
    {
        if (edit.Kind == TerrainEditKind.Fill && edit.Substrate >= grid.SubstrateCount)
        {
            return TerrainEditReasons.UnknownSubstrate;
        }

        var cells = InCanonicalOrder(edit.Cells);
        for (var i = 0; i < cells.Length; i++)
        {
            var isRepeated = i > 0 && cells[i - 1].Cell == cells[i].Cell;
            var reason = isRepeated ? TerrainEditReasons.RepeatedCell : ReasonToRefuse(cells[i], edit.Kind);
            if (reason != ReasonCode.None)
            {
                return reason;
            }
        }

        return ReasonCode.None;
    }

    private ReasonCode ReasonToRefuse(CellThickness change, TerrainEditKind kind)
    {
        var (cell, units) = change;
        if (cell.Value >= grid.Shape.CellCount)
        {
            return TerrainEditReasons.OffMap;
        }

        return kind == TerrainEditKind.ObstacleRise
            ? ReasonToRefuseRise(cell, units)
            : ReasonToRefuseMove(cell, units, kind == TerrainEditKind.Fill);
    }

    // A rise leaves the ground as it is, so the cell of a ditch takes one: who may build there is for the
    // owner of the obstacle to say.
    private ReasonCode ReasonToRefuseRise(CellIndex cell, int rise)
    {
        if (rise < 0)
        {
            return TerrainEditReasons.RiseNegative;
        }

        return FitsAnElevation((long)grid.Surface(cell).Units + rise)
            ? ReasonCode.None
            : TerrainEditReasons.ElevationOutOfRange;
    }

    private ReasonCode ReasonToRefuseMove(CellIndex cell, int units, bool isFill)
    {
        if (units <= 0)
        {
            return TerrainEditReasons.ThicknessNotPositive;
        }

        // The cell a ditch takes up and the columns on both sides of it are locked (N1).
        if (grid.Occupancy(cell).HasFlag(CellOccupancy.ChannelCell) || grid.IsColumnLocked(cell))
        {
            return TerrainEditReasons.CellBlocked;
        }

        var moved = isFill ? (long)units : -(long)units;

        // The rise stays on top: the effective elevation has to fit as well as the surface.
        return FitsAnElevation(grid.Surface(cell).Units + moved) && FitsAnElevation(grid.Effective(cell).Units + moved)
            ? ReasonCode.None
            : TerrainEditReasons.ElevationOutOfRange;
    }

    private static bool FitsAnElevation(long units) => units is >= int.MinValue and <= int.MaxValue;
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
