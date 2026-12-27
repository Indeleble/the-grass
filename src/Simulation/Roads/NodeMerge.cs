using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

/// <summary>
/// Makes one section of the two left at a node when the branches that made it a junction go (tracing tools, rule 15). The
/// section is no works: it is the same road in another row. A node the drawing puts, at a corner or where a curve starts
/// or ends, stays, so that a curve can still be deleted alone.
/// </summary>
internal sealed class NodeMerge(RoadNetwork network, IRoadRulesReader rules)
{
    // Technical value: 1 mm, in tenths. Lengths along an axis are rounded to the millimetre, and so is the place of a cut.
    private const int HeightToleranceTenthMm = 10;

    // Technical value: a point this close to the line between its neighbours was put on it and rounded to the grid.
    private const int OnTheChordMm = 1;

    /// <summary>Whether the point where two sections meet is a vertex of the one they make.</summary>
    private enum Joint
    {
        None,
        Vertex,
        OnAChord,
    }

    /// <summary>Merges the sections of those nodes that can be, by ascending node, and those of the ends of what is merged
    /// that turn out to be cuts of a curve.</summary>
    public void MergeAt(IEnumerable<RoadNodeId> nodes)
    {
        // Only looked up, never walked.
        var asked = nodes.ToHashSet();
        var pending = new SortedSet<RoadNodeId>(asked);

        // [PREGUNTA: aplicada la recomendada] Again while any goes: a merge can give the section of another node the
        // vertices that tell its curve, and the outcome must not hang on which one goes first, in one command or in two.
        while (pending.ToArray().Any(node => MergeOne(node, asked, pending)))
        {
        }
    }

    private bool MergeOne(RoadNodeId node, HashSet<RoadNodeId> asked, SortedSet<RoadNodeId> pending)
    {
        // A node nobody asked for may be one the drawing put, which stays: only what is surely the cut of a curve goes.
        if (!TryMerge(node, isOnlyAsAnArc: !asked.Contains(node), out var ends))
        {
            return false;
        }

        pending.Remove(node);
        pending.Add(ends.From);
        pending.Add(ends.To);

        return true;
    }

    private bool TryMerge(RoadNodeId node, bool isOnlyAsAnArc, out (RoadNodeId From, RoadNodeId To) ends)
    {
        ends = default;
        var ending = RoadTerraformingRequest.SectionsEndingAt(network, node);
        if (ending.Count != 2 || !AreAlike(ending[0], ending[1]) || !HaveApartEnds(ending[0], ending[1], node))
        {
            return false;
        }

        // The merged section goes the way of the lowest section of the lowest road.
        var lowest = ending.MinBy(section => (section.Road, section.Id));
        var other = ending.Single(section => section.Id != lowest.Id);
        var (arriving, leaving) = lowest.End == node
            ? (WayOf(lowest, isReversed: false), WayOf(other, isReversed: other.End == node))
            : (WayOf(other, isReversed: other.Start == node), WayOf(lowest, isReversed: false));
        var joint = JointOf(arriving, leaving, isOnlyAsAnArc);
        if (joint == Joint.None || !IsOnTheRamp(network.Node(node), arriving, leaving))
        {
            return false;
        }

        Replace(ending, new(
            lowest.Road, arriving.From, leaving.To, lowest.TypeId, lowest.WidthMm, arriving.Section.PlanMode, lowest.ProfileMode,
            StrokeOf(arriving, leaving, joint)));
        ends = (arriving.From, leaving.To);

        return true;
    }

    private bool AreAlike(RoadSection one, RoadSection other) =>
        one.Condition.State == RoadSectionState.Built && other.Condition.State == RoadSectionState.Built
        && one.TypeId != rules.Footbridge?.TypeId
        && (one.TypeId, one.WidthMm, one.ProfileMode) == (other.TypeId, other.WidthMm, other.ProfileMode);

    private static bool HaveApartEnds(RoadSection one, RoadSection other, RoadNodeId node)
    {
        var (first, second) = (FarEndOf(one, node), FarEndOf(other, node));

        return first != node && second != node && first != second;
    }

    private static RoadNodeId FarEndOf(RoadSection section, RoadNodeId node) =>
        section.Start == node ? section.End : section.Start;

    // It was walked before, so it is built at once, and that ends the two it replaces.
    private void Replace(IReadOnlyList<RoadSection> ending, RoadSectionDraft merged)
    {
        var id = network.AddSection(merged);
        foreach (var section in ending)
        {
            network.Replace(section.Id, id);
        }

        network.Transition(id, RoadSectionState.UnderConstruction);
        network.Transition(id, RoadSectionState.Built);
    }

    private Joint JointOf(SectionWay arriving, SectionWay leaving, bool isOnlyAsAnArc)
    {
        // An arc that ends at the node: the drawing put it there, for a cut in the middle of an arc leaves chords.
        if (arriving.Primitives[^1].SagittaMm != 0 || leaving.Primitives[0].SagittaMm != 0)
        {
            return Joint.None;
        }

        var node = leaving.Axis[0];
        var (before, after) = (NodeSide.Of([.. arriving.Axis.Reverse()], arriving.Section.Stroke), NodeSide.Of(leaving.Axis, leaving.Section.Stroke));
        if (GoesStraightOn(node, before, after, rules.StrokeLimitsOf(arriving.Section.TypeId).Curve))
        {
            return isOnlyAsAnArc ? Joint.None : Joint.Vertex;
        }

        Mm2[] vertices = [.. arriving.Axis, .. leaving.Axis[1..]];
        var atNode = arriving.Axis.Length - 1;
        if ((before.SagittaMm == 0 && after.SagittaMm == 0)
            || !(isOnlyAsAnArc ? SharedArc.HoldsToOneSide(vertices, atNode) : SharedArc.Holds(vertices, atNode)))
        {
            return Joint.None;
        }

        // A cut halfway along a chord goes, and the chord is back.
        return SharedArc.IsNearLine(node, (arriving.Axis[^2], leaving.Axis[1]), OnTheChordMm) ? Joint.OnAChord : Joint.Vertex;
    }

    private static bool GoesStraightOn(Mm2 node, NodeSide before, NodeSide after, CurveLimits curve)
    {
        if (!before.IsStraight || !after.IsStraight || !StraightStroke.IsGentleTurn(new(before.End, node, after.End), curve))
        {
            return false;
        }

        return (before.IsSurelyALine && after.IsSurelyALine)
            || SharedArc.IsNearLine(node, (before.End, after.End), ArcSampling.ToleranceMm);
    }

    // Two ramps are one if the node is on the one between the other two ends; following the terrain, its height was only
    // that of the ground there.
    private bool IsOnTheRamp(RoadNode node, SectionWay arriving, SectionWay leaving)
    {
        if (arriving.Section.ProfileMode != RoadProfileMode.FixedGrade)
        {
            return true;
        }

        var before = AxisWalk.LengthOf(arriving.Axis);
        var ramp = new FixedGradeProfile(
        [
            new(0, network.Node(arriving.From).HeightTenthMm),
            new(before + AxisWalk.LengthOf(leaving.Axis), network.Node(leaving.To).HeightTenthMm),
        ]);

        return Math.Abs((long)node.HeightTenthMm - ramp.HeightAt(before)) <= HeightToleranceTenthMm;
    }

    private static Stroke StrokeOf(SectionWay arriving, SectionWay leaving, Joint joint) => joint == Joint.OnAChord
        ? new(
            [.. arriving.Points[..^1], .. leaving.Points[1..]],
            [.. arriving.Primitives[..^1], default(Primitive), .. leaving.Primitives[1..]])
        : new(
            [.. arriving.Points[..^1], new StrokePoint(leaving.Points[0].Position), .. leaving.Points[1..]],
            [.. arriving.Primitives, .. leaving.Primitives]);

    private SectionWay WayOf(RoadSection section, bool isReversed)
    {
        var axis = network.Axis(section.Id).ToArray();
        var (points, primitives) = (section.Stroke.Points.ToArray(), section.Stroke.Primitives.ToArray());
        if (!isReversed)
        {
            return new(section, section.Start, section.End, points, primitives, axis);
        }

        return new(
            section, section.End, section.Start, [.. points.Reverse()],
            [.. primitives.Reverse().Select(primitive => new Primitive(-primitive.SagittaMm))], [.. axis.Reverse()]);
    }

    /// <summary>A section walked the way the merged one goes.</summary>
    private sealed record SectionWay(
        RoadSection Section, RoadNodeId From, RoadNodeId To, StrokePoint[] Points, Primitive[] Primitives, Mm2[] Axis);

    /// <summary>How a section leaves the node: the line or arc its axis keeps to from there.</summary>
    /// <param name="IsStraight">Whether its vertices are on a line, but for their rounding.</param>
    /// <param name="IsSurelyALine">Whether it cannot be the chords of a curve: two vertices can, and so can three that
    /// are off their line by little more than their rounding.</param>
    private readonly record struct NodeSide(Mm2 End, int SagittaMm, bool IsStraight, bool IsSurelyALine)
    {
        /// <param name="axis">From the node.</param>
        public static NodeSide Of(Mm2[] axis, Stroke stroke)
        {
            var branch = AxisBranch.Of(0, axis, 1, AxisBranch.StopsOf(stroke));
            var vertices = axis[..(Array.IndexOf(axis, branch.End, 1) + 1)];

            // The cuts of a slanted line are rounded to the grid, and the vertices of an axis so off it read as a very flat arc.
            var isStraight = branch.SagittaMm == 0
                || Array.TrueForAll(vertices, vertex => SharedArc.IsNearLine(vertex, (axis[0], branch.End), AxisBranch.RoundingMm));

            return new(branch.End, branch.SagittaMm, isStraight, branch.SagittaMm == 0 && axis.Length > 2);
        }
    }
}

/// <summary>Whether two axes that meet at a node are parts of one arc, cut there. Pure.</summary>
internal static class SharedArc
{
    /// <summary>
    /// Whether there is an arc the vertices keep to, in order: the node and both ends, which may be where chords were cut, as
    /// far off it as a chord strays from its arc, and the others but for their rounding. Nor may a chord stray further
    /// from it than those of an arc do: two sides that make a corner have their few vertices on some arc.
    /// </summary>
    /// <remarks>
    /// The arcs tried are those through three of the vertices that tell it best: the ends, the node, the ones beside them and
    /// the ones in the middle of each side. None through a cut is needed when three others are there.
    /// </remarks>
    public static bool Holds(Mm2[] vertices, int node)
    {
        var last = vertices.Length - 1;
        int[] telling =
        [
            .. new[] { 0, 1, node / 2, node - 1, node, node + 1, (node + last) / 2, last - 1, last }.Distinct().Order(),
        ];
        for (var i = 0; i < telling.Length; i++)
        {
            for (var j = i + 1; j < telling.Length; j++)
            {
                for (var k = j + 1; k < telling.Length; k++)
                {
                    if (Circle.Through(vertices[telling[i]], vertices[telling[j]], vertices[telling[k]]) is { } circle
                        && KeepTo(circle, vertices, node, ArcSampling.ToleranceMm))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Whether the vertices of one side alone tell an arc that the rest keeps to. A short line tangent to a curve is as near
    /// to it as the cut of a chord, so it has no say in which arc it is; and a line is outside, where no chord is.
    /// </summary>
    public static bool HoldsToOneSide(Mm2[] vertices, int node) =>
        HoldsToThoseBetween(vertices, node, 0, node) || HoldsToThoseBetween(vertices, node, node, vertices.Length - 1);

    // The ends of a side may be cuts, so they do not tell the arc: three others must.
    private static bool HoldsToThoseBetween(Mm2[] vertices, int node, int from, int to) =>
        to - from > 3
        && Circle.Through(vertices[from + 1], vertices[(from + to) / 2], vertices[to - 1]) is { } circle
        && KeepTo(circle, vertices, node, AxisBranch.RoundingMm);

    /// <summary>Whether a point is no further than that from the line through two others, in exact integers.</summary>
    public static bool IsNearLine(Mm2 point, (Mm2 From, Mm2 To) line, int toleranceMm)
    {
        Int128 across = Predicates.Cross(line.From, line.To, point);
        Int128 lengthSquared = Predicates.Dot(line.From, line.To, line.To);

        return across * across <= (Int128)toleranceMm * toleranceMm * lengthSquared;
    }

    // How far outside the arc the node and the ends may be is for the caller to say: a cut chord is inside.
    private static bool KeepTo(Circle circle, Mm2[] vertices, int node, int outsideMm)
    {
        for (var i = 0; i < vertices.Length; i++)
        {
            var (insideMm, toleranceMm) = i == 0 || i == node || i == vertices.Length - 1
                ? (ArcSampling.ToleranceMm, outsideMm)
                : (AxisBranch.RoundingMm, AxisBranch.RoundingMm);
            var outside = circle.Outside(vertices[i]);
            if (outside > toleranceMm || outside < -insideMm || (i > 0 && !circle.HasChord(vertices[i - 1], vertices[i])))
            {
                return false;
            }
        }

        return true;
    }

    // From one of its points, so that a very flat one keeps its millimetres.
    private readonly record struct Circle(Mm2 Origin, double CentreX, double CentreZ, double Radius, int Turn)
    {
        /// <summary>None through three points on a line: those of a curve that flat are read as a line before.</summary>
        public static Circle? Through(Mm2 first, Mm2 second, Mm2 third)
        {
            double cross = Predicates.Cross(first, second, third);
            if (cross == 0)
            {
                return null;
            }

            double toSecond = Predicates.Dot(first, second, second);
            double toThird = Predicates.Dot(first, third, third);
            var (secondX, secondZ) = ((double)second.X - first.X, (double)second.Z - first.Z);
            var (thirdX, thirdZ) = ((double)third.X - first.X, (double)third.Z - first.Z);
            var x = ((thirdZ * toSecond) - (secondZ * toThird)) / (2 * cross);
            var z = ((secondX * toThird) - (thirdX * toSecond)) / (2 * cross);

            return new(first, x, z, DetMath.Sqrt((x * x) + (z * z)), Math.Sign(cross));
        }

        /// <summary>How far outside it a point is, negative inside: (d² - R²) / (d + R), which loses no digits when the radius is huge.</summary>
        public double Outside(Mm2 point)
        {
            var (x, z) = ((double)point.X - Origin.X, (double)point.Z - Origin.Z);
            var (fromCentreX, fromCentreZ) = (x - CentreX, z - CentreZ);
            var distance = DetMath.Sqrt((fromCentreX * fromCentreX) + (fromCentreZ * fromCentreZ));

            return ((x * x) + (z * z) - (2 * ((x * CentreX) + (z * CentreZ)))) / (distance + Radius);
        }

        /// <summary>Whether the line from one point to the next is as one of the chords of an arc of it is sampled in.</summary>
        public bool HasChord(Mm2 from, Mm2 to)
        {
            // The sagitta of a chord is c² / 8R, and its ends are rounded.
            double lengthSquared = Predicates.Dot(from, to, to);

            return lengthSquared <= 8 * Radius * (ArcSampling.ToleranceMm + AxisBranch.RoundingMm) && GoesOn(from, to);
        }

        /// <summary>Whether the way from one point to the next goes round it as the three points it was made from.</summary>
        private bool GoesOn(Mm2 from, Mm2 to)
        {
            var (x, z) = ((double)from.X - Origin.X - CentreX, (double)from.Z - Origin.Z - CentreZ);

            return Turn * ((x * ((double)to.Z - from.Z)) - (z * ((double)to.X - from.X))) > 0;
        }
    }
}
