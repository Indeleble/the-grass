using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>What an order would be if confirmed now.</summary>
/// <param name="Reason"><see cref="ReasonCode.None"/> if it can be built.</param>
/// <param name="Footprint">The area, the batters and the lines of the walls, in ascending order of cell.
/// </param>
/// <param name="Segments">None if it cannot be built. Those of the walls go first, so that they are served
/// before any that touches them (terraforming, rule 3).</param>
/// <param name="Walls">None if it cannot be built.</param>
public sealed record WorkOrderEvaluation(
    ReasonCode Reason,
    IReadOnlyList<CellIndex> Footprint,
    IReadOnlyList<SegmentDefinition> Segments,
    IReadOnlyList<PlannedWall> Walls)
{
    public bool IsBuildable => Reason == ReasonCode.None;

    public Duration Work => new(Segments.Sum(segment => segment.Work.Milliseconds));
}

/// <summary>Whether an order can be built. It reads the ground, what stands on it and the other orders; never
/// the water of the moment (terraforming, rule 14).</summary>
public sealed class WorkOrderValidation(
    ITerrainReader terrain,
    IReadOnlyList<Substrate> substrates,
    TerraformingParameters parameters,
    WorkOrders orders,
    ISurplusForecast forecast)
{

    private const int CellSideCm = GridResolve.CellSizeMm / 10;
    private const int CmPerMetre = 100;

    // Area of a cell in cm² times the height of a unit of elevation in cm: units of measure, not balance.
    internal const int Cm3PerElevationUnit = CellSideCm * CellSideCm * CmPerMetre / Elevation.UnitsPerMetre;

    public WorkOrderEvaluation Evaluate(ReadOnlySpan<TargetCell> area, ImmutableArray<WallLine> walls = default)
    {
        walls = walls.IsDefault ? [] : walls;
        var unknown = WhatDoesNotExist(area, walls);
        if (unknown != ReasonCode.None)
        {
            return new WorkOrderEvaluation(unknown, [], [], []);
        }

        var planned = WallPlan.Of(terrain, parameters, area, walls);
        StandingWall[] built = [.. StandingWalls.Finished(orders)];
        var standing = new StandingWalls(terrain.Shape, built.Concat(Sections(planned)));
        var surface = WithLines(
            TargetSurface.Of(terrain, substrates, parameters.MaxBatterWidthM, area, standing), walls);

        // The walls of the order itself lose no support: it is built against them (rule 9).
        var reason = WhyNot(surface, new StandingWalls(terrain.Shape, built));
        if (reason != ReasonCode.None)
        {
            return new WorkOrderEvaluation(reason, surface.Footprint.Cells, [], []);
        }

        return new WorkOrderEvaluation(
            reason,
            surface.Footprint.Cells,
            [.. WallPlan.Segments(parameters, planned), .. SegmentsOf(surface)],
            planned);
    }

    private static IEnumerable<StandingWall> Sections(IEnumerable<PlannedWall> walls) => walls.SelectMany(
        wall => wall.Sections.Select(
            section => new StandingWall(section.Cell, section.Base, section.Crown, wall.HighSide)));

    private ReasonCode WhatDoesNotExist(ReadOnlySpan<TargetCell> area, ImmutableArray<WallLine> walls)
    {
        foreach (var (cell, _) in area)
        {
            if (cell.Value >= terrain.Shape.CellCount)
            {
                return WorkOrderRejections.NotOnMap;
            }
        }

        if (WallPlan.ReachesOffTheMap(terrain.Shape, walls))
        {
            return WorkOrderRejections.NotOnMap;
        }

        return walls.Any(wall => wall.Material >= parameters.WallMaterials.Count)
            ? WorkOrderRejections.UnknownWallMaterial
            : ReasonCode.None;
    }

    // The cells of a wall are part of the footprint, whether or not the ground changes in them (rule 9).
    private static TargetSurface WithLines(TargetSurface surface, ImmutableArray<WallLine> walls)
    {
        CellIndex[] cells =
        [
            .. surface.Footprint.Cells.Concat(walls.SelectMany(wall => wall.Cells))
                .Distinct()
                .OrderBy(cell => cell.Value),
        ];

        return surface with { Footprint = surface.Footprint with { Cells = cells } };
    }

    // What is in the way comes before what the shape of the order lacks. Stockpiles are not in the way: the work
    // empties them (rule 5).
    private ReasonCode WhyNot(TargetSurface surface, StandingWalls built)
    {
        var footprint = surface.Footprint;
        if (footprint.Cells.Any(cell => orders.TryGetUnfinishedAt(cell, out _)))
        {
            return WorkOrderRejections.OverlapsWorkOrder;
        }

        if (footprint.Cells.Any(cell => terrain.Occupancy(cell).HasFlag(CellOccupancy.NoBuilding)))
        {
            return WorkOrderRejections.BuildingInFootprint;
        }

        if (surface.Cells.Any(cell => cell.Target != cell.Current && terrain.IsColumnLocked(cell.Cell)))
        {
            return WorkOrderRejections.HydraulicWork;
        }

        if (built.LosesSupport(surface.Cells))
        {
            return WorkOrderRejections.WallWithoutSupport;
        }

        if (footprint.Unlanded.Count > 0)
        {
            return WorkOrderRejections.BatterDoesNotLand;
        }

        return footprint.TooSteep.Count > 0 ? WorkOrderRejections.SlopeTooSteep : ReasonCode.None;
    }

    // Each cut also carries the preparation of the automatic stockpiles it is forecast to make (CA-69a).
    private SegmentDefinition[] SegmentsOf(TargetSurface surface)
    {
        var segments = SegmentPlan.Of(terrain.Shape, parameters, [.. surface.Cells]).Segments;
        long[] cuts =
        [
            .. segments.Where(segment => segment.Kind == SegmentKind.Cut)
                .Select(segment => VolumeOf(segment).CubicCentimetres),
        ];
        var automatics = new Queue<int>(forecast.AutomaticsFor(cuts, surface.Footprint.Cells));

        return
        [
            .. segments.Select(segment =>
                Definition(segment, segment.Kind == SegmentKind.Cut ? automatics.Dequeue() : 0)),
        ];
    }

    private static Volume VolumeOf(PlannedSegment segment) =>
        new(segment.Cells.Sum(cell => Math.Abs((long)cell.Target.Units - cell.Current.Units)) * Cm3PerElevationUnit);

    // Every cut counts as earth: the rock under it needs the depth references of the generation (story 013).
    private SegmentDefinition Definition(PlannedSegment segment, int stockpilesToPrepare)
    {
        var volume = VolumeOf(segment);
        var (task, quantities) = segment.Kind == SegmentKind.Cut
            ? (SegmentTask.Cut, new SegmentQuantities { SoilCut = volume })
            : (SegmentTask.Fill, new SegmentQuantities { Fill = volume });

        // No plants: there is no vegetation to remove yet (story 024).
        var work = SegmentWork.Of(parameters, quantities, plantRemovalWork: default).Milliseconds
            + (stockpilesToPrepare * parameters.StockpilePreparation.Milliseconds);

        return new SegmentDefinition(
            task,
            new Duration(work),
            [.. segment.Cells.Select(cell => new TargetCell(cell.Cell, cell.Target))]);
    }
}
