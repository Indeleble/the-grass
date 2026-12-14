using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>Works out the order that takes down a wall: the cuts of the batter that replaces it, and one segment
/// for each section (terraforming, rule 9). The ground of the wall cells and of the low side is not touched
/// (D74).</summary>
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

    // The batter climbs from the ground the low side keeps to the ground the wall holds. The sections that come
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
        foreach (var section in sections)
        {
            GrowBatter(batters, wall.HighSide, section.Cell);
        }

        PlannedCell[] cuts =
        [
            .. batters.Cells
                .Where(cell => cell.Target.Units < cell.Current.Units && IsBehind(wall.HighSide, sections, cell.Cell))
                .OrderBy(cell => cell.Cell.Value),
        ];
        var footprint = new Footprint(
            [.. area.Keys.Concat(cuts.Select(cell => cell.Cell)).OrderBy(cell => cell.Value)],
            [.. batters.Unlanded],
            []);

        return (new TargetSurface(cuts, footprint), standing);
    }

    // A cell of the wall itself, seen from it, is the edge of a cut from the level of the low side up.
    private void GrowBatter(Batters batters, StepDirection highSide, CellIndex cell)
    {
        var terrain = validation.Terrain;
        var level = terrain.Surface(cell);
        var (dx, dz) = StepGeometry.Offset(highSide);
        if (WallPlan.TryStep(terrain.Shape, cell, (-dx, -dz), out var low) && terrain.Surface(low).Units > level.Units)
        {
            level = terrain.Surface(low);
        }

        if (WallPlan.TryStep(terrain.Shape, cell, (dx, dz), out var high) && terrain.Surface(high).Units > level.Units)
        {
            batters.GrowFrom(new PlannedCell(cell, terrain.Surface(high), level));
        }
    }

    // Only the high side is cut.
    private bool IsBehind(StepDirection highSide, WallSection[] sections, CellIndex cell)
    {
        var shape = validation.Terrain.Shape;
        var at = shape.CellAt(cell);
        return sections.Any(section => new StandingWall(section.Cell, section.Base, section.Crown, highSide)
            .IsOnHighSide(shape.CellAt(section.Cell), at));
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
