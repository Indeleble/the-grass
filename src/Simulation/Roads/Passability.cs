using System;
using System.IO;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Routing;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Roads;

/// <summary>
/// Roads' answer to <see cref="IPassability"/>, over the derived grid. Its state is the two change steps: they
/// cannot be worked out from a grid built again.
/// </summary>
public sealed class Passability(RouteGrid grid, StepCost cost) : IPassability, ISavableState
{
    private readonly RouteGridChanges _changes = new(grid.SectorCount);
    private ConnectivityZones _zones = new(grid);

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

    public ZoneId ZoneOf(NodeId node) => _zones.ZoneOf(node);

    public bool IsMainland(ZoneId zone) => _zones.IsMainland(zone);

    public void WriteState(ICanonicalWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.Write(RouteGridStep);
        writer.Write(DailyChangeStep);
    }

    public int StateVersion => 1;

    public ISaveSnapshot CaptureForSave(ISnapshotArena arena) => ByteSnapshot.Of(this, arena);

    public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context)
    {
        ArgumentNullException.ThrowIfNull(reader);
        this.ThrowIfUnreadable(savedStateVersion, oldestReadable: 1);
        var (routeGridStep, dailyChangeStep) = (reader.ReadInt64(), reader.ReadInt64());

        // A daily change counts as a change of the grid, so it is never the later of the two.
        if (dailyChangeStep < 0 || routeGridStep < dailyChangeStep)
        {
            throw new InvalidDataException(
                $"The passability cannot be loaded: grid step {routeGridStep} and daily step {dailyChangeStep}.");
        }

        (RouteGridStep, DailyChangeStep) = (routeGridStep, dailyChangeStep);
    }

    /// <summary>Reads the whole grid and its zones again from what the other systems have imported.</summary>
    public void RebuildDerived(ILoadContext context)
    {
        // Row by row, so that the lists of changes, which keep their room, never grow to the size of the map.
        var row = new CellIndex[grid.Width];
        for (var z = 0; z < grid.Depth; z++)
        {
            for (var x = 0; x < row.Length; x++)
            {
                row[x] = new((z * grid.Width) + x);
            }

            grid.Update(row, _changes);
        }

        _changes.Clear();
        _zones = new(grid);
        SectorsRelabelledThisStep = 0;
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
        SectorsRelabelledThisStep = _zones.Update(_changes.Sectors);
        if (!_changes.Nodes.IsEmpty)
        {
            // A day close has already counted as the following step.
            RouteGridStep = Math.Max(RouteGridStep, step);
        }
    }
}
