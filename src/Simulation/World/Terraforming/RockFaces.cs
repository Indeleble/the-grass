using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>
/// The faces of rock that stay in view (terraforming, rule 7). They are worked out from the ground whenever they
/// are asked for, so cutting the rock lowers or removes them with nothing else to keep up to date.
/// </summary>
public static class RockFaces
{
    // The four sides a face can look to; a face on a diagonal is a face on the side that is lower.
    private static readonly StepDirection[] Sides =
        [StepDirection.North, StepDirection.West, StepDirection.East, StepDirection.South];

    /// <summary>The faces in the cells given and the ones beside them, ascending by cell. A face stands in a cell
    /// whose surface is rock over a different stratum and that has a lower neighbour: its base is where the rock
    /// ends and its crown the surface. Rock that goes on below has no base, so it holds nothing up and is no
    /// face (the rock has no bottom). Rock under a fill or under earth is no face either.</summary>
    public static IEnumerable<StandingWall> Standing(
        ITerrainReader terrain, IReadOnlyList<Substrate> substrates, IEnumerable<CellIndex> cells)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        ArgumentNullException.ThrowIfNull(substrates);
        ArgumentNullException.ThrowIfNull(cells);

        var shape = terrain.Shape;
        var candidates = new SortedSet<int>();
        foreach (var cell in cells)
        {
            var at = shape.CellAt(cell);
            for (var z = Math.Max(0, at.Z - 1); z <= Math.Min(shape.HeightCells - 1, at.Z + 1); z++)
            {
                for (var x = Math.Max(0, at.X - 1); x <= Math.Min(shape.WidthCells - 1, at.X + 1); x++)
                {
                    candidates.Add(shape.IndexOf(new GridCell(x, z)).Value);
                }
            }
        }

        foreach (var value in candidates)
        {
            if (TryFace(terrain, substrates, new CellIndex(value)) is { } face)
            {
                yield return face;
            }
        }
    }

    private static StandingWall? TryFace(ITerrainReader terrain, IReadOnlyList<Substrate> substrates, CellIndex cell)
    {
        if (BaseOfBareRock(terrain, substrates, cell) is not { } rockBase
            || LowerSide(terrain, cell) is not { } facing)
        {
            return null;
        }

        return new StandingWall(cell, rockBase, terrain.Surface(cell), facing) { IsRock = true };
    }

    // Where the rock that shows at the surface ends, going down the pile and then the top layer. None if no rock
    // shows, or if it goes on into a bottom of rock, which has no floor.
    private static Elevation? BaseOfBareRock(
        ITerrainReader terrain, IReadOnlyList<Substrate> substrates, CellIndex cell)
    {
        var column = terrain.Column(cell);
        var level = terrain.Surface(cell).Units;
        var depth = 0;
        for (; depth < column.FillCount && substrates[column.FillFromTop(depth).Substrate].IsRock; depth++)
        {
            level -= column.FillFromTop(depth).Thickness;
        }

        if (depth < column.FillCount)
        {
            return depth > 0 ? new Elevation(level) : null;
        }

        return BaseUnderThePile(column, substrates, new Elevation(level), isRockInThePile: depth > 0);
    }

    private static Elevation? BaseUnderThePile(
        StrataColumnView column, IReadOnlyList<Substrate> substrates, Elevation underPile, bool isRockInThePile)
    {
        var isBottomRock = substrates[column.BottomSubstrate].IsRock;
        if (column.TopLayerThickness == 0)
        {
            return isRockInThePile && !isBottomRock ? underPile : null;
        }

        if (substrates[column.TopLayerSubstrate].IsRock)
        {
            return isBottomRock ? null : column.BottomTop;
        }

        return isRockInThePile ? underPile : null;
    }

    private static StepDirection? LowerSide(ITerrainReader terrain, CellIndex cell)
    {
        var shape = terrain.Shape;
        var at = shape.CellAt(cell);
        var level = terrain.Surface(cell).Units;
        foreach (var side in Sides)
        {
            var (dx, dz) = StepGeometry.Offset(side);
            var beside = new GridCell(at.X + dx, at.Z + dz);
            var isOnTheMap = beside.X >= 0 && beside.X < shape.WidthCells && beside.Z >= 0 && beside.Z < shape.HeightCells;
            if (isOnTheMap && terrain.Surface(shape.IndexOf(beside)).Units < level)
            {
                return side;
            }
        }

        return null;
    }
}
