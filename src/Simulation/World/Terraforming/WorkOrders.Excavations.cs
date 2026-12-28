using System.Collections.Immutable;

namespace TheGrass.Simulation.World.Terraforming;

// What is published of what has been dug (terraforming, "the shape of what is dug").
public sealed partial class WorkOrders
{
    /// <summary>The excavation shapes to publish, order by order by ascending id: ended orders keep theirs, since
    /// what they dug stays; an order cancelled without having dug has none.</summary>
    internal ImmutableArray<ExcavationShape> ExcavationsToPublish()
    {
        var published = ImmutableArray.CreateBuilder<ExcavationShape>();
        foreach (var row in _table.LiveRows)
        {
            if (ShowsExcavations(row))
            {
                published.AddRange(_shapes[row]);
            }
        }

        return published.ToImmutable();
    }

    /// <summary>Whether <see cref="ExcavationsToPublish"/> would give the same again; without allocating.</summary>
    internal bool StillPublishesExcavations(ImmutableArray<ExcavationShape> published)
    {
        var at = 0;
        foreach (var row in _table.LiveRows)
        {
            if (!ShowsExcavations(row))
            {
                continue;
            }

            foreach (var shape in _shapes[row])
            {
                // A shape keeps its arrays, so their references tell.
                if (at == published.Length || published[at++] != shape)
                {
                    return false;
                }
            }
        }

        return at == published.Length;
    }

    private bool ShowsExcavations(int row) =>
        !_shapes[row].IsDefaultOrEmpty && (_states[row] != WorkOrderState.Cancelled || HasDug(row));

    // The ground changes when a segment is finished, never before.
    private bool HasDug(int row)
    {
        foreach (var id in Segments.Of(_table.IdAt(row)))
        {
            Segments.TryGet(id, out var segment);
            if (segment is { Task: SegmentTask.Cut, State: SegmentState.Finished })
            {
                return true;
            }
        }

        return false;
    }
}
