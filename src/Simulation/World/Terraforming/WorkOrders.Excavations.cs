using System.Collections.Immutable;
using TheGrass.Simulation.Publication;

namespace TheGrass.Simulation.World.Terraforming;

// What is published of what has been dug (terraforming, "the shape of what is dug").
public sealed partial class WorkOrders
{
    /// <summary>The excavation shapes to publish, order by order by ascending id: ended orders keep theirs, since
    /// what they dug stays; an order cancelled without having dug has none.</summary>
    internal ImmutableArray<PublishedExcavation> ExcavationsToPublish()
    {
        var published = ImmutableArray.CreateBuilder<PublishedExcavation>();
        foreach (var row in _table.LiveRows)
        {
            if (ShowsExcavations(row))
            {
                published.Add(new PublishedExcavation(_table.IdAt(row).Value, _shapes[row], []));
            }
        }

        return published.ToImmutable();
    }

    /// <summary>Whether <see cref="ExcavationsToPublish"/> would give the same again; without allocating.</summary>
    internal bool StillPublishesExcavations(ImmutableArray<PublishedExcavation> published)
    {
        var at = 0;
        foreach (var row in _table.LiveRows)
        {
            if (!ShowsExcavations(row))
            {
                continue;
            }

            // The shapes of an order never change, so the same order is the same shapes.
            if (at == published.Length || published[at++].Order != _table.IdAt(row).Value)
            {
                return false;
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
