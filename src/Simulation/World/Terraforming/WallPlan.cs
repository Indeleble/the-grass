using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>Works out the walls of an order before it exists (terraforming, rule 9 and F5).</summary>
/// <remarks>A wall stands on the level the order leaves in its cell and reaches the higher of its two sides;
/// the batters are not looked at.</remarks>
internal static class WallPlan
{
    public static bool ReachesOffTheMap(GridShape shape, ImmutableArray<WallLine> walls) => walls.Any(
        wall => wall.Cells.Any(cell => cell.Value >= shape.CellCount || !HasBothSides(shape, cell, wall.Facing)));

    public static PlannedWall[] Of(
        ITerrainReader terrain,
        TerraformingParameters parameters,
        ReadOnlySpan<TargetCell> area,
        ImmutableArray<WallLine> walls)
    {
        var levelOf = LevelsAfter(terrain, area);
        var planned = new PlannedWall[walls.Length];
        for (var at = 0; at < planned.Length; at++)
        {
            planned[at] = Plan(terrain.Shape, parameters, levelOf, walls[at]);
        }

        return planned;
    }

    private static PlannedWall Plan(
        GridShape shape, TerraformingParameters parameters, Func<CellIndex, Elevation> levelOf, in WallLine wall)
    {
        var (cells, sent, material, asked, flatCrown, _) = wall;
        var facing = WithoutSense(sent);
        var (dx, dz) = StepGeometry.Offset(facing);
        var sections = ImmutableArray.CreateBuilder<PlannedSection>();
        for (var position = 0; position < cells.Length; position++)
        {
            var cell = cells[position];
            TryStep(shape, cell, (dx, dz), out var one);
            TryStep(shape, cell, (-dx, -dz), out var other);
            var bottom = levelOf(cell);
            var drop = Math.Max(levelOf(one).Units, levelOf(other).Units) - bottom.Units;
            var height = asked ?? WallMaterial.HeightUnits(parameters.WallMaterials[material], drop);
            var crown = flatCrown ?? new Elevation(bottom.Units + height);
            if (crown.Units > bottom.Units)
            {
                sections.Add(new PlannedSection(cell, bottom, crown) { LengthMm = LengthMmAt(wall, position) });
            }
        }

        return new PlannedWall(facing, material, cells, sections.ToImmutable())
        {
            FlatCrown = flatCrown,
            Line = wall.Line,
        };
    }

    // Shared out as the faces of a ditch are: a cell without a section keeps its share.
    private static int LengthMmAt(in WallLine wall, int position)
    {
        if (wall.LengthMm is not { } length)
        {
            // A line that holds ground on a diagonal runs along the other diagonal of its cells.
            return StepGeometry.LengthMm(wall.Facing);
        }

        return (int)GridResolve.ShareOfLength(length, position, wall.Cells.Length);
    }

    /// <summary>The level of each cell once the area of the order is done.</summary>
    public static Func<CellIndex, Elevation> LevelsAfter(ITerrainReader terrain, ReadOnlySpan<TargetCell> area)
    {
        var targets = new Dictionary<CellIndex, Elevation>(area.Length);
        foreach (var (cell, target) in area)
        {
            targets.Add(cell, target);
        }

        return cell => targets.TryGetValue(cell, out var target) ? target : terrain.Surface(cell);
    }

    // Both senses of a face are the same wall, and have to weigh the same in the state. Opposite directions
    // mirror each other in the order of the enum, so the first of the two stands for both.
    private static StepDirection WithoutSense(StepDirection facing) =>
        (StepDirection)Math.Min((int)facing, (int)StepDirection.SouthEast - (int)facing);

    private static bool HasBothSides(GridShape shape, CellIndex cell, StepDirection facing)
    {
        var (dx, dz) = StepGeometry.Offset(facing);
        return TryStep(shape, cell, (dx, dz), out _) && TryStep(shape, cell, (-dx, -dz), out _);
    }

    /// <summary>One wall segment for each section, wall by wall.</summary>
    public static IEnumerable<SegmentDefinition> Segments(
        TerraformingParameters parameters, IReadOnlyList<PlannedWall> walls) => walls.SelectMany(
            wall => wall.Sections.Select(section => Segment(parameters, wall, section)));

    private static SegmentDefinition Segment(
        TerraformingParameters parameters, PlannedWall wall, PlannedSection section)
    {
        var area = WallMaterial.FaceAreaCm2(section.LengthMm, section.Crown.Units - section.Base.Units);
        var face = new WallFace(parameters.WallMaterials[wall.Material].ResourceId, area);
        var work = SegmentWork.Of(parameters, new SegmentQuantities { WallsBuilt = [face] }, plantRemovalWork: default);

        return new SegmentDefinition(SegmentTask.Wall, work, [new TargetCell(section.Cell, section.Crown)]);
    }

    internal static bool TryStep(GridShape shape, CellIndex from, (int Dx, int Dz) offset, out CellIndex to)
    {
        var position = shape.CellAt(from);
        var (x, z) = (position.X + offset.Dx, position.Z + offset.Dz);
        var isOnTheMap = x >= 0 && x < shape.WidthCells && z >= 0 && z < shape.HeightCells;
        to = isOnTheMap ? shape.IndexOf(new GridCell(x, z)) : default;
        return isOnTheMap;
    }
}
