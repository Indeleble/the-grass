using System;
using TheGrass.Presentation.Text;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terraforming;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// Cancels the last terrain order the owner accepted, so that a trench that cannot be finished, such as one under
/// water, does not hold its cells for ever (story 088e). It belongs to the view thread.
/// </summary>
public sealed class TerrainOrderCancel(OrderTracker orders)
{
    private const string ToolId = "terrain_cancel";

    private static readonly TextKey Rejected = new("tools.cancel.rejected");

    private PublishedEarthworks? _earthworks;

    // 0 with no order: the ids of the owner start at 1.
    private long _order;
    private bool _asked;

    // Cancellations sent with no outcome yet.
    private int _waiting;
    private long _given;

    // The version of the plan the tool had when a rejection arrived: it is said until that plan changes.
    private int? _rejectedAt;

    public bool CanCancel => !_asked && IsUnfinished(_order);

    /// <returns>The key of the rejection of the last cancellation while the plan is still that one; else null.</returns>
    public TextKey? StatusOf(int planVersion) => _rejectedAt == planVersion ? Rejected : null;

    public void Remember(long order) => (_order, _asked) = (order, false);

    public void Forget() => _rejectedAt = null;

    public void Read(StepPublication publication)
    {
        ArgumentNullException.ThrowIfNull(publication);
        var published = publication.Shared<PublishedEarthworks>();
        if (published.Length > 0)
        {
            _earthworks = published[^1];
        }
    }

    public void Cancel()
    {
        if (!CanCancel)
        {
            return;
        }

        var command = new CancelWorkOrderCommand(new WorkOrderId(_order));
        orders.Submit(in command, new OrderLabel(ToolId, ++_given));
        _asked = true;
        _waiting++;
    }

    /// <summary>Takes the outcomes of the cancellations sent.</summary>
    public void Poll(int planVersion)
    {
        // A frame with none sent asks the tracker for nothing.
        if (_waiting == 0)
        {
            return;
        }

        foreach (var order in orders.TakeSettled(ToolId))
        {
            _waiting--;
            if (order.State == OrderState.Rejected)
            {
                _rejectedAt = planVersion;
            }
        }
    }

    // A loop and not LINQ: it is asked every frame, and an idle frame reserves nothing.
    private bool IsUnfinished(long id)
    {
        if (_earthworks is null)
        {
            return false;
        }

        foreach (var order in _earthworks.Orders)
        {
            if (order.Id == id)
            {
                return order.IsUnfinished;
            }
        }

        return false;
    }
}
