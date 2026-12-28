using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>
/// The movement through the faces in one substep. Each cell owns its east and its south face: their flows and
/// remainders go to the state being written and the units that cross them to <paramref name="units"/>.
/// </summary>
/// <remarks>
/// The hottest loop of the twin (D90, montaje 018: four fifths of a step of the valley). A face is tested for a film
/// before any of its old flows is read, as most faces of an active chunk are dry; the cells of a chunk are visited
/// here rather than through a delegate per cell.
/// </remarks>
/// <param name="bed">The effective bed of every cell, in water units of depth; its owner may edit it.</param>
/// <param name="units">One entry per face, positive towards the east or the south.</param>
internal sealed class FaceMoves(GridShape shape, long[] bed, int[] units)
{
    private const int East = 0;
    private const int South = 1;

    // No neighbour: the face is on the border of the map.
    private const int Border = -1;

    public void MoveChunk(int chunk, SurfaceFlux flux, WaterState current, WaterState next)
    {
        var side = shape.ChunkSideCells;
        var width = shape.WidthCells;
        var first = shape.FirstCellOf(chunk);
        for (var row = 0; row < side; row++)
        {
            for (var column = 0; column < side; column++)
            {
                MoveFaces(first + (row * width) + column, flux, current, next);
            }
        }
    }

    private void MoveFaces(int cell, SurfaceFlux flux, WaterState current, WaterState next)
    {
        var width = shape.WidthCells;
        var east = (cell % width) + 1 < width ? cell + 1 : Border;
        var south = (cell / width) + 1 < shape.HeightCells ? cell + width : Border;
        var here = Side(cell, current);

        Store(new FaceIndex(cell * 2), MoveFace(cell, East, east, here, flux, current), next);
        Store(new FaceIndex((cell * 2) + 1), MoveFace(cell, South, south, here, flux, current), next);
    }

    // Six parameters in the hot loop: what a field would carry is per substep, and the partitions share the fields.
    private FaceMove MoveFace(int cell, int direction, int neighbour, in FaceSide here, SurfaceFlux flux, WaterState current)
    {
        if (neighbour == Border)
        {
            return default;
        }

        var there = Side(neighbour, current);
        var depthUnits = SurfaceFlux.DepthUnits(here, there);
        if (flux.IsFilm(depthUnits))
        {
            return default;
        }

        var face = new FaceIndex((cell * 2) + direction);
        var memory = new FaceMemory(
            current.FlowAt(face), NeighbourFlow(cell, direction, here, there, depthUnits, current), current.RemainderAt(face));

        return flux.MoveSheet(here, there, memory, depthUnits);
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

    // The mean old flow of the faces before and after this one in the same direction, each as far as its sheet is like
    // the one of this face; at a border, its own.
    private double NeighbourFlow(
        int cell, int direction, in FaceSide here, in FaceSide there, long depthUnits, WaterState current)
    {
        var own = current.FlowAt(new FaceIndex((cell * 2) + direction));
        var width = shape.WidthCells;
        var stride = direction == East ? 1 : width;
        var along = direction == East ? cell % width : cell / width;
        var length = direction == East ? width : shape.HeightCells;

        var before = own;
        if (along > 0)
        {
            var flow = current.FlowAt(new FaceIndex(((cell - stride) * 2) + direction));
            before = Mixed(own, flow, SurfaceFlux.DepthUnits(Side(cell - stride, current), here), depthUnits);
        }

        var after = own;
        if (along + 2 < length)
        {
            var other = cell + stride;
            var flow = current.FlowAt(new FaceIndex((other * 2) + direction));
            after = Mixed(own, flow, SurfaceFlux.DepthUnits(there, Side(other + stride, current)), depthUnits);
        }

        return 0.5 * (before + after);
    }

    // The flow of a neighbour face with the sheet neighbourUnits, seen from a face with the sheet ownUnits: whole
    // between sheets alike, a small part from a shallower one and nothing from a deeper one.
    private static double Mixed(double own, double flow, long neighbourUnits, long ownUnits)
    {
        const int Ratio = WaterKernelCoefficients.AlikeSheetRatio;
        if (neighbourUnits > ownUnits * Ratio)
        {
            return own;
        }

        return neighbourUnits * Ratio >= ownUnits
            ? flow
            : own + (WaterKernelCoefficients.ShallowerSheetWeight * (flow - own));
    }
}
