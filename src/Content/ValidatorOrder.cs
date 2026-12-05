using System;
using System.Collections.Generic;
using System.Linq;

namespace TheGrass.Content;

/// <summary>The order the cross validators run in: topological, with ties broken by the ordinal order of their ids.</summary>
internal static class ValidatorOrder
{
    /// <exception cref="InvalidOperationException">
    /// A repeated id, an unknown table or validator, or a cycle.
    /// </exception>
    public static List<ICrossValidator> Of(IReadOnlyList<ICrossValidator> validators, IReadOnlySet<string> tables)
    {
        var pending = validators.OrderBy(validator => validator.Id, StringComparer.Ordinal).ToList();
        RejectWhatCannotBeOrdered(pending, tables);
        var ordered = new List<ICrossValidator>();
        var done = new HashSet<string>(StringComparer.Ordinal);
        while (pending.Count > 0)
        {
            // The first ready one in the sorted list.
            var next = pending.Find(validator => validator.RunsAfter.All(done.Contains))
                ?? throw new InvalidOperationException(ErrorMessages.ValidatorCycle(CycleAmong(pending)));
            pending.Remove(next);
            ordered.Add(next);
            done.Add(next.Id);
        }

        return ordered;
    }

    private static void RejectWhatCannotBeOrdered(List<ICrossValidator> sorted, IReadOnlySet<string> tables)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        if (sorted.Find(validator => !ids.Add(validator.Id)) is { } repeated)
        {
            throw new InvalidOperationException(ErrorMessages.RepeatedValidator(repeated.Id));
        }

        foreach (var validator in sorted)
        {
            if (validator.Reads.FirstOrDefault(table => !tables.Contains(table)) is { } table)
            {
                throw new InvalidOperationException(ErrorMessages.ValidatorReadsUnknownTable(validator.Id, table));
            }

            if (validator.RunsAfter.FirstOrDefault(other => !ids.Contains(other)) is { } other)
            {
                throw new InvalidOperationException(ErrorMessages.ValidatorAfterUnknownOne(validator.Id, other));
            }
        }
    }

    /// <param name="stuck">Validators none of which can run: each waits for another of them.</param>
    /// <returns>One cycle, from its first id in ordinal order and back to it.</returns>
    private static IEnumerable<string> CycleAmong(List<ICrossValidator> stuck)
    {
        var byId = stuck.ToDictionary(validator => validator.Id, StringComparer.Ordinal);
        var path = new List<string>();

        // Following what each one waits for ends up going round.
        var id = stuck[0].Id;
        while (!path.Contains(id))
        {
            path.Add(id);
            id = byId[id].RunsAfter.Where(byId.ContainsKey).Min(StringComparer.Ordinal)!;
        }

        var cycle = path[path.IndexOf(id)..];
        var start = cycle.IndexOf(cycle.Min(StringComparer.Ordinal)!);
        return cycle.Skip(start).Concat(cycle.Take(start + 1));
    }
}
