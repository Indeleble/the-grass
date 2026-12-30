using System;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>
/// The open faces of the ditches, out of the grid (obras hidráulicas 046, rule 3): a face without canal of the end
/// cell or of a corner of a ditch, beside ground below its bed. For the water it is one more canal; it is no work of
/// the grid, so it is derived and never saved.
/// </summary>
internal static class DitchOpenEnds
{
    private const int FacesAroundACell = 4;

    /// <summary>The open canal of a face that has none in the grid; null when it is shut.</summary>
    public static ChannelFace? Of(ITerrainReader terrain, FaceIndex face, int minLengthCm)
    {
        if (!DitchCells.TryGetNeighbour(terrain.Shape, face.Value, out var neighbour))
        {
            return null;
        }

        var owner = face.Value / 2;

        return From(terrain, owner, neighbour, minLengthCm) ?? From(terrain, neighbour, owner, minLengthCm);
    }

    // The face seen from a cell of a ditch towards the ground beyond it.
    private static ChannelFace? From(ITerrainReader terrain, int cell, int beyond, int minLengthCm)
    {
        Span<FaceChannelRow> around = stackalloc FaceChannelRow[FacesAroundACell];
        var rows = around[..CanalsAround(terrain, cell, around)];
        if (!CanOpen(terrain, cell, rows) || IsHoleOfAMouth(terrain, cell, rows))
        {
            return null;
        }

        var bed = BedOf(terrain, cell, rows);
        var ground = terrain.Effective(new CellIndex(beyond)).Units;
        if (ground >= bed)
        {
            return null;
        }

        // The ground beyond is the elevation of the face, the lower of its two cells: the bed stands above it.
        return ChannelQuantisation.Of(LowestFace(rows), minLengthCm) with
        {
            BedUnits = ground - bed,
            OpeningPermille = ChannelRecordFormat.FullyOpenPermille,
            IsConduit = false,
            IsOpenEnd = true,
        };
    }

    private static int CanalsAround(ITerrainReader terrain, int cell, Span<FaceChannelRow> rows)
    {
        Span<int> faces = stackalloc int[FacesAroundACell];
        var around = DitchCells.FacesAround(terrain.Shape, cell, faces);
        var count = 0;
        foreach (var face in faces[..around])
        {
            if (terrain.TryGetChannel(new FaceIndex(face), out var row))
            {
                rows[count++] = row;
            }
        }

        return count;
    }

    // An end, or a true corner: the steps the grid draws a diagonal or a curve with have a corner next to each other.
    private static bool CanOpen(ITerrainReader terrain, int cell, ReadOnlySpan<FaceChannelRow> rows)
    {
        if (rows.Length == 1)
        {
            return true;
        }

        if (!TurnsAtRightAngle(rows))
        {
            return false;
        }

        Span<FaceChannelRow> next = stackalloc FaceChannelRow[FacesAroundACell];
        foreach (var row in rows)
        {
            if (TryGetAcross(terrain.Shape, row.Face, cell, out var across)
                && TurnsAtRightAngle(next[..CanalsAround(terrain, across, next)]))
            {
                return false;
            }
        }

        return true;
    }

    // East faces are even and south faces odd: one of each is a right angle.
    private static bool TurnsAtRightAngle(ReadOnlySpan<FaceChannelRow> rows) =>
        rows.Length == 2 && rows[0].Face.Value % 2 != rows[1].Face.Value % 2;

    // The lower cell of the face of a mouth, as the grid tells the hollow from the land.
    private static bool IsHoleOfAMouth(ITerrainReader terrain, int cell, ReadOnlySpan<FaceChannelRow> rows)
    {
        foreach (var row in rows)
        {
            var owner = row.Face.Value / 2;
            if (row.IsIntake && DitchCells.TryGetNeighbour(terrain.Shape, row.Face.Value, out var neighbour))
            {
                var isNeighbourLower =
                    terrain.Surface(new CellIndex(neighbour)).Units < terrain.Surface(new CellIndex(owner)).Units;
                if (cell == (isNeighbourLower ? neighbour : owner))
                {
                    return true;
                }
            }
        }

        return false;
    }

    // As the floor of the ditch of the cell: the lowest bed of its canals, never above the cell.
    private static int BedOf(ITerrainReader terrain, int cell, ReadOnlySpan<FaceChannelRow> rows)
    {
        var bed = terrain.Effective(new CellIndex(cell)).Units;
        foreach (var row in rows)
        {
            var ground = terrain.Effective(GridShape.CellOwning(row.Face)).Units;
            if (DitchCells.TryGetNeighbour(terrain.Shape, row.Face.Value, out var neighbour))
            {
                ground = Math.Min(ground, terrain.Effective(new CellIndex(neighbour)).Units);
            }

            bed = Math.Min(bed, ground - row.BedUnits);
        }

        return bed;
    }

    private static FaceChannelRow LowestFace(ReadOnlySpan<FaceChannelRow> rows)
    {
        var lowest = rows[0];
        foreach (var row in rows[1..])
        {
            lowest = row.Face.Value < lowest.Face.Value ? row : lowest;
        }

        return lowest;
    }

    // The other cell of a face of a cell; false across the border of the map.
    private static bool TryGetAcross(GridShape shape, FaceIndex face, int cell, out int across)
    {
        var owner = face.Value / 2;
        var exists = DitchCells.TryGetNeighbour(shape, face.Value, out var neighbour);
        across = cell == owner ? neighbour : owner;

        return exists;
    }
}
