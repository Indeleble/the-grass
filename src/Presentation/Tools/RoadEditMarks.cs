using System;
using System.Collections.Generic;
using System.Linq;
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
    private const int BranchesOfAPlainNode = 2;

    // What each mark added, by step.
    private readonly List<HashSet<long>> _done = [];

    // The last one is the first to be done again.
    private readonly List<HashSet<long>> _undone = [];

    private PublishedRoadNetwork? _network;
    private Dictionary<long, PublishedRoadSection> _live = [];

    /// <summary>By ascending id; a new list whenever it changes.</summary>
    public IReadOnlyList<long> Marked { get; private set; } = [];

    public bool CanUndo => _done.Count > 0;

    public bool CanRedo => _undone.Count > 0;

    /// <summary>Marks what is selected, as one step if it adds something.</summary>
    /// <param name="queued">The sections of the orders in the queue, which are not marked again.</param>
    public EraseRefusal Mark(RoadSelection selection, IReadOnlyCollection<long> queued)
    {
        ArgumentNullException.ThrowIfNull(queued);
        var (pointedAt, refusal) = SectionsOf(selection);
        if (refusal != EraseRefusal.None)
        {
            return refusal;
        }

        var sections = pointedAt.SelectMany(WithWhatItReplaces).Concat(WorksOf(pointedAt)).ToHashSet();
        if (sections.Any(id => !CanEnd(_live[id])))
        {
            return EraseRefusal.NotErasable;
        }

        sections.ExceptWith(queued);
        Add(sections);
        return EraseRefusal.None;
    }

    /// <summary>Marks again, as one step, those that are still live and can still be erased.</summary>
    /// <param name="queued">The sections of the orders still in the queue.</param>
    public void Return(IEnumerable<long> sections, IReadOnlyCollection<long> queued)
    {
        ArgumentNullException.ThrowIfNull(queued);
        Add(StillErasable(sections, queued));
    }

    public void Undo() => Move(_done, _undone);

    public void Redo() => Move(_undone, _done);

    /// <summary>Removes every mark and its steps.</summary>
    public void Clear()
    {
        _done.Clear();
        _undone.Clear();
        Refresh();
    }

    /// <summary>Takes the network of the latest publication.</summary>
    /// <param name="queued">The sections of the orders in the queue.</param>
    /// <returns>How many marks were lost: of sections no longer live or that can no longer be erased.</returns>
    public int Take(PublishedRoadNetwork network, IReadOnlyCollection<long> queued)
    {
        ArgumentNullException.ThrowIfNull(network);
        ArgumentNullException.ThrowIfNull(queued);
        if (ReferenceEquals(network, _network))
        {
            return 0;
        }

        // A section and its works are one thing to the player, as they were before this network.
        var worksOfMarked = WorksOf(Marked.Select(id => _live[id])).ToHashSet();

        _network = network;
        _live = network.Sections.Where(IsLive).ToDictionary(section => section.Id);
        var lost = Marked.Count(id => !IsStillErasable(id) && !worksOfMarked.Contains(id));
        BringUpToDate(_done, queued);
        BringUpToDate(_undone, queued);
        DropStepsThatAddNothing();
        Refresh();
        return lost;
    }

    private (IReadOnlyList<PublishedRoadSection> Sections, EraseRefusal Refusal) SectionsOf(RoadSelection selection) =>
        selection.Kind switch
        {
            RoadSelectionKind.Road => ([], EraseRefusal.WholeRoad),
            RoadSelectionKind.Section when _live.TryGetValue(selection.Id, out var section) => ([section], EraseRefusal.None),
            RoadSelectionKind.Node => SectionsAt(selection.Id),
            _ => ([], EraseRefusal.NothingThere),
        };

    private (IReadOnlyList<PublishedRoadSection> Sections, EraseRefusal Refusal) SectionsAt(long node)
    {
        var sections = _live.Values.Where(section => section.Start == node || section.End == node).ToList();

        return (sections, BranchesAt(node, sections) switch
        {
            0 => EraseRefusal.NothingThere,
            BranchesOfAPlainNode => EraseRefusal.TwoBranchNode,
            _ => EraseRefusal.None,
        });
    }

    /// <summary>How many branches leave a node, among the live sections that touch it.</summary>
    internal static int BranchesAt(long node, IEnumerable<PublishedRoadSection> sections)
    {
        // The works that replace a section of the node are the same branch as it. A road closed on the node has two.
        var replacing = sections.Select(section => section.ReplacedBy).ToHashSet();

        return sections.Where(section => !replacing.Contains(section.Id))
            .Sum(section => (section.Start == node ? 1 : 0) + (section.End == node ? 1 : 0));
    }

    // Works are erased with every section they were going to replace.
    private IEnumerable<long> WithWhatItReplaces(PublishedRoadSection section) =>
        _live.Values.Where(other => other.ReplacedBy == section.Id).Select(other => other.Id).Prepend(section.Id);

    // Erasing a section ends the works that were going to replace it.
    private IEnumerable<long> WorksOf(IEnumerable<PublishedRoadSection> sections) =>
        sections.Select(section => section.ReplacedBy).OfType<long>().Where(_live.ContainsKey);

    // As RoadEliminations.CanEnd, but for the orders, which are not published: the simulation checks those.
    private bool CanEnd(PublishedRoadSection section) => section.State switch
    {
        PublishedRoadSectionState.Dismantling => false,
        PublishedRoadSectionState.Built or PublishedRoadSectionState.Cut or PublishedRoadSectionState.BeingReplaced =>
            section.TypeId != footbridgeTypeId,
        _ => true,
    };

    internal static bool IsLive(PublishedRoadSection section) => section.State is not (
        PublishedRoadSectionState.Cancelled or PublishedRoadSectionState.Split
        or PublishedRoadSectionState.Dismantled or PublishedRoadSectionState.Replaced);

    private void Add(HashSet<long> sections)
    {
        sections.ExceptWith(Marked);
        if (sections.Count == 0)
        {
            return;
        }

        _done.Add(sections);
        _undone.Clear();
        Refresh();
    }

    private void Move(List<HashSet<long>> from, List<HashSet<long>> to)
    {
        if (from.Count == 0)
        {
            return;
        }

        to.Add(from[^1]);
        from.RemoveAt(from.Count - 1);
        Refresh();
    }

    private bool IsStillErasable(long id) => _live.TryGetValue(id, out var section) && CanEnd(section);

    // The sections of a step that can still be erased, with the works that replace them now and are not in the queue.
    private HashSet<long> StillErasable(IEnumerable<long> sections, IReadOnlyCollection<long> queued)
    {
        var erasable = sections.Where(IsStillErasable).ToHashSet();
        var works = WorksOf(erasable.Select(id => _live[id])).Where(IsStillErasable).Except(queued).ToList();
        erasable.UnionWith(works);
        return erasable;
    }

    private void BringUpToDate(List<HashSet<long>> steps, IReadOnlyCollection<long> queued)
    {
        for (var i = 0; i < steps.Count; i++)
        {
            steps[i] = StillErasable(steps[i], queued);
        }
    }

    private void DropStepsThatAddNothing()
    {
        var marked = new HashSet<long>();
        _done.RemoveAll(step => !AddsTo(marked, step));
        for (var i = _undone.Count - 1; i >= 0; i--)
        {
            if (!AddsTo(marked, _undone[i]))
            {
                _undone.RemoveAt(i);
            }
        }
    }

    private static bool AddsTo(HashSet<long> marked, HashSet<long> step)
    {
        var before = marked.Count;
        marked.UnionWith(step);
        return marked.Count > before;
    }

    private void Refresh()
    {
        long[] marked = [.. _done.SelectMany(step => step).Distinct().Order()];
        if (!marked.AsSpan().SequenceEqual(Marked.ToArray()))
        {
            Marked = marked;
        }
    }
}
