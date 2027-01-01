using System;
using System.Collections.Generic;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>The ditch of a cell (ADR-0020 D1): derived from its faces with channel, never state.</summary>
/// <param name="Floor">The lowest bed of its faces, never above the cell, as an absolute elevation in water units of
/// depth. Above the cell there is no ditch to fill: the hollow that a mouth opens into holds its water as before.
/// </param>
/// <param name="AreaCm2">Its surface in plan: half of what its faces cover, or all of its only face. The open faces
/// (obras hidráulicas 046) only count in a cell that has no other. Never more than the cell.</param>
/// <param name="Carriers">Through how many of its faces water goes along a channel: not through a shut gate, nor on
/// the border of the map.</param>
internal readonly record struct DitchCell(long Floor, long AreaCm2, int Carriers = 0);

/// <summary>
/// The ditches of the map and the chunks that have one near (ADR-0020 D1 and D3), kept up to date with each edit of a
/// channel or of the bed: only the cells touched are derived again.
/// </summary>
/// <param name="bed">The effective bed of every cell, in water units of depth; its owner may edit it.</param>
/// <param name="channels">The channel of every face that has one; its owner edits it.</param>
/// <param name="onCell">Told every cell derived again, whether or not its ditch changes.</param>
/// <param name="onMark">Told every chunk whose mark changes.</param>
internal sealed class DitchCells(
    GridShape shape, long[] bed, IReadOnlyDictionary<int, ChannelFace> channels, Action<int>? onCell = null,
    Action<int>? onMark = null)
{
    // Not a design value: the longest link between cells, that of a conduit under a wall (ADR-0020 D3).
    private const int MarkReachCells = 2;

    /// <summary>The most that <see cref="FacesAround"/> writes.</summary>
    internal const int FacesAroundACell = 4;

    // Only looked up by cell, never walked: its order does not matter.
    private readonly Dictionary<int, DitchCell> _cells = [];

    // How many cells with a ditch each chunk has near.
    private readonly int[] _near = new int[shape.ChunkCount];

    public bool TryGet(CellIndex cell, out DitchCell ditch) => _cells.TryGetValue(cell.Value, out ditch);

    public bool IsMarked(int chunk) => _near[chunk] > 0;

    public void Clear()
    {
        _cells.Clear();
        Array.Clear(_near);
    }

    /// <summary>After the channel of a face has changed, appeared or gone.</summary>
    public void UpdateFace(FaceIndex face)
    {
        Update(face.Value / 2);
        if (TryGetNeighbour(shape, face.Value, out var neighbour))
        {
            Update(neighbour);
        }
    }

    /// <summary>After the bed of a cell has changed: it moves the elevation of its faces, shared with its
    /// neighbours.</summary>
    public void UpdateBed(CellIndex cell)
    {
        if (channels.Count == 0)
        {
            return;
        }

        Span<int> faces = stackalloc int[FacesAroundACell];
        var count = FacesAround(shape, cell.Value, faces);
        foreach (var face in faces[..count])
        {
            UpdateFace(new FaceIndex(face));
        }
    }

    private void Update(int cell)
    {
        onCell?.Invoke(cell);
        Span<int> faces = stackalloc int[FacesAroundACell];
        var count = FacesAround(shape, cell, faces);
        var (area, used) = Covered(faces[..count], open: false);
        if (used == 0)
        {
            (area, used) = Covered(faces[..count], open: true);
        }

        if (used == 0)
        {
            if (_cells.Remove(cell))
            {
                Mark(cell, -1);
            }

            return;
        }

        if (!_cells.ContainsKey(cell))
        {
            Mark(cell, 1);
        }

        // A weaving stroke gives its faces more length than there is room for in the cell.
        var plan = Math.Min(used == 1 ? area : area / 2, DitchLevel.CellAreaCm2);
        _cells[cell] = new DitchCell(FloorOf(cell, faces[..count]), plan, CarriersOf(faces[..count]));
    }

    // The lowest bed of the faces around a cell, never above it.
    private long FloorOf(int cell, ReadOnlySpan<int> faces)
    {
        var floor = bed[cell];
        foreach (var face in faces)
        {
            if (channels.TryGetValue(face, out var channel))
            {
                floor = Math.Min(floor, FloorOf(face, channel));
            }
        }

        return floor;
    }

    private int CarriersOf(ReadOnlySpan<int> faces)
    {
        var carriers = 0;
        foreach (var face in faces)
        {
            if (channels.TryGetValue(face, out var channel) && ChannelFlux.Carries(channel)
                && TryGetNeighbour(shape, face, out _))
            {
                carriers++;
            }
        }

        return carriers;
    }

    // What the canals of the grid around a cell cover in plan, or what its open faces do, and how many they are.
    private (long AreaCm2, int Faces) Covered(ReadOnlySpan<int> faces, bool open)
    {
        var area = 0L;
        var used = 0;
        foreach (var face in faces)
        {
            if (channels.TryGetValue(face, out var channel) && channel.IsOpenEnd == open)
            {
                area += (long)channel.WidthCm * channel.LengthCm;
                used++;
            }
        }

        return (area, used);
    }

    // The elevation of a face is the lower of its two cells; on the border of the map, that of its only one.
    private long FloorOf(int face, in ChannelFace channel)
    {
        var cell = face / 2;
        var elevation =
            TryGetNeighbour(shape, face, out var neighbour) ? Math.Min(bed[cell], bed[neighbour]) : bed[cell];

        return elevation - (channel.BedUnits * WaterKernelCoefficients.UnitsPerElevationUnit);
    }

    // The cell on the other side of the face from the one that owns it; false on the border of the map.
    internal static bool TryGetNeighbour(GridShape shape, int face, out int neighbour)
    {
        var cell = face / 2;
        var width = shape.WidthCells;
        var isEast = face % 2 == 0;
        neighbour = cell + (isEast ? 1 : width);

        return isEast ? (cell % width) + 1 < width : (cell / width) + 1 < shape.HeightCells;
    }

    /// <summary>Its own two faces, the east one of the west neighbour and the south one of the north neighbour.
    /// </summary>
    internal static int FacesAround(GridShape shape, int cell, Span<int> faces)
    {
        var width = shape.WidthCells;
        var count = 0;
        faces[count++] = cell * 2;
        faces[count++] = (cell * 2) + 1;
        if (cell % width > 0)
        {
            faces[count++] = (cell - 1) * 2;
        }

        if (cell >= width)
        {
            faces[count++] = ((cell - width) * 2) + 1;
        }

        return count;
    }

    // The chunks with a cell at MarkReachCells or less, diagonals included.
    private void Mark(int cell, int change)
    {
        var side = shape.ChunkSideCells;
        var x = cell % shape.WidthCells;
        var z = cell / shape.WidthCells;
        var lastColumn = Math.Min(shape.WidthCells - 1, x + MarkReachCells) / side;
        var lastRow = Math.Min(shape.HeightCells - 1, z + MarkReachCells) / side;
        for (var row = Math.Max(0, z - MarkReachCells) / side; row <= lastRow; row++)
        {
            for (var column = Math.Max(0, x - MarkReachCells) / side; column <= lastColumn; column++)
            {
                var chunk = (row * shape.ChunksX) + column;
                var wasMarked = IsMarked(chunk);
                _near[chunk] += change;
                if (IsMarked(chunk) != wasMarked)
                {
                    onMark?.Invoke(chunk);
                }
            }
        }
    }
}
