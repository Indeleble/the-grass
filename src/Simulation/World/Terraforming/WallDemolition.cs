using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>Works out the order that takes down a wall: the cuts of the batter that replaces it, and one segment
/// for each section (terraforming, rule 9). The batter cuts the higher side of each section, as the ground is
/// when asked; the wall cells and the lower side are not touched (D74).</summary>
public sealed class WallDemolition(WorkOrderValidation validation)
{
    public WorkOrderEvaluation Evaluate(WallId id, ImmutableArray<CellIndex> cells = default)
    {
        cells = cells.IsDefault ? [] : cells;
        if (!validation.Orders.Walls.TryGet(id, out var wall))
        {
            return Rejected(DemolishWallRejections.NoSuchWall);
        }

        var reason = Sections(wall, cells, out var sections);
        if (reason != ReasonCode.None)
        {
            return Rejected(reason);
        }

        var (surface, standing) = Batter(wall, sections);
        reason = validation.WhyNot(surface, standing, default);
        if (reason != ReasonCode.None)
        {
            return Rejected(reason) with { Footprint = surface.Footprint.Cells };
        }

        SegmentDefinition[] segments =
        [
            .. validation.SegmentsOf([.. surface.Cells], surface.Footprint),
            .. sections.Select(section => Demolition(wall, section)),
        ];

        return new WorkOrderEvaluation(reason, surface.Footprint.Cells, segments, []);
    }

    /// <summary>The finished section a demolition segment takes down, told by its cell and its crown.</summary>
    internal static bool TryFindStanding(
        WorkOrders orders, SegmentId demolition, out Wall wall, out WallSection section)
    {
        var (cell, crown) = orders.Segments.CellsOf(demolition)[0];
        foreach (var (id, found) in orders.Walls.SectionsAt(cell, crown))
        {
            if (orders.Segments.TryGet(found.Segment, out var built) && built.State == SegmentState.Finished)
            {
                section = found;
                return orders.Walls.TryGet(id, out wall);
            }
        }

        (wall, section) = (default, default);
        return false;
    }

    private static WorkOrderEvaluation Rejected(ReasonCode reason) => new(reason, [], [], []);

    // The sections asked for, in the order of the wall.
    private ReasonCode Sections(in Wall wall, ImmutableArray<CellIndex> cells, out WallSection[] sections)
    {
        sections = [];
        if (!validation.Orders.TryGetState(wall.Order, out var state)
            || state is not (WorkOrderState.Finished or WorkOrderState.Cancelled))
        {
            return DemolishWallRejections.WallOrderUnfinished;
        }

        WallSection[] standing = [.. wall.Sections.Where(IsStanding)];
        sections = cells.IsEmpty ? standing : [.. standing.Where(section => cells.Contains(section.Cell))];
        if (sections.Length == 0 || (!cells.IsEmpty && sections.Length != cells.Length))
        {
            return DemolishWallRejections.NoSuchSection;
        }

        var span = Array.IndexOf(standing, sections[^1]) - Array.IndexOf(standing, sections[0]) + 1;
        return cells.IsEmpty || span == sections.Length
            ? ReasonCode.None
            : DemolishWallRejections.SectionsNotContiguous;
    }

    private bool IsStanding(WallSection section) =>
        validation.Orders.Segments.TryGet(section.Segment, out var segment)
        && segment.State == SegmentState.Finished;

    // The batter climbs from the ground the lower side keeps to that of the higher one. The sections that come
    // down neither hold ground nor lose support; the rest of the wall still does (D75). An order has at most one
    // wall in a cell, so the order and the cell tell a section.
    private (TargetSurface Surface, StandingWalls Standing) Batter(Wall wall, WallSection[] sections)
    {
        var terrain = validation.Terrain;
        var down = sections.Select(section => section.Cell).ToHashSet();
        var order = wall.Order;
        var standing = new StandingWalls(
            terrain.Shape,
            StandingWalls.Finished(validation.Orders)
                .Where(other => other.Order != order || !down.Contains(other.Cell)));

        var area = sections.ToDictionary(
            section => section.Cell,
            section => new PlannedCell(section.Cell, terrain.Surface(section.Cell), terrain.Surface(section.Cell)));
        var ground = new ColumnGround(terrain, validation.Substrates);
        var batters = new Batters(terrain, ground, validation.Parameters.MaxBatterWidthM, area, standing);
        var higher = sections
            .Select(section => (Section: section, Side: HigherSide(wall.HighSide, section.Cell)))
            .Where(one => one.Side != 0)
            .ToArray();
        foreach (var (section, side) in higher)
        {
            GrowBatter(batters, wall.HighSide, section.Cell, side);
        }

        PlannedCell[] cuts =
        [
            .. batters.Cells
                .Where(cell => cell.Target.Units < cell.Current.Units && IsBeside(wall.HighSide, higher, cell.Cell))
                .OrderBy(cell => cell.Cell.Value),
        ];
        var footprint = new Footprint(
            [.. area.Keys.Concat(cuts.Select(cell => cell.Cell)).OrderBy(cell => cell.Value)],
            [.. batters.Unlanded],
            []);

        return (new TargetSurface(cuts, footprint), standing);
    }

    // The side of the face whose ground stands higher, 0 with both level.
    private int HigherSide(StepDirection facing, CellIndex cell) =>
        Math.Sign(LevelBeside(facing, cell, 1).Units - LevelBeside(facing, cell, -1).Units);

    private Elevation LevelBeside(StepDirection facing, CellIndex cell, int side)
    {
        var terrain = validation.Terrain;
        var (dx, dz) = StepGeometry.Offset(facing);
        return WallPlan.TryStep(terrain.Shape, cell, (side * dx, side * dz), out var beside)
            ? terrain.Surface(beside)
            : terrain.Surface(cell);
    }

    // A cell of the wall itself, seen from it, is the edge of a cut from the level of the lower side up.
    private void GrowBatter(Batters batters, StepDirection facing, CellIndex cell, int higher)
    {
        var lower = LevelBeside(facing, cell, -higher);
        var own = validation.Terrain.Surface(cell);
        var level = own.Units > lower.Units ? own : lower;
        var top = LevelBeside(facing, cell, higher);
        if (top.Units > level.Units)
        {
            batters.GrowFrom(new PlannedCell(cell, top, level));
        }
    }

    // Only the higher side of a section is cut.
    private bool IsBeside(StepDirection facing, (WallSection Section, int Side)[] higher, CellIndex cell)
    {
        var shape = validation.Terrain.Shape;
        var at = shape.CellAt(cell);
        return higher.Any(one => new StandingWall(one.Section.Cell, one.Section.Base, one.Section.Crown, facing)
            .SideOf(shape.CellAt(one.Section.Cell), at) == one.Side);
    }

    private SegmentDefinition Demolition(in Wall wall, WallSection section)
    {
        var parameters = validation.Parameters;
        var area = WallMaterial.FaceAreaCm2(
            StepGeometry.LengthMm(wall.HighSide), section.Crown.Units - section.Base.Units);
        var face = new WallFace(parameters.WallMaterials[wall.Material].ResourceId, area);
        var work = SegmentWork.Of(
            parameters, new SegmentQuantities { WallsDemolished = [face] }, plantRemovalWork: default);

        return new SegmentDefinition(SegmentTask.Demolition, work, [new TargetCell(section.Cell, section.Crown)]);
    }
}
