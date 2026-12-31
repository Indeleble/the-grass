using System;
using System.Collections.Generic;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>
/// The movement through the faces in one substep. Each cell owns its east and its south face: their flows and
/// remainders go to the state being written and the units that cross them to <paramref name="units"/>.
/// </summary>
/// <remarks>
/// The hottest loop of the twin (D90, montaje 018: four fifths of a step of the valley). A face is tested for a film
/// before any of its old flows is read, as most faces of an active chunk are dry; the cells of a chunk are visited
/// here rather than through a delegate per cell. Only a chunk with a ditch near looks for ditches and channels
/// (ADR-0020 D3): the others run the same code as before there were any.
/// </remarks>
/// <param name="bed">The effective bed of every cell, in water units of depth; its owner may edit it.</param>
/// <param name="units">One entry per face, positive towards the east or the south: all that crosses it.</param>
/// <param name="ditches">The ditches of the cells; its owner keeps them up to date.</param>
/// <param name="channels">The channel of every face that has one; its owner edits it.</param>
internal sealed class FaceMoves(
    GridShape shape, long[] bed, int[] units, DitchCells ditches, IReadOnlyDictionary<int, ChannelFace> channels)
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
        var ditched = ditches.IsMarked(chunk);
        for (var row = 0; row < side; row++)
        {
            for (var column = 0; column < side; column++)
            {
                var cell = first + (row * width) + column;
                if (ditched)
                {
                    MoveDitchedFaces(cell, flux, current, next);
                }
                else
                {
                    MoveFaces(cell, flux, current, next);
                }
            }
        }
    }

    private void MoveFaces(int cell, SurfaceFlux flux, WaterState current, WaterState next)
    {
        var east = EastOf(cell);
        var south = SouthOf(cell);
        var here = Side(cell, current);
        var eastMove = east == Border ? default : MoveFace(cell, East, east, here, Side(east, current), flux, current);
        var southMove = south == Border
            ? default
            : MoveFace(cell, South, south, here, Side(south, current), flux, current);

        Store(new FaceIndex(cell * 2), eastMove, next);
        Store(new FaceIndex((cell * 2) + 1), southMove, next);
    }

    private void MoveDitchedFaces(int cell, SurfaceFlux flux, WaterState current, WaterState next)
    {
        var here = DitchedSide(cell, current);
        MoveDitchedFace(cell, East, EastOf(cell), here, flux, current, next);
        MoveDitchedFace(cell, South, SouthOf(cell), here, flux, current, next);
    }

    private void MoveDitchedFace(
        int cell, int direction, int neighbour, in FaceSide here, SurfaceFlux flux, WaterState current,
        WaterState next)
    {
        var face = new FaceIndex((cell * 2) + direction);
        var hasChannel = channels.TryGetValue(face.Value, out var channel);
        var sheet = default(FaceMove);
        var along = default(FaceMove);
        if (neighbour != Border)
        {
            var there = DitchedSide(neighbour, current);
            if (hasChannel && ChannelFlux.Carries(channel))
            {
                var memory = Memory(cell, neighbour, direction, here, there, current);
                var inChannel = new FaceMemory(current.ChannelFlowAt(face), 0, current.ChannelRemainderAt(face));
                (sheet, along) = ChannelFlux.Move(flux, here, there, channel, memory, inChannel);
            }
            else
            {
                sheet = MoveFace(cell, direction, neighbour, here, there, flux, current);
            }
        }

        Store(face, sheet, next);
        if (hasChannel)
        {
            units[face.Value] += along.Units;
            next.SetChannelFlow(face, along.Flow);
            next.SetChannelRemainder(face, along.Remainder);
        }
    }

    private int EastOf(int cell) => (cell % shape.WidthCells) + 1 < shape.WidthCells ? cell + 1 : Border;

    private int SouthOf(int cell) =>
        (cell / shape.WidthCells) + 1 < shape.HeightCells ? cell + shape.WidthCells : Border;

    // Seven parameters in the hot loop: what a field would carry is per substep, and the partitions share the fields.
    private FaceMove MoveFace(
        int cell, int direction, int neighbour, in FaceSide here, in FaceSide there, SurfaceFlux flux,
        WaterState current)
    {
        var depthUnits = SurfaceFlux.DepthUnits(here, there);
        if (flux.IsFilm(depthUnits))
        {
            return default;
        }

        return flux.MoveSheet(here, there, Memory(cell, neighbour, direction, here, there, current), depthUnits);
    }

    private FaceMemory Memory(
        int cell, int neighbour, int direction, in FaceSide here, in FaceSide there, WaterState current)
    {
        var face = new FaceIndex((cell * 2) + direction);

        return new FaceMemory(
            current.FlowAt(face), NeighbourFlow(cell, neighbour, direction, here, there, current),
            current.RemainderAt(face));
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

    // The surface of a cell with a ditch is that of its ditch, for its four faces (ADR-0020 D1). The water in the ditch
    // leaves only along its channels, which share it; that over the ground, through the four faces, as without a ditch.
    // Together they never take more than the cell holds, and nothing jumps when the water comes over the ground.
    private FaceSide DitchedSide(int cell, WaterState current)
    {
        if (!ditches.TryGet(new CellIndex(cell), out var ditch))
        {
            return Side(cell, current);
        }

        var water = current.WaterAt(new CellIndex(cell));

        var surface = DitchLevel.Surface(bed[cell], water, ditch);
        if (ditch.Carriers == 0)
        {
            return new FaceSide(surface, bed[cell], water);
        }

        var inTheDitch = (int)Math.Min(water, DitchLevel.Capacity(bed[cell], ditch));
        var over = water - inTheDitch;

        return new FaceSide(
            surface, bed[cell], over, (inTheDitch / ditch.Carriers) + (over / WaterKernelCoefficients.DonorShare));
    }

    // The flow the θ diffusion mixes with the old one of the face. It evens out what the two cells of the face gain or
    // lose: each neighbour face counts with what its cell sends sideways, so a river that turns is not held back, as
    // its cells neither gain nor lose. At a border, its own flow.
    private double NeighbourFlow(
        int cell, int other, int direction, in FaceSide here, in FaceSide there, WaterState current)
    {
        var own = current.FlowAt(new FaceIndex((cell * 2) + direction));
        var width = shape.WidthCells;
        var stride = direction == East ? 1 : width;
        var along = direction == East ? cell % width : cell / width;
        var length = direction == East ? width : shape.HeightCells;

        var before = along > 0
            ? current.FlowAt(new FaceIndex(((cell - stride) * 2) + direction)) - LeavingSideways(cell, direction, current)
            : own;
        var after = along + 2 < length
            ? current.FlowAt(new FaceIndex((other * 2) + direction)) + LeavingSideways(other, direction, current)
            : own;
        var push = (0.5 * (before + after)) - own;

        return PushesUpABank(push, here, there) ? own : own + push;
    }

    // What leaves a cell through its two faces across a direction, less what comes in.
    private double LeavingSideways(int cell, int direction, WaterState current)
    {
        var across = East + South - direction;
        var width = shape.WidthCells;
        var isFirst = across == East ? cell % width == 0 : cell < width;
        var previous = cell - (across == East ? 1 : width);
        var entering = isFirst ? 0 : current.FlowAt(new FaceIndex((previous * 2) + across));

        return current.FlowAt(new FaceIndex((cell * 2) + across)) - entering;
    }

    // The diffusion never takes water out of a cell whose surface is not above the bed of the other.
    private static bool PushesUpABank(double push, in FaceSide here, in FaceSide there) =>
        push > 0 ? here.Surface <= there.Bed : there.Surface <= here.Bed;
}
