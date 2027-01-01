using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

/// <summary>Where the ends of a plan go once those that join each other agree.</summary>
/// <param name="Ends">The stops of the start and the end of each section.</param>
/// <param name="Joins">The ends moved onto the inside of another section, which passes through them.</param>
/// <param name="Meetings">
/// The sections that meet at one of those stops: where two of them cross closer than the spacing to it, that is it.
/// </param>
internal sealed record PlanEndStops(
    (RoadStop Start, RoadStop End)[] Ends, List<PlanEndJoin> Joins, List<PlanEndJoin> Meetings);

/// <summary>
/// The stop of each end of a plan: the ends that join each other, directly or through others, share one (rule 11,
/// «Unión de extremos»; story 074). With a node of the plan in it, the group takes its point (CA-H079-7b). Otherwise it
/// takes, in this order: the place the network gives one of its ends; a new node at a foot on the inside of a section
/// of the plan, first that of an end that reaches for no other; a drawn point, that of the section a discarded foot lay
/// on, else of an end that reaches for no other (story 069).
/// Of each kind, the first one every end accepts; ties go to the first (section, end), in the order the plan is
/// resolved in (RoadPlanTopology.Resolve).
/// Ends are grouped from the closest pair on. No group holds both ends of a section, and none drags an end through
/// others further than its join distance, half the sum of the two widths: only an end it joins directly takes it
/// wherever that one goes.
/// </summary>
internal static class PlanEndGroups
{
    public static int EndIndex(int section, bool isItsEnd) => (2 * section) + (isItsEnd ? 1 : 0);

    private static int SectionOf(int endIndex) => endIndex / 2;

    public static PlanEndStops Resolve(IReadOnlyList<SectionEnds> sections, long spacingSquared) =>
        new Grouping(sections, spacingSquared).Resolve();

    /// <summary>The stop a group of ends shares, with the end that gives it and the foot it is on, if any.</summary>
    private readonly record struct Shared(RoadStop Stop, int Giver, PlanFoot? Foot);

    private sealed class Grouping
    {
        private readonly ProposedEnd[] _ends;
        private readonly int[] _widthsMm;
        private readonly long _spacingSquared;
        // The members of the group of each end, in the order of the plan.
        private readonly int[][] _groups;

        public Grouping(IReadOnlyList<SectionEnds> sections, long spacingSquared)
        {
            _ends = [.. sections.SelectMany(section => new[] { section.Start, section.End })];
            _widthsMm = [.. sections.SelectMany(section => new[] { section.WidthMm, section.WidthMm })];
            _spacingSquared = spacingSquared;
            _groups = [.. Enumerable.Range(0, _ends.Length).Select(i => new[] { i })];
        }

        public PlanEndStops Resolve()
        {
            foreach (var (first, second) in Links())
            {
                Unite(first, second);
            }

            var result = new PlanEndStops(new (RoadStop, RoadStop)[_ends.Length / 2], [], []);
            for (var i = 0; i < _ends.Length; i++)
            {
                if (_groups[i][0] == i)
                {
                    Place(_groups[i], result);
                }
            }

            return result;
        }

        // The pairs of ends that ask to join, the closest first.
        private IEnumerable<(int First, int Second)> Links()
        {
            var indices = Enumerable.Range(0, _ends.Length);
            var reached = indices.Where(i => _ends[i].JoinedEnd is not null).Select(i => (First: i, Second: _ends[i].JoinedEnd!.Value));
            var onOneRoad = indices.SelectMany(i => indices.Skip(i + 1).Where(j => AreOneCrossing(i, j)).Select(j => (First: i, Second: j)));

            return reached.Concat(onOneRoad)
                .OrderBy(link => SquaredDistance(link.First, _ends[link.Second].Point.Position))
                .ThenBy(link => int.Min(link.First, link.Second))
                .ThenBy(link => int.Max(link.First, link.Second));
        }

        // Two ends drawn by hand that touch each other and the same road, as an X without the magnet.
        private bool AreOneCrossing(int first, int second) =>
            _ends[first].Point.Anchor.Kind == AnchorKind.None
            && _ends[second].Point.Anchor.Kind == AnchorKind.None
            && AreCloseOnOneRoad(_ends[first].Network, _ends[second].Network)
            && IsWithinJoinDistance(first, _ends[second].Point.Position, _widthsMm[second]);

        private bool AreCloseOnOneRoad(RoadStop? first, RoadStop? second) =>
            first is { Kind: RoadStopKind.OnSection } one && second is { Kind: RoadStopKind.OnSection } other
            && one.EntityId == other.EntityId
            && RoadPlanTopology.SquaredDistance(one.Position, other.Position) < _spacingSquared;

        private void Unite(int first, int second)
        {
            if (_groups[first] == _groups[second])
            {
                return;
            }

            int[] united = [.. _groups[first].Concat(_groups[second]).Order()];
            if (!CanShareAStop(united))
            {
                return;
            }

            foreach (var i in united)
            {
                _groups[i] = united;
            }
        }

        private bool CanShareAStop(int[] members) =>
            members.DistinctBy(SectionOf).Count() == members.Length && SharedBy(members) is not null;

        // An end takes what it asked for on its own (stories 069 and 074), and the place of an end it joins directly
        // on one road; anything else, only within its join distance.
        private bool Accepts(int end, Shared shared)
        {
            var own = _ends[end];
            if (own.IsPlanNode)
            {
                return own.Point.Position == shared.Stop.Position;
            }

            var isItsOwn = own.Network is { } place
                ? place.Identity == shared.Stop.Identity || AreOneCrossing(end, shared.Giver)
                : own.JoinedEnd == shared.Giver || (shared.Foot is { } foot && own.Interior == foot);
            var widthMm = _widthsMm[shared.Foot is { } on ? EndIndex(on.Section, false) : shared.Giver];

            return isItsOwn || IsWithinJoinDistance(end, shared.Stop.Position, widthMm);
        }

        private bool IsWithinJoinDistance(int end, Mm2 at, int otherWidthMm) =>
            RoadPlanEndJoins.Touch(SquaredDistance(end, at), _widthsMm[end], otherWidthMm);

        private long SquaredDistance(int end, Mm2 at) =>
            RoadPlanTopology.SquaredDistance(_ends[end].Point.Position, at);

        // The first of the places the group could take that every member accepts.
        private Shared? SharedBy(int[] members)
        {
            foreach (var shared in Candidates(members))
            {
                if (members.All(i => Accepts(i, shared)))
                {
                    return shared;
                }
            }

            return null;
        }

        // A group on the network takes one of its places, on one road; any other, a new node: at a foot, or else at
        // a drawn point. Never of a lower kind because none of the higher one suits every member.
        private IEnumerable<Shared> Candidates(int[] members)
        {
            // [PREGUNTA: aplicada la recomendada] A node of the plan never moves: the others go to it or stay out. Each
            // of its ends gives the same place, so that an end finds the one it joins among them. A section of the plan
            // it lies on passes through it, unless that one ends there too.
            var planNodes = members.Where(i => _ends[i].IsPlanNode).ToList();
            if (planNodes.Count > 0)
            {
                return planNodes.Select(i => _ends[i].Network is { } on
                    ? new Shared(on, i, null)
                    : NewNodeAt(i, _ends[i].Point.Position, StreetOf(i, members)));
            }

            var places = members.Where(i => _ends[i].Network is not null)
                .Select(i => new Shared(_ends[i].Network!.Value, i, null)).ToList();
            if (places.Count > 0)
            {
                return places.Where(chosen => places.All(other =>
                    other.Stop.Identity == chosen.Stop.Identity || AreCloseOnOneRoad(chosen.Stop, other.Stop)));
            }

            // The foot of an end that reaches for no other first: the one reaching moves to the one reached for
            // (story 069).
            var feet = members.Where(i => _ends[i].Interior is not null)
                .OrderBy(i => _ends[i].JoinedEnd is not null).ToList();
            // [PREGUNTA: aplicada la recomendada] Not on a section with an end in the group: that end would be moved
            // back to the middle of its own section, cutting it short. The group takes that end instead.
            var outside = feet.Where(i => members.All(other => SectionOf(other) != _ends[i].Interior!.Value.Section))
                .ToList();
            if (outside.Count > 0)
            {
                return outside.Select(i => NewNodeAt(i, _ends[i].Interior!.Value.Foot, _ends[i].Interior));
            }

            var drawn = feet.Count > 0
                ? feet.SelectMany(i => members.Where(end => SectionOf(end) == _ends[i].Interior!.Value.Section)).Distinct()
                : members.OrderBy(i => _ends[i].JoinedEnd is not null);

            return drawn.Select(i => NewNodeAt(i, _ends[i].Point.Position, null));
        }

        private PlanFoot? StreetOf(int planNode, int[] members) =>
            _ends[planNode].Interior is { } street && members.All(i => SectionOf(i) != street.Section) ? street : null;

        private Shared NewNodeAt(int giver, Mm2 at, PlanFoot? foot) =>
            new(new(RoadStopKind.NewNode, at, 0, _ends[giver].Point.HeightTenthMm, false), giver, foot);

        private void Place(int[] members, PlanEndStops result)
        {
            // An end alone keeps its own; a group was only formed with a place to share.
            var shared = members.Length > 1 ? SharedBy(members)!.Value : Candidates(members).First();
            foreach (var i in members)
            {
                if (i % 2 == 0)
                {
                    result.Ends[SectionOf(i)].Start = shared.Stop;
                }
                else
                {
                    result.Ends[SectionOf(i)].End = shared.Stop;
                }

                if (shared.Foot is { } on)
                {
                    result.Joins.Add(new(SectionOf(i), on.Section, on.Foot));
                    result.Meetings.Add(new(SectionOf(i), on.Section, on.Foot));
                }

                result.Meetings.AddRange(members.Where(other => other > i)
                    .Select(other => new PlanEndJoin(SectionOf(i), SectionOf(other), shared.Stop.Position)));
            }
        }
    }
}
