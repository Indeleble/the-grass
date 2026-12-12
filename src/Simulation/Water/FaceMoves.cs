using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>
/// The movement through the faces in one substep. Each cell owns its east and its south face: their flows and
/// remainders go to the state being written and the units that cross them to <paramref name="units"/>.
/// </summary>
/// <param name="bed">The effective bed of every cell, in water units of depth; its owner may edit it.</param>
/// <param name="units">One entry per face, positive towards the east or the south.</param>
internal sealed class FaceMoves(GridShape shape, long[] bed, int[] units)
{
    public void MoveFaces(int cell, SurfaceFlux flux, WaterState current, WaterState next)
    {
        var width = shape.WidthCells;
        var east = (cell % width) + 1 < width ? cell + 1 : (int?)null;
        var south = (cell / width) + 1 < shape.HeightCells ? cell + width : (int?)null;

        Store(new FaceIndex(cell * 2), MoveFace(cell, 0, east, flux, current), next);
        Store(new FaceIndex((cell * 2) + 1), MoveFace(cell, 1, south, flux, current), next);
    }

    private FaceMove MoveFace(int cell, int direction, int? neighbour, SurfaceFlux flux, WaterState current)
    {
        if (neighbour is not int other)
        {
            return default;
        }

        var face = new FaceIndex((cell * 2) + direction);
        var memory = new FaceMemory(
            current.FlowAt(face), NeighbourFlow(cell, other, direction, current), current.RemainderAt(face));

        return flux.Move(Side(cell, current), Side(other, current), memory);
    }

    private void Store(FaceIndex face, FaceMove move, WaterState next)
    {
        units[face.Value] = move.Units;
        next.SetFlow(face, move.Flow);
        next.SetRemainder(face, move.Remainder);
    }

    private FaceSide Side(int cell, WaterState current)
    {
        var water = current.WaterAt(new CellIndex(cell));

        return new FaceSide(bed[cell] + water, bed[cell], water);
    }

    // The mean old flow of the faces before and after this one in the same direction; at a border, its own.
    private double NeighbourFlow(int cell, int other, int direction, WaterState current)
    {
        var own = current.FlowAt(new FaceIndex((cell * 2) + direction));
        var width = shape.WidthCells;
        var stride = direction == 0 ? 1 : width;
        var along = direction == 0 ? cell % width : cell / width;
        var length = direction == 0 ? width : shape.HeightCells;

        var before = along > 0 ? current.FlowAt(new FaceIndex(((cell - stride) * 2) + direction)) : own;
        var after = along + 2 < length ? current.FlowAt(new FaceIndex((other * 2) + direction)) : own;

        return 0.5 * (before + after);
    }
}
