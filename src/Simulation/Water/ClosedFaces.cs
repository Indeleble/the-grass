using System;
using System.Collections.Generic;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>
/// The faces no lateral moisture goes through (hydrology rules 9 and 15, ADR-0013 D7). They are derived on the
/// CPU and are not state: they are derived again after a load or an edit.
/// </summary>
public sealed class ClosedFaces
{
    private readonly ITerrainReader _terrain;
    private readonly bool[] _closed;

    private ClosedFaces(ITerrainReader terrain)
    {
        _terrain = terrain;
        _closed = new bool[terrain.Shape.FaceCount];
    }

    /// <param name="terrain">The grid the steps are read from.</param>
    /// <param name="walls">The built walls, which shut their whole cell so that a line of them holds on a diagonal
    /// too, and the faces of rock, which shut only towards the ground under their crown.</param>
    /// <param name="verticalStepMinUnits">The drop between two neighbours from which the face is a vertical
    /// step, in units of <see cref="Elevation"/>.</param>
    public static ClosedFaces Derive(ITerrainReader terrain, IEnumerable<StandingWall> walls, int verticalStepMinUnits)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        ArgumentNullException.ThrowIfNull(walls);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(verticalStepMinUnits);

        var closed = new ClosedFaces(terrain);
        closed.CloseSteps(verticalStepMinUnits);
        foreach (var wall in walls)
        {
            closed.CloseAround(wall);
        }

        return closed;
    }

    internal GridShape Shape => _terrain.Shape;

    /// <summary>Whether nothing goes through the face. Only faces with a cell on both sides are ever closed.</summary>
    public bool IsClosed(FaceIndex face) => _closed[face.Value];

    private void CloseSteps(int verticalStepMinUnits)
    {
        var shape = _terrain.Shape;
        for (var index = 0; index < shape.CellCount; index++)
        {
            var cell = new CellIndex(index);
            var position = shape.CellAt(cell);
            if (position.X < shape.WidthCells - 1 && DropBetween(index, index + 1) >= verticalStepMinUnits)
            {
                _closed[shape.EastFace(cell).Value] = true;
            }

            if (position.Z < shape.HeightCells - 1 && DropBetween(index, index + shape.WidthCells) >= verticalStepMinUnits)
            {
                _closed[shape.SouthFace(cell).Value] = true;
            }
        }
    }

    private long DropBetween(int one, int other) =>
        Math.Abs((long)_terrain.Surface(new CellIndex(one)).Units - _terrain.Surface(new CellIndex(other)).Units);

    private void CloseAround(in StandingWall wall)
    {
        var shape = _terrain.Shape;
        var position = shape.CellAt(wall.Cell);
        var cell = wall.Cell.Value;
        if (position.X > 0)
        {
            Close(wall, shape.EastFace(new CellIndex(cell - 1)), cell - 1);
        }

        if (position.X < shape.WidthCells - 1)
        {
            Close(wall, shape.EastFace(wall.Cell), cell + 1);
        }

        if (position.Z > 0)
        {
            Close(wall, shape.SouthFace(new CellIndex(cell - shape.WidthCells)), cell - shape.WidthCells);
        }

        if (position.Z < shape.HeightCells - 1)
        {
            Close(wall, shape.SouthFace(wall.Cell), cell + shape.WidthCells);
        }
    }

    private void Close(in StandingWall wall, FaceIndex face, int neighbour)
    {
        if (!wall.IsRock || _terrain.Surface(new CellIndex(neighbour)).Units < wall.Crown.Units)
        {
            _closed[face.Value] = true;
        }
    }
}
