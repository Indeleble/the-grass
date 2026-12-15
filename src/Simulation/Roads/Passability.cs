using System;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Routing;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Roads;

/// <summary>
/// Roads' answer to <see cref="IPassability"/>, over the derived grid. Its state is the two change steps: they
/// cannot be worked out from a grid built again.
/// </summary>
/// <remarks>Zones are those of one connected map until the connectivity of historia 019.</remarks>
public sealed class Passability(RouteGrid grid, StepCost cost) : IPassability, IHashableState
{
    private static readonly ZoneId OnlyZone = new(0);

    private readonly RouteGridChanges _changes = new(grid.SectorCount);

    public string SystemId => "roads.passability";

    public ReadOnlySpan<RouteStep> StepsClosedThisStep => _changes.Closed;

    public ReadOnlySpan<RouteStep> StepsOpenedThisStep => _changes.Opened;

    public ReadOnlySpan<NodeId> NodesChangedThisStep => _changes.Nodes;

    public ReadOnlySpan<ulong> SectorsChangedThisStep => _changes.Sectors;

    public int SectorCount => grid.SectorCount;

    public int SectorsRelabelledThisStep { get; private set; }

    public long RouteGridStep { get; private set; }

    public long DailyChangeStep { get; private set; }

    public bool CanStep(NodeId origin, NodeId destination) => grid.CanStep(origin, destination);

    public long StepCostMs(NodeId origin, NodeId destination)
    {
        if (!grid.CanStep(origin, destination))
        {
            throw new InvalidOperationException(
                $"There is no step from node {origin.Value} to node {destination.Value}.");
        }

        var reached = grid.Cells[destination.Value];
        var slowness = (reached.Bits & RouteCellBits.Muddy) != 0
            ? reached.MuddySlownessQ10
            : reached.DrySlownessQ10;
        var slope = SurfaceSlowness.ClampedSlopePermille(grid.SlopePermille(origin, destination));

        return cost.Milliseconds(grid.DirectionOf(origin, destination), slowness, slope);
    }

    public ZoneId ZoneOf(NodeId node) => grid.Cells[node.Value].IsWalkable ? OnlyZone : ZoneId.None;

    public bool IsMainland(ZoneId zone) => zone == OnlyZone;

    public void WriteState(ICanonicalWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.Write(RouteGridStep);
        writer.Write(DailyChangeStep);
    }

    /// <summary>
    /// The costs a day close changed. They publish no list: the following step invalidates everything.
    /// </summary>
    /// <param name="step">The step that closes the day.</param>
    public void ApplyDailyCosts(long step)
    {
        if (grid.RefreshCosts())
        {
            DailyChangeStep = step + 1;
            RouteGridStep = DailyChangeStep;
        }
    }

    internal void Update(long step, ReadOnlySpan<CellIndex> dirty)
    {
        grid.Update(dirty, _changes);
        if (!_changes.Nodes.IsEmpty)
        {
            // A day close has already counted as the following step.
            RouteGridStep = Math.Max(RouteGridStep, step);
        }
    }
}
