using System;
using TheGrass.Presentation.Text;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terraforming;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// Cancels the last terrain order the owner accepted, so that a trench that cannot be finished, such as one under
/// water, does not hold its cells for ever (story 088e). It belongs to the view thread.
/// </summary>
/// <param name="orders">Where the cancellations go, and where the queued confirmations are.</param>
/// <param name="isConfirming">Whether a confirmation is still being revalidated, before it reaches the queue.</param>
public sealed class TerrainOrderCancel(OrderTracker orders, Func<bool> isConfirming)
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

    // The last cancellation asked before the last confirmation: its rejection would hide what that one gave.
    private long _forgotten;

    /// <remarks>With a confirmation on its way the order remembered is no longer the last one (tools rule 6).</remarks>
    public bool CanCancel => !_asked && !isConfirming() && !IsConfirmationQueued() && IsUnfinished(_order);

    /// <returns>The key of the rejection of the last cancellation while the plan is still that one; else null.</returns>
    public TextKey? StatusOf(int planVersion) => _rejectedAt == planVersion ? Rejected : null;

    public void Remember(long order) => (_order, _asked) = (order, false);

    public void Forget() => (_rejectedAt, _forgotten) = (null, _given);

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
            if (order.State == OrderState.Rejected && order.Label.PlanId > _forgotten)
            {
                _rejectedAt = planVersion;
            }
        }
    }

    // Loops and not LINQ: they are asked every frame, and an idle frame reserves nothing.
    private bool IsConfirmationQueued()
    {
        for (var index = 0; index < orders.Queued.Count; index++)
        {
            if (orders.Queued[index].Label.ToolId == TerrainPlanController.ToolId)
            {
                return true;
            }
        }

        return false;
    }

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
