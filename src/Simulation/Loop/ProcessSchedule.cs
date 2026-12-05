using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace TheGrass.Simulation.Loop;

/// <summary>The single order of the processes of a game, built once at start-up (ADR-0002 D4).</summary>
public sealed class ProcessSchedule
{
    private readonly Dictionary<StepPhase, ReadOnlyCollection<ProcessDescriptor>> _byPhase;

    private ProcessSchedule(ILookup<StepPhase, ProcessDescriptor> ordered) =>
        _byPhase = Enum.GetValues<StepPhase>()
            .ToDictionary(phase => phase, phase => ordered[phase].ToList().AsReadOnly());

    /// <summary>
    /// Orders the processes of each phase topologically, ties broken by ordinal comparison of the id.
    /// Throws <see cref="InvalidOperationException"/>, naming the processes, on an invalid set.
    /// </summary>
    public static ProcessSchedule Build(IEnumerable<ProcessDescriptor> descriptors)
    {
        // Sorted first, so that neither the order nor the error reported depends on the registration.
        var sorted = descriptors.OrderBy(process => process.Id, StringComparer.Ordinal).ToList();
        var byId = IndexById(sorted);
        var predecessors = DeclaredPredecessors(sorted, byId);
        var phases = sorted.GroupBy(process => process.Phase).ToList();
        foreach (var phase in phases)
        {
            AddAnchorEdges(phase.ToList(), predecessors);
        }

        var ordered = phases.SelectMany(phase => Sort(phase.ToList(), predecessors));
        return new ProcessSchedule(ordered.ToLookup(process => process.Phase));
    }

    /// <summary>The processes of <paramref name="phase"/>, in the order they run.</summary>
    public IReadOnlyList<ProcessDescriptor> InPhase(StepPhase phase) =>
        _byPhase.TryGetValue(phase, out var processes) ? processes : [];

    private static Dictionary<string, ProcessDescriptor> IndexById(List<ProcessDescriptor> sorted)
    {
        var byId = new Dictionary<string, ProcessDescriptor>(StringComparer.Ordinal);
        foreach (var process in sorted)
        {
            if (!byId.TryAdd(process.Id, process))
            {
                throw new InvalidOperationException($"Process '{process.Id}' is declared twice.");
            }
        }

        return byId;
    }

    // For every id, the ids that have to run before it.
    private static Dictionary<string, SortedSet<string>> DeclaredPredecessors(
        List<ProcessDescriptor> sorted, Dictionary<string, ProcessDescriptor> byId)
    {
        var predecessors = sorted.ToDictionary(
            process => process.Id, _ => new SortedSet<string>(StringComparer.Ordinal), StringComparer.Ordinal);
        foreach (var process in sorted)
        {
            foreach (var other in process.After)
            {
                RejectUnusableEdge(process, other, byId);
                predecessors[process.Id].Add(other);
            }

            foreach (var other in process.Before)
            {
                RejectUnusableEdge(process, other, byId);
                predecessors[other].Add(process.Id);
            }
        }

        return predecessors;
    }

    private static void RejectUnusableEdge(
        ProcessDescriptor process, string other, Dictionary<string, ProcessDescriptor> byId)
    {
        if (!byId.TryGetValue(other, out var target))
        {
            throw new InvalidOperationException(
                $"Process '{process.Id}' declares an order with '{other}', which is not a process.");
        }

        if (target.Phase != process.Phase)
        {
            throw new InvalidOperationException(
                $"Process '{process.Id}' ({process.Phase}) declares an order with '{other}' ({target.Phase}), "
                + "which is in another phase.");
        }

        // A day close and a deferred day close never share a step (ADR-0002 D5), so an edge between
        // them would promise an order that no step can give. Other phases run their cadences together.
        if (process.Phase == StepPhase.Daily && target.Cadence != process.Cadence)
        {
            throw new InvalidOperationException(
                $"Process '{process.Id}' ({process.Cadence}) declares an order with '{other}' ({target.Cadence}), "
                + "which runs on other steps.");
        }
    }

    // An anchor is an edge with every other process of the phase, so a contradiction shows up as a cycle.
    private static void AddAnchorEdges(
        List<ProcessDescriptor> phase, Dictionary<string, SortedSet<string>> predecessors)
    {
        var first = Anchored(phase, Anchor.First);
        var last = Anchored(phase, Anchor.Last);
        foreach (var process in phase)
        {
            if (first is not null && process != first)
            {
                predecessors[process.Id].Add(first.Id);
            }

            if (last is not null && process != last)
            {
                predecessors[last.Id].Add(process.Id);
            }
        }
    }

    private static ProcessDescriptor? Anchored(List<ProcessDescriptor> phase, Anchor anchor)
    {
        var anchored = phase.Where(process => process.Anchor == anchor).ToList();
        if (anchored.Count > 1)
        {
            var names = string.Join(", ", anchored.Select(process => $"'{process.Id}'"));
            throw new InvalidOperationException(
                $"Phase {anchored[0].Phase} has more than one process anchored {anchor}: {names}.");
        }

        return anchored.SingleOrDefault();
    }

    // Quadratic, which is enough: it runs once at start-up over a few dozen processes.
    private static List<ProcessDescriptor> Sort(
        List<ProcessDescriptor> phase, Dictionary<string, SortedSet<string>> predecessors)
    {
        var pending = new List<ProcessDescriptor>(phase);
        var pendingIds = pending.Select(process => process.Id).ToHashSet(StringComparer.Ordinal);
        var ordered = new List<ProcessDescriptor>(phase.Count);
        while (pending.Count > 0)
        {
            // Pending stays in ordinal order, so the first ready process is the tie-break.
            var next = pending.Find(process => !predecessors[process.Id].Overlaps(pendingIds))
                ?? throw CycleError(pending[0].Id, pendingIds, predecessors);
            pending.Remove(next);
            pendingIds.Remove(next.Id);
            ordered.Add(next);
        }

        return ordered;
    }

    // Every pending process waits for another one, so walking backwards must close a loop.
    private static InvalidOperationException CycleError(
        string start, HashSet<string> pendingIds, Dictionary<string, SortedSet<string>> predecessors)
    {
        var path = new List<string>();
        var current = start;
        while (!path.Contains(current))
        {
            path.Add(current);
            current = predecessors[current].First(pendingIds.Contains);
        }

        var cycle = path.Skip(path.IndexOf(current)).Append(current).Reverse();
        return new InvalidOperationException(
            $"The processes form a cycle: {string.Join(" -> ", cycle.Select(id => $"'{id}'"))}.");
    }
}
