using System.Collections.Generic;
using System.Linq;

namespace TheGrass.Simulation.Roads;

/// <summary>
/// The stop of each end of a plan: the ends that join each other, directly or through others, share one (rule 11,
/// «Unión de extremos»; story 074). An end the network places stays there. The rest of its group take, in this
/// order: that place; a new node at a foot on the inside of a section of the plan; a drawn point, of an end that
/// reaches for no other when there is one (story 069). Ties go to the first (section, end) of the plan.
/// </summary>
internal static class PlanEndGroups
{
    public static int EndIndex(int section, bool isItsEnd) => (2 * section) + (isItsEnd ? 1 : 0);

    /// <returns>
    /// The stops of the start and the end of each section, and the ends moved onto the inside of another one, which
    /// passes through them.
    /// </returns>
    public static ((RoadStop Start, RoadStop End)[] Ends, List<PlanEndJoin> Joins) Resolve(
        IReadOnlyList<SectionEnds> sections)
    {
        var ends = sections.SelectMany(section => new[] { section.Start, section.End }).ToArray();
        var stops = new RoadStop[ends.Length];
        var joins = new List<PlanEndJoin>();
        foreach (var members in GroupsOf(ends))
        {
            Place(ends, members, stops, joins);
        }

        return ([.. sections.Select((_, i) => (stops[EndIndex(i, false)], stops[EndIndex(i, true)]))], joins);
    }

    // Union of sets, each named by its lowest end; the members of each are in the order of the plan.
    private static IEnumerable<int[]> GroupsOf(ProposedEnd[] ends)
    {
        var parents = Enumerable.Range(0, ends.Length).ToArray();
        for (var i = 0; i < ends.Length; i++)
        {
            if (ends[i].JoinedEnd is { } other)
            {
                var (first, second) = (RootOf(parents, i), RootOf(parents, other));
                parents[int.Max(first, second)] = int.Min(first, second);
            }
        }

        return Enumerable.Range(0, ends.Length).GroupBy(i => RootOf(parents, i)).Select(group => group.ToArray());
    }

    private static int RootOf(int[] parents, int member)
    {
        while (parents[member] != member)
        {
            member = parents[member] = parents[parents[member]];
        }

        return member;
    }

    private static void Place(ProposedEnd[] ends, int[] members, RoadStop[] stops, List<PlanEndJoin> joins)
    {
        var network = members.Select(i => ends[i].Network).FirstOrDefault(stop => stop is not null);
        var foot = network is null ? FootOfTheGroup(ends, members) : null;
        var shared = network ?? SharedNode(ends, members, foot);
        foreach (var i in members)
        {
            stops[i] = ends[i].Network ?? shared;
            if (foot is { } on)
            {
                joins.Add(new(i / 2, on.Section, on.Foot));
            }
        }
    }

    // A section with an end in the group cannot also pass through its node: it would cross itself there.
    private static PlanFoot? FootOfTheGroup(ProposedEnd[] ends, int[] members) =>
        members.Select(i => ends[i].Interior)
            .FirstOrDefault(foot => foot is { } on && members.All(i => i / 2 != on.Section));

    private static RoadStop SharedNode(ProposedEnd[] ends, int[] members, PlanFoot? foot)
    {
        var chosen = members.Where(i => foot is null ? ends[i].JoinedEnd is null : ends[i].Interior == foot)
            .DefaultIfEmpty(members[0]).First();
        var point = ends[chosen].Point;

        return new(RoadStopKind.NewNode, foot?.Foot ?? point.Position, 0, point.HeightTenthMm, false);
    }
}
