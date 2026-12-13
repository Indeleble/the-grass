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
/// <param name="Footprint">The area and the batters, in ascending order of cell.</param>
/// <param name="Segments">None if it cannot be built.</param>
public sealed record WorkOrderEvaluation(
    ReasonCode Reason, IReadOnlyList<CellIndex> Footprint, IReadOnlyList<SegmentDefinition> Segments)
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
        foreach (var (cell, _) in area)
        {
            if (cell.Value >= terrain.Shape.CellCount)
            {
                return new WorkOrderEvaluation(WorkOrderRejections.NotOnMap, [], []);
            }
        }

        var surface = TargetSurface.Of(terrain, substrates, parameters.MaxBatterWidthM, area);
        var reason = WhyNot(surface);

        return new WorkOrderEvaluation(
            reason, surface.Footprint.Cells, reason == ReasonCode.None ? SegmentsOf(surface) : []);
    }

    // What is in the way comes before what the shape of the order lacks. Stockpiles are not in the way: the work
    // empties them (rule 5).
    private ReasonCode WhyNot(TargetSurface surface)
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
