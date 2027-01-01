using System;
using TheGrass.Simulation.Entities;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>The channel of a face (ADR-0008 D4, ADR-0020 D1): there is one while its row exists, shut or not.
/// </summary>
/// <param name="Face">The face it runs along.</param>
/// <param name="WidthCm">Width of its ditch; the opening does not change it.</param>
/// <param name="BedUnits">Bed below the elevation of the face, in units of <see cref="Elevation"/>.</param>
/// <param name="LengthMm">Its share of the length of the stroke.</param>
/// <param name="OpeningPermille">How open it is, in thousandths; 0 is shut.</param>
/// <param name="IsConduit">One of the two faces of a conduit under a wall.</param>
/// <param name="IsIntake">The face through which a ditch takes water. Its lower cell is the hollow it takes it
/// from, so the channel takes up the higher one, which is land.</param>
public readonly record struct FaceChannelRow(
    FaceIndex Face, ushort WidthCm, int BedUnits, ushort LengthMm, ushort OpeningPermille, bool IsConduit,
    bool IsIntake = false);

/// <summary>
/// The channels of the map: a sparse table with at most one row per face, sorted by face (ADR-0008 D4 and D9),
/// and the arithmetic between a face and the two cells it separates.
/// </summary>
internal sealed class FaceChannels(GridShape shape)
{
    private const int FacesAroundACell = 4;

    // The face of every row apart for the searches, and its owner cell for the reads by chunk.
    private readonly ColumnStorage<int> _faces = new();
    private readonly ColumnStorage<int> _cells = new();
    private readonly ColumnStorage<FaceChannelRow> _rows = new();

    public bool TryGet(FaceIndex face, out FaceChannelRow channel)
    {
        var exists = TryFind(face, out var at);
        channel = exists ? _rows[at] : default;

        return exists;
    }

    /// <returns>False if the face already had that very channel.</returns>
    public bool Set(FaceChannelRow channel)
    {
        if (TryFind(channel.Face, out var at))
        {
            if (_rows[at] == channel)
            {
                return false;
            }

            _rows[at] = channel;

            return true;
        }

        _faces.ReserveRow();
        _cells.ReserveRow();
        _rows.ReserveRow();
        _faces.InsertAt(at, channel.Face.Value);
        _cells.InsertAt(at, GridShape.CellOwning(channel.Face).Value);
        _rows.InsertAt(at, channel);

        return true;
    }

    /// <returns>False if the face had no channel.</returns>
    public bool Remove(FaceIndex face)
    {
        if (!TryFind(face, out var at))
        {
            return false;
        }

        _faces.RemoveRange(at, 1);
        _cells.RemoveRange(at, 1);
        _rows.RemoveRange(at, 1);

        return true;
    }

    /// <summary>Every row, by face.</summary>
    public ReadOnlySpan<FaceChannelRow> All => _rows.Values;

    public ChunkRows<FaceChannelRow> In(TerrainChunk chunk) => new(_cells.Values, _rows.Values, shape, chunk);

    /// <summary>Whether one of the four faces of the cell has a channel (N1).</summary>
    public bool Locks(CellIndex cell) => FindAround(cell, stackalloc FaceIndex[FacesAroundACell]) > 0;

    /// <summary>Whether some channel around the cell takes it up: a channel takes the lower of its two cells,
    /// and at the same elevation that of the lower index (N1); an intake takes the higher one.</summary>
    public bool TakesUp(CellIndex cell, ReadOnlySpan<int> surface)
    {
        Span<FaceIndex> faces = stackalloc FaceIndex[FacesAroundACell];
        var count = FindAround(cell, faces);
        foreach (var face in faces[..count])
        {
            var (owner, neighbour) = CellsOf(face);
            var lower = surface[neighbour.Value] < surface[owner.Value] ? neighbour : owner;
            var higher = lower == owner ? neighbour : owner;
            if (cell == (IsIntake(face) ? higher : lower))
            {
                return true;
            }
        }

        return false;
    }

    private bool IsIntake(FaceIndex face) => TryFind(face, out var at) && _rows[at].IsIntake;

    /// <summary>Whether the face is on the map and has a cell on both sides.</summary>
    public bool Separates(FaceIndex face)
    {
        if (face.Value >= shape.FaceCount)
        {
            return false;
        }

        var position = shape.CellAt(GridShape.CellOwning(face));

        return IsEast(face) ? position.X < shape.WidthCells - 1 : position.Z < shape.HeightCells - 1;
    }

    /// <summary>The two cells of a face that <see cref="Separates"/>, the lower index first.</summary>
    public (CellIndex Owner, CellIndex Neighbour) CellsOf(FaceIndex face)
    {
        var owner = GridShape.CellOwning(face);

        return (owner, new CellIndex(owner.Value + (IsEast(face) ? 1 : shape.WidthCells)));
    }

    private bool IsEast(FaceIndex face) => face == shape.EastFace(GridShape.CellOwning(face));

    // The faces of the cell that have a channel: its own two and one of the west and of the north neighbour.
    private int FindAround(CellIndex cell, Span<FaceIndex> found)
    {
        var position = shape.CellAt(cell);
        var count = 0;
        Keep(shape.EastFace(cell), found, ref count);
        Keep(shape.SouthFace(cell), found, ref count);
        if (position.X > 0)
        {
            Keep(shape.EastFace(new CellIndex(cell.Value - 1)), found, ref count);
        }

        if (position.Z > 0)
        {
            Keep(shape.SouthFace(new CellIndex(cell.Value - shape.WidthCells)), found, ref count);
        }

        return count;
    }

    private void Keep(FaceIndex face, Span<FaceIndex> found, ref int count)
    {
        if (TryFind(face, out _))
        {
            found[count++] = face;
        }
    }

    // Where the row of the face is, or where it would go.
    private bool TryFind(FaceIndex face, out int at)
    {
        at = SortedKeys.FirstAtLeast(_faces.Values, face.Value);

        return at < _faces.Count && _faces[at] == face.Value;
    }
}
