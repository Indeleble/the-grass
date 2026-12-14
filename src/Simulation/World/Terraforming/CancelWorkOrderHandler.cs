using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>Applies <see cref="CancelWorkOrderCommand"/>. What is not finished is given up and what it had
/// reserved goes back where it was; a finished wall with nothing done at its sides goes too (rule 12).</summary>
/// <remarks>Material already on its way is the works' to deliver. A blocked order is cancelled by story 025.
/// </remarks>
public sealed class CancelWorkOrderHandler(
    ITerrainReader terrain, ITerrainEditor editor, WorkOrders orders, IStorageSites storage,
    ExcavatedMaterials materials)
    : ICommandHandler<CancelWorkOrderCommand>
{
    public CommandResult Validate(in CancelWorkOrderCommand command, in CommandContext context)
    {
        var isCancellable = CanCancel(command.Order);
        return new CommandResult(
            isCancellable, isCancellable ? ReasonCode.None : CancelWorkOrderRejections.NotCancellable);
    }

    public long Apply(in CancelWorkOrderCommand command, in CommandContext context)
    {
        Cancel(command.Order);
        return 0;
    }

    // Shared with the port of the roads, which cancels inside their own command.
    internal bool CanCancel(WorkOrderId order) =>
        orders.TryGetState(order, out var state)
        && state is WorkOrderState.ConfirmedNotStarted or WorkOrderState.Started;

    internal void Cancel(WorkOrderId order)
    {
        SegmentId[] segments = [.. orders.Segments.Of(order)];
        var unsupporting = WallsHoldingNothing(order, segments);
        var group = CommittedEarth.GroupOf(orders, order);
        foreach (var id in segments.Where(IsUnfinished).Concat(unsupporting.Select(section => section.Segment)))
        {
            GiveUp(id, group);
        }

        LowerTo(unsupporting.Select(section => section.Cell));

        // Only a started order goes through closing, where it has nothing to close yet (story 016).
        orders.TryMove(order, WorkOrderState.Closing);
        orders.TryMove(order, WorkOrderState.Cancelled);
        CommittedEarth.ReleaseIfUnwanted(orders, order, storage, materials);
    }

    private bool IsUnfinished(SegmentId id) =>
        orders.Segments.TryGet(id, out var segment)
        && segment.State is not (SegmentState.Finished or SegmentState.Cancelled);

    private void GiveUp(SegmentId id, CommitGroupId group)
    {
        orders.TryMove(id, SegmentState.Cancelled);
        if (orders.Segments.ReservationOf(id) is { } reservation)
        {
            CommittedEarth.Return(orders.Segments, reservation, storage, group);
            orders.Segments.Reserve(id, default);
        }
    }

    // The sides of a section are the cells before and behind its face; only cuts and fills count.
    private List<WallSection> WallsHoldingNothing(WorkOrderId order, SegmentId[] segments)
    {
        var done = segments
            .Where(id => orders.Segments.TryGet(id, out var segment)
                && segment is { State: SegmentState.Finished, Task: SegmentTask.Cut or SegmentTask.Fill })
            .SelectMany(id => orders.Segments.CellsOf(id).ToArray())
            .Select(cell => cell.Cell)
            .ToHashSet();

        var alone = new List<WallSection>();
        foreach (var id in orders.Walls.Of(order))
        {
            orders.Walls.TryGet(id, out var wall);
            var (dx, dz) = StepGeometry.Offset(wall.HighSide);
            alone.AddRange(wall.Sections.Where(section =>
                IsFinished(section.Segment)
                && !IsDone(done, section.Cell, dx, dz)
                && !IsDone(done, section.Cell, -dx, -dz)));
        }

        return alone;
    }

    private bool IsFinished(SegmentId id) =>
        orders.Segments.TryGet(id, out var segment) && segment.State == SegmentState.Finished;

    private bool IsDone(HashSet<CellIndex> done, CellIndex from, int dx, int dz)
    {
        var at = terrain.Shape.CellAt(from);
        var (x, z) = (at.X + dx, at.Z + dz);
        return x >= 0 && x < terrain.Shape.WidthCells && z >= 0 && z < terrain.Shape.HeightCells
            && done.Contains(terrain.Shape.IndexOf(new GridCell(x, z)));
    }

    // The rise of a cell is that of the walls still standing in it, none if it has none left.
    private void LowerTo(IEnumerable<CellIndex> cells)
    {
        var standing = new StandingWalls(terrain.Shape, StandingWalls.Finished(orders));
        var rises = cells
            .Select(cell => new CellThickness(
                cell,
                standing.TryGetCrown(cell, out var crown)
                    ? System.Math.Max(0, crown.Units - terrain.Surface(cell).Units)
                    : 0))
            .ToArray();
        if (rises.Length > 0)
        {
            editor.Apply(TerrainEdit.ObstacleRise(rises));
        }
    }
}
