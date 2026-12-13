using System;
using System.Collections.Generic;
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
    private ISurplusForecast Forecast => forecast;

    private const int CellSideCm = GridResolve.CellSizeMm / 10;
    private const int CmPerMetre = 100;

    // Area of a cell in cm² times the height of a unit of elevation in cm: units of measure, not balance.
    internal const int Cm3PerElevationUnit = CellSideCm * CellSideCm * CmPerMetre / Elevation.UnitsPerMetre;

    public WorkOrderEvaluation Evaluate(ReadOnlySpan<TargetCell> area)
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
            reason, surface.Footprint.Cells, reason == ReasonCode.None ? SegmentsOf(surface.Cells) : []);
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

    private SegmentDefinition[] SegmentsOf(IReadOnlyList<PlannedCell> cells) =>
        [.. SegmentPlan.Of(terrain.Shape, parameters, [.. cells]).Segments.Select(Definition)];

    // Every cut counts as earth: the rock under it needs the depth references of the generation (story 013).
    private SegmentDefinition Definition(PlannedSegment segment)
    {
        var volume = new Volume(
            segment.Cells.Sum(cell => Math.Abs((long)cell.Target.Units - cell.Current.Units)) * Cm3PerElevationUnit);
        var (task, quantities) = segment.Kind == SegmentKind.Cut
            ? (SegmentTask.Cut, new SegmentQuantities { SoilCut = volume })
            : (SegmentTask.Fill, new SegmentQuantities { Fill = volume });

        // No plants: there is no vegetation to remove yet (story 024).
        return new SegmentDefinition(
            task,
            SegmentWork.Of(parameters, quantities, plantRemovalWork: default),
            [.. segment.Cells.Select(cell => new TargetCell(cell.Cell, cell.Target))]);
    }
}
