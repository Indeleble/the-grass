using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

// What is published of what has been dug (terraforming, "the shape of what is dug").
public sealed partial class WorkOrders
{
    // Raised when a cut of what was asked for is finished, which is all that adds dug cells. Derived: not state.
    internal long DugRevision { get; private set; }

    /// <summary>What has been dug to publish, order by order by ascending id: the orders that show their shapes and,
    /// after the first of them, those without a shape that have dug, since they void the earlier ones where they did.
    /// </summary>
    internal ImmutableArray<PublishedExcavation> ExcavationsToPublish()
    {
        var published = ImmutableArray.CreateBuilder<PublishedExcavation>();
        foreach (var row in _table.LiveRows)
        {
            var shows = ShowsShapes(row);
            var cells = shows || (published.Count > 0 && HasDug(row)) ? DugCellsOf(row) : [];
            if (shows || !cells.IsEmpty)
            {
                published.Add(new PublishedExcavation(_table.IdAt(row).Value, shows ? _shapes[row] : [], cells));
            }
        }

        return published.ToImmutable();
    }

    /// <summary>Whether the orders that show their shapes are still those published; without allocating. The cells
    /// they have dug are told by <see cref="DugRevision"/>.</summary>
    internal bool StillPublishesExcavations(ImmutableArray<PublishedExcavation> published)
    {
        var at = 0;
        foreach (var row in _table.LiveRows)
        {
            if (!ShowsShapes(row))
            {
                continue;
            }

            while (at < published.Length && published[at].Shapes.IsEmpty)
            {
                at++;
            }

            // The shapes of an order keep their array, so its reference tells.
            if (at == published.Length
                || published[at].Order != _table.IdAt(row).Value
                || published[at++].Shapes != _shapes[row])
            {
                return false;
            }
        }

        while (at < published.Length && published[at].Shapes.IsEmpty)
        {
            at++;
        }

        return at == published.Length;
    }

    private bool ShowsShapes(int row) =>
        !_shapes[row].IsDefaultOrEmpty && (_states[row] != WorkOrderState.Cancelled || HasDug(row));

    // The ground changes when a segment is finished, never before; what closes a cancelled order digs nothing drawn.
    private static bool IsDug(in Segment segment) =>
        segment is { Task: SegmentTask.Cut, State: SegmentState.Finished, IsClosing: false };

    private bool HasDug(int row)
    {
        foreach (var id in Segments.Of(_table.IdAt(row)))
        {
            Segments.TryGet(id, out var segment);
            if (IsDug(segment))
            {
                return true;
            }
        }

        return false;
    }

    // Kept so that a cut costs what its order has dug and not all that has ever been dug.
    private ImmutableArray<CellIndex> DugCellsOf(int row) =>
        _dugCells[row].IsDefault ? _dugCells[row] = GatherDugCells(row) : _dugCells[row];

    private ImmutableArray<CellIndex> GatherDugCells(int row)
    {
        var cells = new SortedSet<int>();
        foreach (var id in Segments.Of(_table.IdAt(row)))
        {
            Segments.TryGet(id, out var segment);
            if (!IsDug(segment))
            {
                continue;
            }

            foreach (var target in Segments.CellsOf(id))
            {
                cells.Add(target.Cell.Value);
            }
        }

        return [.. cells.Select(cell => new CellIndex(cell))];
    }
}
