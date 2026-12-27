#pragma warning disable CA1822 // Signatures only: the behaviour comes in the next commit.
using System.Collections.Generic;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// Erasing in Edit (drawing tools, rules 4, 6, 8 and 15): marks what is selected, sends what is marked in a single
/// order and gives it back if the order is turned down. It belongs to the view thread.
/// </summary>
/// <param name="plan">The plan of the roads: with strokes in it nothing is marked.</param>
/// <param name="footbridgeTypeId">The road type of the footbridges, when the content has one.</param>
public sealed class RoadEditController(ToolPlan plan, IPlayerCommandInbox inbox, int? footbridgeTypeId)
{
    private readonly OrderTracker _orders = new(inbox);
    private readonly RoadEditMarks _marks = new(footbridgeTypeId);

    /// <summary>The sections marked, by ascending id; a new list whenever it changes.</summary>
    public IReadOnlyList<long> Marked => _marks.Marked;

    /// <summary>The sections of the orders not applied yet, by ascending id; a new list whenever it changes.</summary>
    public IReadOnlyList<long> Queued { get; private set; } = [];

    public bool CanUndo => _marks.CanUndo;

    public bool CanRedo => _marks.CanRedo;

    /// <summary>Why the last order was turned down, until the player changes the marks or confirms; null if none was.
    /// </summary>
    public ReasonCode? Rejection { get; private set; }

    /// <summary>How many marked sections went away on their own since the player last changed the marks or confirmed.
    /// </summary>
    public int LostMarks { get; private set; }

    /// <summary>Marks what is selected.</summary>
    /// <returns>Why nothing could be marked; none also if it was all marked or in the queue already.</returns>
    public EraseRefusal Mark(RoadSelection selection) =>
        plan.HasContent && _orders.Queued.Count < 0 ? EraseRefusal.PendingStrokes : EraseRefusal.None;

    public void Undo()
    {
    }

    public void Redo()
    {
    }

    public void Discard()
    {
    }

    /// <summary>Sends every marked section in one order and leaves the tool without marks.</summary>
    public void Confirm()
    {
    }

    /// <summary>Called once with every publication, also with the tool closed.</summary>
    /// <param name="network">The road network of the latest publication that carried one; null before the first.</param>
    public void PublicationApplied(StepPublication publication, PublishedRoadNetwork? network)
    {
    }
}
