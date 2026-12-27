using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// Erasing in Edit (drawing tools, rules 4, 6, 8 and 15): marks what is selected, sends what is marked in a single
/// order and gives it back if the order is turned down. It belongs to the view thread.
/// </summary>
/// <param name="plan">The plan of the roads: with strokes in it nothing is marked.</param>
/// <param name="footbridgeTypeId">The road type of the footbridges, when the content has one.</param>
public sealed class RoadEditController(ToolPlan plan, IPlayerCommandInbox inbox, int? footbridgeTypeId)
{
    private const string ToolId = "roads.edit";

    // The sections of each order in the queue, in the order given, so that they can come back (rule 8).
    private readonly List<(CommandTicket Ticket, IReadOnlyList<long> Sections)> _sent = [];
    private readonly OrderTracker _orders = new(inbox);
    private readonly RoadEditMarks _marks = new(footbridgeTypeId);

    /// <summary>The sections marked, by ascending id; a new list whenever it changes.</summary>
    public IReadOnlyList<long> Marked => _marks.Marked;

    /// <summary>The sections of the orders not applied yet, by ascending id; a new list whenever it changes.</summary>
    public IReadOnlyList<long> Queued { get; private set; } = [];

    public bool CanUndo => _marks.CanUndo;

    public bool CanRedo => _marks.CanRedo;

    /// <summary>Why the last order was turned down, until the player acts on the marks again; null if none was.</summary>
    public ReasonCode? Rejection { get; private set; }

    /// <summary>The version the plan had when <see cref="Rejection"/> arrived.</summary>
    public int PlanVersionAtRejection { get; private set; }

    /// <summary>How many marks were lost on their own since the player last acted on the marks.</summary>
    public int LostMarks { get; private set; }

    /// <summary>The version the plan had when the last of <see cref="LostMarks"/> was lost.</summary>
    public int PlanVersionAtLoss { get; private set; }

    /// <summary>Marks what is selected.</summary>
    /// <returns>Why nothing could be marked; none also if it was all marked or in the queue already.</returns>
    public EraseRefusal Mark(RoadSelection selection)
    {
        // [PREGUNTA: aplicada la recomendada] The plan does not mix strokes and erasures yet.
        if (plan.HasContent)
        {
            return EraseRefusal.PendingStrokes;
        }

        var before = _marks.Marked;
        var refusal = _marks.Mark(selection, Queued);
        if (!ReferenceEquals(before, _marks.Marked))
        {
            ForgetNotices();
        }

        return refusal;
    }

    public void Undo()
    {
        _marks.Undo();
        ForgetNotices();
    }

    public void Redo()
    {
        _marks.Redo();
        ForgetNotices();
    }

    public void Discard()
    {
        _marks.Clear();
        ForgetNotices();
    }

    /// <summary>Sends every marked section in one order and leaves the tool without marks.</summary>
    public void Confirm()
    {
        if (Marked.Count == 0)
        {
            return;
        }

        var sections = Marked;
        var command = new DeleteSegmentsCommand([.. sections.Select(id => new RoadSectionId(id))]);
        _sent.Add((_orders.Submit(in command, new OrderLabel(ToolId, PlanId: 0)), sections));
        RefreshQueued();
        _marks.Clear();
        ForgetNotices();
    }

    /// <summary>Called once with every publication, also with the tool closed.</summary>
    /// <param name="network">The road network of the latest publication that carried one; null before the first.</param>
    public void PublicationApplied(StepPublication publication, PublishedRoadNetwork? network)
    {
        ArgumentNullException.ThrowIfNull(publication);

        // The network first: what an order gives back is what is live after it.
        if (network is not null && _marks.Take(network, Queued) is > 0 and var lost)
        {
            LostMarks += lost;
            PlanVersionAtLoss = plan.Version;
        }

        _orders.Read(publication);
        foreach (var order in _orders.TakeSettled(ToolId))
        {
            Settle(order);
        }
    }

    private void Settle(TrackedOrder order)
    {
        var index = _sent.FindIndex(sent => sent.Ticket == order.Ticket);
        var sections = _sent[index].Sections;
        _sent.RemoveAt(index);
        RefreshQueued();
        if (order.State != OrderState.Applied)
        {
            _marks.Return(sections, Queued);
            (Rejection, PlanVersionAtRejection) = (order.Reason, plan.Version);
        }
    }

    private void RefreshQueued() => Queued = [.. _sent.SelectMany(sent => sent.Sections).Order()];

    private void ForgetNotices() => (Rejection, LostMarks) = (null, 0);
}
