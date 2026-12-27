#pragma warning disable CA1822 // Signatures only: the behaviour comes in the next commit.
using System.Collections.Generic;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.Tools;

/// <summary>Why deleting marked nothing.</summary>
public enum EraseRefusal
{
    None,

    /// <summary>Nothing is selected, or nothing of it is left.</summary>
    NothingThere,

    /// <summary>The plan of the roads has strokes not confirmed: it does not mix them with erasures.</summary>
    PendingStrokes,

    /// <summary>A whole road is erased section by section.</summary>
    WholeRoad,

    /// <summary>A node of two branches: one of its sections has to be chosen.</summary>
    TwoBranchNode,

    /// <summary>One of its sections is being dismantled or is a finished footbridge.</summary>
    NotErasable,
}

/// <summary>
/// The sections marked to be erased in Edit (drawing tools, rules 6 and 15): what is drawn, counted and sent is the
/// union of the steps, whatever the order they were marked in. It belongs to the view thread.
/// </summary>
/// <param name="footbridgeTypeId">The road type of the footbridges, when the content has one.</param>
public sealed class RoadEditMarks(int? footbridgeTypeId)
{
    /// <summary>By ascending id; a new list whenever it changes.</summary>
    public IReadOnlyList<long> Marked { get; private set; } = [];

    public bool CanUndo => false;

    public bool CanRedo => false;

    /// <summary>Marks what is selected, as one step if it adds something.</summary>
    /// <param name="queued">The sections of the orders in the queue, which are not marked again.</param>
    public EraseRefusal Mark(RoadSelection selection, IReadOnlyCollection<long> queued) => EraseRefusal.None;

    /// <summary>Marks again, as one step, those that are still live.</summary>
    public void Return(IEnumerable<long> sections)
    {
    }

    public void Undo()
    {
    }

    public void Redo()
    {
    }

    /// <summary>Removes every mark and its steps.</summary>
    public void Clear()
    {
    }

    /// <summary>Takes the network of the latest publication.</summary>
    /// <returns>How many marked sections were no longer live, and lost their mark.</returns>
    public int Take(PublishedRoadNetwork network) => footbridgeTypeId is null ? 0 : 0;
}
