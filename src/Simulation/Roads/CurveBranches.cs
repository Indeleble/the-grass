using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

/// <summary>
/// How far the branches of the junctions of a plan go: the branch of a road that ends at a node of a curve goes on
/// through it, road after road, until the cut of its junction fits (tool rule 11; story 079b). Pure.
/// </summary>
internal sealed class BranchChains
{
    // Technical value: two points worked out from either end of one road are each rounded to the millimetre.
    private const int GapMm = 2;

    private readonly PlanJunctionSet _set;

    // The junctions as they are fused, which does not depend on how far their branches go on: only roads that join
    // two nodes directly fuse them, and the cores are read from the first line or arc.
    private readonly List<Union> _unions = [];

    // Only looked up, never walked.
    private readonly Dictionary<RoadStop, int> _unionOf = [];
    private readonly Dictionary<(Mm2 Node, long Name), CurveChain> _chains = [];
    private readonly List<RoadStop> _missing = [];
    private readonly long _widestNeedMm;

    /// <param name="fused">The junctions of the set with branches that do not go on.</param>
    public BranchChains(PlanJunctionSet set, IReadOnlyList<CompoundJunction> fused)
    {
        _set = set;
        foreach (var junction in fused)
        {
            var nodes = junction.NodeIds.ToArray().Select(set.NodeOf).ToArray();
            foreach (var node in nodes)
            {
                _unionOf[node] = _unions.Count;
            }

            _unions.Add(new(nodes, NeedOf(nodes)));
        }

        _widestNeedMm = _unions.Select(union => union.NeedMm).DefaultIfEmpty().Max();
    }

    /// <summary>Whether any branch goes on past the end of its road, or ends loose before its cut.</summary>
    public bool GoOn { get; private set; }

    /// <summary>The nodes that are not in the set and that a branch would go on through.</summary>
    public IReadOnlyList<RoadStop> Missing => _missing;

    /// <summary>The branches of a node of a junction, each as far as its cut may ask.</summary>
    public JunctionBranch[] At(RoadStop node) => [.. _set.BranchesAt(node).Select(branch => Continued(node, branch))];

    /// <summary>The roads a branch of <see cref="At"/> takes, by its node and its name.</summary>
    public CurveChain RoadsOf(Mm2 node, long name) => _chains[(node, name)];

    /// <summary>The nodes the branches of a node go through and end at, no further than its cut may ask.</summary>
    public IEnumerable<RoadStop> NodesReachedFrom(RoadStop node) => _set.BranchesAt(node)
        .Select(branch => ChainFrom(node, branch.SegmentId))
        .SelectMany(chain => chain.Links.Take(TakenOf(chain)))
        .SelectMany(link => new[] { link.Edge.From, link.Edge.To });

    // What the cut asks for at most, whatever its branches measure: the core of the widest corner, and the way between
    // the nodes of a fused junction.
    private long NeedOf(RoadStop[] nodes)
    {
        var core = nodes.Max(node =>
            JunctionBuilder.CoreRadius(_set.PositionOf(node), _set.BranchesAt(node), _set.Rules.JunctionShape));
        var apart = nodes.SelectMany(node => nodes.Select(other =>
            BranchAxis.LengthBetween(_set.PositionOf(node), _set.PositionOf(other)))).Max();

        return core + apart;
    }

    private JunctionBranch Continued(RoadStop node, JunctionBranch branch)
    {
        var chain = ChainFrom(node, branch.SegmentId);
        AskForTheEndOf(chain);
        var extent = ExtentOf(chain, branch);
        var links = chain.Links.GetRange(0, extent.Taken);
        _chains[(_set.PositionOf(node), extent.Name)] = chain with { Links = links };
        var endsLoose = EndsLoose(chain, extent.Taken);
        if (extent.Taken == 1 && extent.LimitMm == long.MaxValue)
        {
            GoOn |= endsLoose;

            return branch with { SegmentId = extent.Name, EndsLoose = endsLoose };
        }

        GoOn = true;
        var stretches = BranchStretches.UpTo(
            _set.PositionOf(node), links.SelectMany(link => _set.StretchesOf(link.Edge, link.Entry)), extent.LimitMm, extent.IsShared);

        return new(extent.Name, stretches[0].End, branch.WidthMm, stretches[0].SagittaMm) 
        {
            Continuation = stretches.AsMemory(1),
            EndsLoose = endsLoose,
        };
    }

    // [PREGUNTA: aplicada la recomendada] A built road left alone before the cut of its junction, by deleting the one that
    // followed it, is drawn as platform up to its end (story 079b-4). A new one that short, or one the plan splits, is
    // still no road.
    private bool EndsLoose(CurveChain chain, int taken) =>
        chain.IsComplete && taken == chain.Links.Count && chain.LengthMm <= NeedAt(chain.Node)
        && chain.Links[^1].Edge is { ExistingId: not 0 } last && last.SegmentId == last.ExistingId
        && _set.BranchesAt(chain.End).Length == 1;

    // A branch too short for its cut whose road ends at a node that is not in the set may go on there.
    private void AskForTheEndOf(CurveChain chain)
    {
        if (!chain.IsComplete && chain.Links[^1].EndMm != long.MaxValue && !_set.Knows(chain.End) && chain.LengthMm <= NeedAt(chain.Node))
        {
            _missing.Add(chain.End);
        }
    }

    private BranchExtent ExtentOf(CurveChain chain, JunctionBranch branch)
    {
        var taken = TakenOf(chain);
        if (!chain.IsComplete || !_unionOf.ContainsKey(chain.End))
        {
            return ExtentAlone(chain, branch, taken);
        }

        var otherWay = ChainFrom(chain.End, chain.Links[^1].Edge.SegmentId);
        var isWhole = taken == chain.Links.Count;
        if (ComesBack(chain))
        {
            // Two branches of one junction on one chain, which need the same: they stop short of each other half way where
            // both take the same road.
            var meets = taken + TakenOf(otherWay) > chain.Links.Count;

            return new(taken, branch.SegmentId, meets ? Math.Max(1, (chain.LengthMm / 2) - GapMm) : long.MaxValue, IsShared: true);
        }

        return isWhole && TakenOf(otherWay) == taken
            ? new(taken, chain.Links.Min(link => link.Edge.SegmentId), long.MaxValue, IsShared: false)
            : ExtentAlone(chain, branch, taken);
    }

    private BranchExtent ExtentAlone(CurveChain chain, JunctionBranch branch, int taken) =>
        new(taken, branch.SegmentId, taken > 1 ? NeedAt(chain.Node) + branch.WidthMm : long.MaxValue, IsShared: false);

    private long NeedAt(RoadStop node) => _unionOf.TryGetValue(node, out var union) ? _unions[union].NeedMm : 0;

    private bool ComesBack(CurveChain chain) =>
        chain.Links.Count > 1 && chain.IsComplete && _unionOf.TryGetValue(chain.Node, out var start)
        && _unionOf.TryGetValue(chain.End, out var end) && start == end;

    // How many roads of the chain a branch takes: those its cut may ask for, or all of them when another junction is so
    // close along the chain that each has to know where the other one cuts it, or when the branch runs beside another one
    // of its junction, whose strip would open over the road that goes on.
    private int TakenOf(CurveChain chain)
    {
        var need = NeedAt(chain.Node);
        if (chain.Links.Count > 1 && chain.IsComplete && !ComesBack(chain)
            && ((_unionOf.ContainsKey(chain.End) && chain.LengthMm < need + NeedAt(chain.End)) || RunsBesideAnother(chain)))
        {
            return chain.Links.Count;
        }

        var enough = chain.Links.FindIndex(link => link.EndMm > need);

        return enough < 0 ? chain.Links.Count : enough + 1;
    }

    private bool RunsBesideAnother(CurveChain chain)
    {
        var nodes = _unionOf.TryGetValue(chain.Node, out var union) ? _unions[union].Nodes : [];
        if (nodes.Length < 2)
        {
            return false;
        }

        var tolerance = _set.Rules.JunctionShape.ToleranceMm;
        var axis = AxisOf(chain.Node, _set.BranchesAt(chain.Node).First(branch => branch.SegmentId == chain.Links[0].Edge.SegmentId));

        return nodes.Where(node => node != chain.Node)
            .SelectMany(node => _set.BranchesAt(node).Select(branch => AxisOf(node, branch)))
            .Any(other => SideBySideRoads.AreOnTop(axis, other, tolerance) || SideBySideRoads.AreOnTop(other, axis, tolerance));
    }

    private BranchAxis AxisOf(RoadStop node, JunctionBranch branch) => new(_set.PositionOf(node), branch);

    // The roads from a node, each joined to the next by a node of a curve, no further than any branch may take; all of
    // them when the branch runs beside another one.
    private CurveChain ChainFrom(RoadStop node, long segmentId)
    {
        var chain = Walk(node, segmentId, NeedAt(node) + _widestNeedMm);

        return !chain.IsComplete && chain.Links.Count > 1 && RunsBesideAnother(chain) ? Walk(node, segmentId, long.MaxValue) : chain;
    }

    private CurveChain Walk(RoadStop node, long segmentId, long upToMm)
    {
        var links = new List<ChainLink>();
        var (at, edge, length) = (node, _set.EdgeOf(segmentId), 0L);
        while (true)
        {
            var stretches = _set.StretchesOf(edge, at);
            var start = length;
            length += BranchStretches.LengthOf(_set.PositionOf(at), stretches);
            var next = edge.From == at ? edge.To : edge.From;

            // A road that bends on the way, or whose first line or arc ends before its node, takes the branch no further.
            var isWhole = stretches[^1].End == _set.PositionOf(next);
            links.Add(new(edge, at, start, isWhole ? length : long.MaxValue));
            at = next;
            if (!isWhole || !_set.Knows(at) || !_set.IsCurveNode(at) || length > upToMm)
            {
                return new(node, links, at, length, isWhole && _set.Knows(at) && !_set.IsCurveNode(at));
            }

            edge = _set.OtherRoadAt(at, edge.SegmentId);
        }
    }

    /// <summary>The nodes of one junction and how far its cuts may reach from them.</summary>
    private readonly record struct Union(RoadStop[] Nodes, long NeedMm);

    /// <summary>How many roads of a chain a branch takes, its name and how far along them it goes.</summary>
    /// <param name="IsShared">Whether another branch of its junction comes the other way along the chain.</param>
    private readonly record struct BranchExtent(int Taken, long Name, long LimitMm, bool IsShared);
}

/// <summary>The lines and arcs a branch is made of, one after another. Pure.</summary>
internal static class BranchStretches
{
    // As BranchAxis measures them.
    public static long LengthOf(Mm2 start, IReadOnlyList<JunctionStretch> stretches)
    {
        long length = 0;
        foreach (var stretch in stretches)
        {
            length += LengthOf(start, stretch);
            start = stretch.End;
        }

        return length;
    }

    private static long LengthOf(Mm2 start, JunctionStretch stretch) =>
        new BranchAxis(start, new(0, stretch.End, 1, stretch.SagittaMm)).Length;

    // The stretches up to a distance along them. One that another branch goes on from is never longer than that; else it
    // may be, as an arc is only cut in halves, so that its chords are those of the road.
    public static JunctionStretch[] UpTo(Mm2 start, IEnumerable<JunctionStretch> stretches, long limitMm, bool isShared)
    {
        var kept = new List<JunctionStretch>();
        foreach (var stretch in stretches)
        {
            var length = LengthOf(start, stretch);
            if (length > limitMm)
            {
                var last = UpTo(start, stretch, limitMm, isShared);
                if (kept.Count == 0 || last.End != start)
                {
                    kept.Add(last);
                }

                break;
            }

            kept.Add(stretch);
            (start, limitMm) = (stretch.End, limitMm - length);
        }

        return [.. kept];
    }

    private static JunctionStretch UpTo(Mm2 start, JunctionStretch stretch, long lengthMm, bool isShared)
    {
        if (stretch.SagittaMm == 0)
        {
            return new(PointAt([start, stretch.End], lengthMm));
        }

        var axis = new Mm2[ArcSampling.ChordCount(start, stretch.End, stretch.SagittaMm) + 1];
        ArcSampling.WriteVertices(start, stretch.End, stretch.SagittaMm, axis);
        var last = axis.Length - 1;
        if (isShared)
        {
            while (last > 0 && AxisWalk.LengthOf(axis.AsSpan(0, last + 1)) > lengthMm)
            {
                last--;
            }
        }
        else
        {
            while (last % 2 == 0 && AxisWalk.LengthOf(axis.AsSpan(0, (last / 2) + 1)) >= lengthMm)
            {
                last /= 2;
            }
        }

        if (last == 0)
        {
            return new(PointAt(axis, lengthMm));
        }

        var part = AxisBranch.Of(0, axis.AsSpan(0, last + 1), 1, ImmutableHashSet<Mm2>.Empty);

        return new(part.End, part.SagittaMm);
    }

    public static Mm2 PointAt(ReadOnlySpan<Mm2> axis, long alongMm)
    {
        double before = 0;
        for (var i = 1; i < axis.Length; i++)
        {
            var (from, to) = (axis[i - 1], axis[i]);
            var length = DetMath.Sqrt(Predicates.Dot(from, to, to));
            if (before + length >= alongMm)
            {
                var part = length == 0 ? 0 : Math.Max(0, alongMm - before) / length;

                return new(
                    GeoRound.ToInt32(from.X + (((double)to.X - from.X) * part)),
                    GeoRound.ToInt32(from.Z + (((double)to.Z - from.Z) * part)));
            }

            before += length;
        }

        return axis[^1];
    }
}

/// <summary>A road of a chain, the end it is entered through and where it starts and ends along the chain.</summary>
internal readonly record struct ChainLink(JunctionEdge Edge, RoadStop Entry, long StartMm, long EndMm);

/// <summary>Roads joined one to the next by nodes of curves, from a node of a junction.</summary>
/// <param name="End">The node the last one ends at.</param>
/// <param name="IsComplete">Whether that node is known to be no node of a curve.</param>
internal sealed record CurveChain(RoadStop Node, List<ChainLink> Links, RoadStop End, long LengthMm, bool IsComplete);

/// <summary>
/// What the platforms of the junctions of a plan cover of the roads past the nodes of curves: a covered road has no
/// strip, the next one starts at what is left of the cut, and roads of one junction only touch past its cuts (tool
/// rule 11; story 079b). Pure.
/// </summary>
internal sealed class CurveBranches
{
    // Technical value: two lengths along one road are each rounded to the millimetre.
    private const int RoundingMm = 1;

    private readonly PlanJunctionSet _set;
    private readonly BranchChains _chains;

    // Only looked up, never walked.
    private readonly Dictionary<(RoadStop Node, long SegmentId), StripEnd> _cuts = [];
    private readonly HashSet<long> _covered = [];
    private readonly Dictionary<long, List<RoadReach>> _reaches = [];
    private readonly Dictionary<long, List<JunctionEdge>> _past = [];

    /// <param name="junctions">The junctions of the set, drawn with the branches of the chains.</param>
    public CurveBranches(PlanJunctionSet set, BranchChains chains, IReadOnlyList<CompoundJunction> junctions)
    {
        (_set, _chains) = (set, chains);
        foreach (var junction in junctions.Where(junction => junction.Pieces is not null))
        {
            CoverInnerRoads(junction);
            _past[junction.Id] = [];
            foreach (var branch in junction.Pieces!.Branches)
            {
                Cover(junction.Id, branch);
            }
        }
    }

    /// <summary>Whether the platform of a junction covers the whole road, one past a node of a curve or before it.</summary>
    public bool IsCovered(long segmentId) => _covered.Contains(segmentId);

    /// <summary>Where the platform of a junction ends on a road it reaches through that end of it.</summary>
    public StripEnd? CutAt(RoadStop node, long segmentId) => _cuts.TryGetValue((node, segmentId), out var cut) ? cut : null;

    /// <summary>The roads past a node of a curve that the platform of a junction reaches.</summary>
    public IReadOnlyList<JunctionEdge> PastItsNodes(CompoundJunction junction) => _past.GetValueOrDefault(junction.Id) ?? [];

    /// <summary>The nodes the branches of a junction go through and end at: what changes there may leave it no room.</summary>
    public IEnumerable<RoadStop> NodesReachedBy(CompoundJunction junction) =>
        junction.NodeIds.ToArray().Select(_set.NodeOf).SelectMany(_chains.NodesReachedFrom);

    /// <summary>The cut of a branch as a cut of each of its roads: past the end of those it covers.</summary>
    public IEnumerable<JunctionCut> PerRoad(JunctionCut cut)
    {
        var chain = _chains.RoadsOf(cut.Node, cut.SegmentId);
        for (var k = 0; k < chain.Links.Count && (k == 0 || chain.Links[k].StartMm < cut.CutMm); k++)
        {
            var (edge, entry, start, end) = chain.Links[k];
            var along = cut.CutMm >= end ? AxisWalk.LengthOf(edge.Axis.Span) + RoundingMm : cut.CutMm - start;
            yield return new(edge.SegmentId, _set.PositionOf(entry), along);
        }
    }

    /// <summary>
    /// Whether the surfaces of two roads with no common node touch. Roads of one junction are looked at only from
    /// where its platform ends on each of them; any others, whole.
    /// </summary>
    public bool Touch(JunctionEdge first, JunctionEdge second)
    {
        var (one, other) = (PastTheCuts(first, second), PastTheCuts(second, first));

        return one.Length > 1 && other.Length > 1 && RoadPlanChecks.Touch(one, other, (long)first.WidthMm + second.WidthMm);
    }

    /// <summary>
    /// Whether the axis of a row of roads joined by nodes of curves comes back on itself from the first to the last one,
    /// without what the platform of a junction that both of them share covers at its two ends.
    /// </summary>
    public bool ComesBackOnItself(IReadOnlyList<JunctionEdge> row, int widthMm)
    {
        var (first, last) = (PastTheCuts(row[0], row[^1]), PastTheCuts(row[^1], row[0]));
        if (first.Length < 2 || last.Length < 2)
        {
            return false;
        }

        var axis = new List<Mm2>(first);
        foreach (var part in row.Skip(1).SkipLast(1).Select(edge => edge.Axis.ToArray()).Append(last))
        {
            axis.AddRange(part[0] == axis[^1] ? part[1..] : part);
        }

        return AxisSelfOverlap.Find([.. axis], widthMm) is not null;
    }

    private void CoverInnerRoads(CompoundJunction junction)
    {
        // Only looked up, never walked.
        var nodes = junction.NodeIds.ToArray().Select(_set.NodeOf).ToHashSet();
        foreach (var edge in _set.Edges.Where(edge => edge.From != edge.To && nodes.Contains(edge.From) && nodes.Contains(edge.To)))
        {
            AddReach(edge.SegmentId, new(junction.Id, edge.From, long.MaxValue));
        }
    }

    private void Cover(long junction, BranchCut branch)
    {
        var chain = _chains.RoadsOf(branch.Axis.Node, branch.Axis.SegmentId);
        for (var k = 0; k < chain.Links.Count; k++)
        {
            var (edge, entry, start, end) = chain.Links[k];
            var isCovered = branch.Cut >= end;
            AddReach(edge.SegmentId, new(junction, entry, isCovered ? long.MaxValue : Math.Max(0, branch.Cut - start)));
            if (isCovered)
            {
                _covered.Add(edge.SegmentId);
            }
            else if (k == 0 || branch.Cut >= start)
            {
                _cuts[(entry, edge.SegmentId)] = StripEnd.Of(branch)!.Value with { CutMm = branch.Cut - start };
            }

            if (k > 0 && branch.Cut >= start)
            {
                _past[junction].Add(edge);
            }
        }
    }

    private void AddReach(long segmentId, RoadReach reach)
    {
        if (!_reaches.TryGetValue(segmentId, out var reaches))
        {
            _reaches[segmentId] = reaches = [];
        }

        reaches.Add(reach);
    }

    // The axis of a road without what the platforms of the junctions it shares with another one cover; empty when they
    // cover it all.
    private Mm2[] PastTheCuts(JunctionEdge edge, JunctionEdge other)
    {
        var shared = (_reaches.GetValueOrDefault(other.SegmentId) ?? []).Select(reach => reach.Junction).ToHashSet();
        var reaches = (_reaches.GetValueOrDefault(edge.SegmentId) ?? []).Where(reach => shared.Contains(reach.Junction)).ToList();
        var axis = edge.Axis.Span;
        if (reaches.TrueForAll(reach => reach.CutMm == 0))
        {
            return axis.ToArray();
        }

        var length = AxisWalk.LengthOf(axis);
        var from = reaches.Where(reach => reach.Entry == edge.From).Select(reach => reach.CutMm).DefaultIfEmpty().Max();
        var back = reaches.Where(reach => reach.Entry != edge.From).Select(reach => reach.CutMm).DefaultIfEmpty().Max();
        if (from >= length || back >= length - from)
        {
            return [];
        }

        return AxisWalk.Between(axis, BranchStretches.PointAt(axis, from), from, BranchStretches.PointAt(axis, length - back), length - back);
    }

    /// <summary>How far a junction covers a road from the end it enters it through; all of it, beyond any length.</summary>
    private readonly record struct RoadReach(long Junction, RoadStop Entry, long CutMm);
}
