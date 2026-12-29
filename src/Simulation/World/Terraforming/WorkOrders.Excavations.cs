using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

// What is published of what has been dug (terraforming, "the shape of what is dug").
public sealed partial class WorkOrders
{
    // Raised when a cut of what was asked for or a fill is finished, which is all that adds dug or filled cells.
    // Derived: not state.
    internal long DugRevision { get; private set; }

    /// <summary>What has been dug to publish, order by order by ascending id: the orders that show their shapes and,
    /// after the first of them, those without a shape that have dug or filled, since that voids the earlier ones where
    /// they did.</summary>
    internal ImmutableArray<PublishedExcavation> ExcavationsToPublish()
    {
        var published = ImmutableArray.CreateBuilder<PublishedExcavation>();
        foreach (var row in _table.LiveRows)
        {
            var shows = ShowsShapes(row);
            if (!shows && published.Count == 0)
            {
                continue;
            }

            var (dug, filled) = MovedCellsOf(row);
            if (shows || !dug.IsEmpty || !filled.IsEmpty)
            {
                published.Add(new PublishedExcavation(_table.IdAt(row).Value, shows ? _shapes[row] : [], dug)
                {
                    Filled = filled,
                });
            }
        }

        return published.ToImmutable();
    }

    /// <summary>Whether the orders that show their shapes are still those published; without allocating. The cells
    /// they have dug and filled are told by <see cref="DugRevision"/>.</summary>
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

    // A fill raises the ground back whether it was asked for or closes a cancelled order.
    private static bool IsFill(in Segment segment) =>
        segment is { Task: SegmentTask.Fill, State: SegmentState.Finished };

    private static bool IsDugOrFill(in Segment segment) => IsDug(segment) || IsFill(segment);

    // Kept so that a cut costs what its order has moved and not all that has ever been moved.
    private MovedCells MovedCellsOf(int row) =>
        _movedCells[row].Dug.IsDefault ? _movedCells[row] = GatherMovedCells(row) : _movedCells[row];

    private MovedCells GatherMovedCells(int row)
    {
        SortedSet<int> dug = [], filled = [];
        foreach (var id in Segments.Of(_table.IdAt(row)))
        {
            Segments.TryGet(id, out var segment);
            var cells = IsDug(segment) ? dug : IsFill(segment) ? filled : null;
            if (cells is null)
            {
                continue;
            }

            foreach (var target in Segments.CellsOf(id))
            {
                cells.Add(target.Cell.Value);
            }
        }

        return new MovedCells(Indices(dug), Indices(filled));
    }

    private static ImmutableArray<CellIndex> Indices(SortedSet<int> cells) =>
        [.. cells.Select(cell => new CellIndex(cell))];

    // Both are default together.
    private readonly record struct MovedCells(ImmutableArray<CellIndex> Dug, ImmutableArray<CellIndex> Filled);
}
