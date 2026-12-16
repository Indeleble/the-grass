using System;
using System.Collections.Generic;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>
/// <c>terraforming.underwater</c>: in phase 2, after hydrology publishes the water of the step, a cut with water
/// on a cell still to be dug waits under water, and goes back to pending when every such cell is below what is
/// seen as water (terraforming, rule 14). The stockpiles go by the same criterion. The water only stops the
/// work: it never invalidates or cancels an order, except the batter that closes a cancelled one, which is
/// given up.
/// </summary>
public sealed class UnderwaterProcess(
    WorkOrders orders,
    ITerrainReader terrain,
    Stockpiles stockpiles,
    IStockpileWater water,
    TerraformingParameters parameters,
    ICommandSink commands) : IStepProcess
{
    // A unit of measure, not balance: the hysteresis is in metres and the water in millimetres.
    private const double MillimetresPerMetre = 1000;

    private readonly List<SegmentId> _segments = [];

    public ProcessDescriptor Descriptor { get; } =
        new("terraforming.underwater", StepPhase.PerStep, Cadence.EveryStep, ["water.publish"], []);

    /// <summary>The depth of water, in millimetres, from which a cell counts as under water: the one the stockpiles
    /// see plus the hysteresis. The closings use the same one.</summary>
    internal static int EntersAtMm(Stockpiles stockpiles, TerraformingParameters parameters) =>
        stockpiles.VisibleDepthMm + (int)Math.Round(parameters.UnderwaterHysteresisM * MillimetresPerMetre);

    public void Run(in StepContext context)
    {
        stockpiles.EvaluateWater(water);

        _segments.Clear();
        orders.AppendInServiceOrder(_segments);
        var leavesBelowMm = stockpiles.VisibleDepthMm;
        var entersAtMm = EntersAtMm(stockpiles, parameters);
        foreach (var id in _segments)
        {
            orders.Segments.TryGet(id, out var segment);
            if (segment.Task is SegmentTask.Cut or SegmentTask.Emptying)
            {
                Evaluate(segment, entersAtMm, leavesBelowMm);
            }
        }
    }

    private void Evaluate(in Segment segment, int entersAtMm, int leavesBelowMm)
    {
        switch (segment.State)
        {
            case SegmentState.Pending or SegmentState.InProgress when HasWaterAtLeast(segment.Id, entersAtMm):
                GoUnderwater(segment);
                break;
            case SegmentState.Underwater when !HasWaterAtLeast(segment.Id, leavesBelowMm):
                orders.TryMove(segment.Id, SegmentState.Pending);
                break;
        }
    }

    // The batter that closes a cancelled order is given up with its edge left as it was, so that closing ends.
    private void GoUnderwater(in Segment segment)
    {
        if (!segment.IsClosing)
        {
            orders.TryMove(segment.Id, SegmentState.Underwater);
            return;
        }

        orders.TryMove(segment.Id, SegmentState.Cancelled);
        // What the order keeps is in the stockpiles, which only a handler writes to.
        if (orders.TryMove(segment.Order, WorkOrderState.Cancelled))
        {
            commands.Emit(new ReleaseEndedOrderCommand(segment.Order));
        }
    }

    // Only the cells with a cut still pending count: the others of the segment may be under any water. In an
    // emptying every cell counts, as the whole store waits.
    private bool HasWaterAtLeast(SegmentId id, int thresholdMm)
    {
        var isEmptying = orders.Segments.TryGet(id, out var segment) && segment.Task == SegmentTask.Emptying;
        foreach (var (cell, target) in orders.Segments.CellsOf(id))
        {
            if ((isEmptying || target.Units < terrain.Surface(cell).Units) && water.DepthMm(cell) >= thresholdMm)
            {
                return true;
            }
        }

        return false;
    }
}
