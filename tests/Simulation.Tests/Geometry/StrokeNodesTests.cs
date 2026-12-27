using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Tests.Roads;
using Xunit;

namespace TheGrass.Simulation.Tests.Geometry;

// Story herramientas-de-trazado 077: where the nodes of a stroke with curves go (roads rule 11; pruebas.md CU-05 and
// CU-11; ADR-0016, notes of 2026-12-21 and 2026-12-22). RoadRulesOfData: radius 3 m, tolerance 1 mm, node spacing
// 2 m. The values are read from data/; the examples of the story (30° gives one node) hold for those.
public sealed class StrokeNodesTests
{
    internal const int Wide = 4_000;

    private static RoadPlanRules Rules => RoadRulesOfData.Rules;

    internal static StraightStrokeLimits Straight => new(
        new CurveLimits(Rules.Types[0].MinCurveRadiusMm, Rules.JunctionShape.ToleranceMm), Rules.JunctionLimits);

    internal static int Spacing => Rules.MinNodeSpacingMm;

    internal static StrokeNodeLimits Limits => new(Spacing, Wide, Straight);

    private static int MinRadiusMm => Straight.Curve.MinRadiusMm;

    private static int ToleranceMm => Straight.Curve.ToleranceMm;

    // CA-H077-1 (CU-05): an arc with a chord of the spacing or more has a node where it starts and where it ends.
    [Theory]
    [InlineData(90)]
    [InlineData(45)]
    public void LongArc_HasANodeAtEachEnd(int turnDegrees)
    {
        var stroke = Round(StraightStrokeTests.Turning(turnDegrees));

        var sections = StrokeNodes.Split(stroke, Limits);

        Assert.Equal(3, sections.Count);
        Assert.Equal([stroke.Points[1].Position, stroke.Points[2].Position], InnerNodes(sections));
        AssertSame(Flat(stroke), Joined(sections));
    }

    // CA-H077-2 (CU-05): an arc with a shorter chord is cut at its middle, which stays on it, and neither half is
    // tighter than the minimum radius or strays from it.
    [Theory]
    [InlineData(30)]
    [InlineData(20)]
    public void ShortArc_HasOneNodeInItsMiddle(int turnDegrees)
    {
        var stroke = Round(StraightStrokeTests.Turning(turnDegrees));
        var (start, end, sagitta) = (stroke.Points[1].Position, stroke.Points[2].Position, stroke.Primitives[1].SagittaMm);

        var sections = StrokeNodes.Split(stroke, Limits);

        Assert.Equal(2, sections.Count);
        var middle = sections[1].Points[0].Position;
        var circle = Circle.Of(start, end, sagitta);
        Assert.InRange(circle.Off(middle), 0, 1);
        Assert.Equal([start, middle], sections[0].Points[1..].ToArray().Select(point => point.Position));
        Assert.Equal([middle, end], sections[1].Points[..2].ToArray().Select(point => point.Position));
        AssertHalfOf(circle, sagitta, start, middle, sections[0].Primitives[1].SagittaMm);
        AssertHalfOf(circle, sagitta, middle, end, sections[1].Primitives[0].SagittaMm);
    }

    // CA-H077-2, the frontier in integers: c² = s² gives two nodes; the largest c² under s² that the grid holds, one.
    // With s = 2 m, c² = s² − 1 is no sum of two squares (it is 3 mod 4): the nearest one under it stands for it.
    [Fact]
    public void ChordOfTheSpacing_HasTwoNodes_AndJustUnderIt_One()
    {
        var exactly = ArcBetweenLines(Spacing, 0);
        var (dx, dz) = LargestChordUnder(Spacing);
        var under = ArcBetweenLines(dx, dz);

        Assert.Equal(3, StrokeNodes.Split(exactly, Limits).Count);
        var sections = StrokeNodes.Split(under, Limits);
        Assert.Equal(2, sections.Count);
        Assert.DoesNotContain(InnerNodes(sections)[0], under.Points.ToArray().Select(point => point.Position));
    }

    // CA-H077-3 (3c): the start of the arc at less than the spacing from the end of the stroke is no node, and the
    // first section is the line and the arc; at the spacing, it is.
    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    public void ArcStartNearTheEnd_IsANodeOnlyAtTheSpacing(int offsetMm, bool isNode)
    {
        var lead = Spacing + offsetMm;
        var reach = StraightStrokeTests.ReachOfARightTurn();
        var stroke = Round([new(100_000 - reach - lead, 100_000), new(100_000, 100_000), new(100_000, 120_000)]);
        Assert.Equal(lead, stroke.Points[1].Position.X - stroke.Points[0].Position.X);

        var sections = StrokeNodes.Split(stroke, Limits);

        Assert.Equal(isNode ? 3 : 2, sections.Count);
        Assert.Equal(isNode ? 1 : 2, sections[0].Primitives.Length);
        Assert.Equal(stroke.Points[2].Position, InnerNodes(sections)[^1]);
    }

    // CA-H077-4 (3a and 3b, P2): two long arcs with a line between them. A line of the spacing keeps its two ends as
    // nodes; a shorter one has a single node, the end lower in (X, Z) when no click is near, and each curve keeps to
    // its section.
    [Theory]
    [InlineData(Line.OfTheSpacing, 5)]
    [InlineData(Line.JustUnderTheSpacing, 4)]
    [InlineData(Line.OfOneMillimetre, 4)]
    [InlineData(Line.None, 4)]
    public void TwoLongArcs_HaveOneNodeBetweenThemWhenTheLineIsShort(Line line, int sections)
    {
        var lineMm = line switch
        {
            Line.OfTheSpacing => Spacing,
            Line.JustUnderTheSpacing => Spacing - 1,
            Line.OfOneMillimetre => 1,
            _ => 0,
        };
        var reach = StraightStrokeTests.ReachOfARightTurn();
        var leg = (2 * reach) + lineMm;
        var stroke = Round([new(80_000, 100_000), new(100_000, 100_000), new(100_000, 100_000 + leg), new(120_000, 100_000 + leg)]);
        var arcs = ArcIndices(stroke);
        var (endOfFirst, startOfSecond) = (stroke.Points[arcs[0] + 1].Position, stroke.Points[arcs[1]].Position);
        Assert.Equal(lineMm, startOfSecond.Z - endOfFirst.Z);

        var split = StrokeNodes.Split(stroke, Limits);

        Assert.Equal(sections, split.Count);
        var nodes = InnerNodes(split);
        Assert.Equal(stroke.Points[arcs[0]].Position, nodes[0]);
        Assert.Equal(stroke.Points[arcs[1] + 1].Position, nodes[^1]);
        Assert.Equal(line == Line.OfTheSpacing ? new[] { endOfFirst, startOfSecond } : new[] { endOfFirst }, nodes[1..^1]);
        Assert.All(split, section => Assert.True(ArcCount(section) <= 1));
        AssertSame(Flat(stroke), Joined(split));
    }

    public enum Line
    {
        OfTheSpacing,
        JustUnderTheSpacing,
        OfOneMillimetre,
        None,
    }

    // CA-H077-4, a short curve and a long one with a line of s − 1 mm between them: one node at the frontier, no
    // middle, and the short curve whole in its section.
    [Fact]
    public void ShortAndLongArc_HaveOneFrontierNode_AndTheShortOneIsNotCut()
    {
        var stroke = new Path(60_000, 100_000, 0).Line(20_000).Arc(90).Line(Spacing - 1).Arc(20).Line(20_000).Build();
        var arcs = ArcIndices(stroke);

        var sections = StrokeNodes.Split(stroke, Limits);

        Assert.Equal([stroke.Points[arcs[0]].Position, stroke.Points[arcs[0] + 1].Position], InnerNodes(sections));
        AssertSame(Flat(stroke), Joined(sections));
    }

    // CA-H077-4, two short curves: with a line of s − 1 mm one frontier node and no middle (the line counts, not the
    // distance between the candidates); with a line of s, no frontier and both middles, which are further apart.
    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    public void TwoShortArcs_HaveAFrontierOnlyWhenTheLineIsShort(int offsetMm)
    {
        var stroke = new Path(60_000, 100_000, -20).Line(20_000).Arc(20).Line(Spacing + offsetMm).Arc(20).Line(20_000).Build();
        var arcs = ArcIndices(stroke);
        Assert.Equal(Spacing + offsetMm, stroke.Points[arcs[1]].Position.X - stroke.Points[arcs[0] + 1].Position.X);

        var sections = StrokeNodes.Split(stroke, Limits);

        if (offsetMm < 0)
        {
            Assert.Equal([stroke.Points[arcs[0] + 1].Position], InnerNodes(sections));
            AssertSame(Flat(stroke), Joined(sections));
            Assert.All(sections, section => Assert.True(ArcCount(section) <= 1));
        }
        else
        {
            var nodes = InnerNodes(sections);
            Assert.Equal(2, nodes.Length);
            Assert.DoesNotContain(nodes[0], stroke.Points.ToArray().Select(point => point.Position));
            Assert.DoesNotContain(nodes[1], stroke.Points.ToArray().Select(point => point.Position));
            Assert.True(DistanceSquared(nodes[0], nodes[1]) > (long)Spacing * Spacing);
            Assert.Equal(2, ArcCount(sections[1]));
        }
    }

    // CA-H077-4c (P6a): two curves of 20° with a line of 0.5 m and an aligned click before them. The frontier is the
    // end of the line that 3c does not drop; when both stay or both go, the lower in (X, Z).
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FrontierNearAClick_IsTheEndThatStays(bool reversed)
    {
        var (stroke, endOfFirst, startOfSecond) = FrontierCase(ClickAt.JustUnder, clickAfter: false);
        var nodes = InnerNodes(StrokeNodes.Split(reversed ? Reverse(stroke) : stroke, Limits));

        Assert.Equal(2, nodes.Length);
        Assert.Contains(startOfSecond, nodes);
        Assert.DoesNotContain(endOfFirst, nodes);
    }

    // CA-H077-4c, the click at the spacing: both ends stay and the frontier is the lower one.
    [Fact]
    public void FrontierWithTheClickAtTheSpacing_IsTheLowerEnd()
    {
        var (stroke, endOfFirst, _) = FrontierCase(ClickAt.Spacing, clickAfter: false);

        var nodes = InnerNodes(StrokeNodes.Split(stroke, Limits));

        Assert.Equal(2, nodes.Length);
        Assert.Equal(endOfFirst, nodes[1]);
    }

    // CA-H077-4c, a click near each end: no frontier, and both curves go in one section (the exception of 3c).
    [Fact]
    public void FrontierWithClicksNearBothEnds_LeavesBothCurvesInOneSection()
    {
        var (stroke, _, _) = FrontierCase(ClickAt.JustUnder, clickAfter: true);

        var sections = StrokeNodes.Split(stroke, Limits);

        Assert.Equal(3, sections.Count);
        Assert.Equal(2, ArcCount(sections[1]));
    }

    // CA-H077-4b (P6b): clicks 2 m apart with three turns of 20° the same way. The two frontiers 3b leaves closer than
    // the spacing are one, the lower in (X, Z); every two nodes in a row are the spacing apart at least.
    [Fact]
    public void ChainOfThreeTurns_KeepsOneFrontier()
    {
        var stroke = Round(Chain(3));
        var arcs = ArcIndices(stroke);
        Assert.Equal(3, arcs.Length);

        var sections = StrokeNodes.Split(stroke, Limits);

        Assert.Equal([stroke.Points[arcs[0] + 1].Position], InnerNodes(sections));
        Assert.Equal([1, 2], sections.Select(ArcCount));
        AssertSpacedInARow(stroke, sections);
    }

    // CA-H077-4b, five turns: a group of four frontiers, e1 to e4, each closer than the spacing to the next. 3d by
    // hand: e1 is the lowest and stays, e2 goes; e3 is the lowest left and stays, e4 goes. The same reversed.
    [Fact]
    public void ChainOfFiveTurns_KeepsTheFrontiersOfRule3d_BothWays()
    {
        var stroke = Round(Chain(5));
        var arcs = ArcIndices(stroke);
        Assert.Equal(5, arcs.Length);

        var sections = StrokeNodes.Split(stroke, Limits);
        var reversed = StrokeNodes.Split(Reverse(stroke), Limits);

        Assert.Equal([stroke.Points[arcs[0] + 1].Position, stroke.Points[arcs[2] + 1].Position], InnerNodes(sections));
        Assert.Equal(InnerNodes(sections).Reverse(), InnerNodes(reversed));
        AssertSpacedInARow(stroke, sections);
    }

    // CA-H077-6 (rule 4): a kink with no arc, without room or too sharp, is never a point of cut.
    [Fact]
    public void KinkWithoutAnArc_StaysWithinASection()
    {
        var withoutRoom = Round([new(100_000, 100_000), new(102_000, 100_000), new(102_000, 102_000)]);
        var tooSharp = Round(StraightStrokeTests.Turning(170, legMm: 60_000));

        Assert.Single(StrokeNodes.Split(withoutRoom, Limits));
        Assert.Single(StrokeNodes.Split(tooSharp, Limits));
    }

    // CA-H077-6: a stroke of one line or one arc comes back as it is, and one that turns back on itself does not
    // throw (I1).
    [Fact]
    public void StrokeOfOnePrimitive_IsOneSection_AndTurningBackDoesNotThrow()
    {
        var line = Of([new(0, 0), new(10_000, 0)], [0]);
        var arc = Of([new(0, 0), new(1_000, 0)], [40]);
        var back = Of([new(0, 0), new(10_000, 0), new(0, 0)], [0, 0]);

        AssertSame(Flat(line), Joined(StrokeNodes.Split(line, Limits)));
        AssertSame(Flat(arc), Joined(StrokeNodes.Split(arc, Limits)));
        Assert.Single(StrokeNodes.Split(back, Limits));
        Assert.Single(StrokeNodes.Split(Round([new(80_000, 100_000), new(80_000, 100_000), new(120_000, 100_000)]), Limits));
    }

    // CA-H077-7 (P1, rule 5): an aligned click and a gentle one are nodes, and the generated one closer than the
    // spacing to them is dropped.
    [Fact]
    public void AlignedClick_IsANode_AndDropsTheArcStartNearIt()
    {
        var stroke = Round([new(80_000, 100_000), new(95_500, 100_000), new(100_000, 100_000), new(100_000, 120_000)]);
        Assert.Equal(StraightVertex.Aligned, Vertex(stroke, 1));

        var nodes = InnerNodes(StrokeNodes.Split(stroke, Limits));

        Assert.Equal([new Mm2(95_500, 100_000), stroke.Points[3].Position], nodes);
    }

    [Fact]
    public void GentleClick_IsANode_AndDropsTheArcStartNearIt()
    {
        var gentle = new Mm2(100_000, 100_000);
        var stroke = Round([new(80_000, 100_000), gentle, new(103_999, 100_105), new(103_999, 120_000)]);
        Assert.Equal(StraightVertex.Gentle, Vertex(stroke, 1));

        var nodes = InnerNodes(StrokeNodes.Split(stroke, Limits));

        Assert.Equal([gentle, stroke.Points[3].Position], nodes);
    }

    // CA-H077-5 (symmetry) and CA-H077-8 (properties), on the strokes of story 038 and on chains of short legs and
    // slight turns, which give short lines between short curves.
    [Fact]
    public void RandomStrokes_GiveTheSameNodesBothWays_AndKeepTheirProperties()
    {
        var gridRandom = new Random(77);
        var chainRandom = new Random(177);
        var tally = new Tally();
        for (var trial = 0; trial < 400; trial++)
        {
            CheckProperties(Round(GridStrokes.Next(gridRandom)), tally);
            CheckProperties(Round(RandomChain(chainRandom)), tally);
        }

        // Measured with seeds 77 and 177 on 2026-12-27, with the tight curves of story 068b: 846 short
        // lines between two curves, and 29 of them with no node between the curves, by 3c or by 3d. A change of either
        // count is a change of the rules.
        Assert.Equal(846, tally.ShortLinesBetweenCurves);
        Assert.Equal(29, tally.WithNoNodeBetweenCurves);
    }

    [Fact]
    public void Halve_IsTheSameBothWays()
    {
        var (start, end) = (new Mm2(10_000, 20_000), new Mm2(11_000, 20_377));

        var forward = ArcSampling.Halve(start, end, 45, MinRadiusMm);
        var backward = ArcSampling.Halve(end, start, -45, MinRadiusMm);

        Assert.Equal(forward.Middle, backward.Middle);
        Assert.Equal(forward.First.SagittaMm, -backward.Second.SagittaMm);
        Assert.Equal(forward.Second.SagittaMm, -backward.First.SagittaMm);
        Assert.NotEqual(0, forward.First.SagittaMm);
    }

    internal static Stroke Round(Mm2[] points) => StraightStroke.Round(points, Wide, Straight)!.Stroke;

    internal static Stroke Of(Mm2[] points, int[] sagittas) =>
        new(points.Select(point => new StrokePoint(point)).ToArray(), sagittas.Select(sagitta => new Primitive(sagitta)).ToArray());

    internal static Stroke Reverse(Stroke stroke) => new(
        stroke.Points.ToArray().Reverse().ToArray(),
        stroke.Primitives.ToArray().Reverse().Select(primitive => new Primitive(-primitive.SagittaMm)).ToArray());

    internal static Mm2[] InnerNodes(IReadOnlyList<Stroke> sections) =>
        sections.Skip(1).Select(section => section.Points[0].Position).ToArray();

    // The points and sagittas of the sections one after the other, each starting where the one before ends.
    internal static (Mm2[] Points, int[] Sagittas) Joined(IReadOnlyList<Stroke> sections)
    {
        var points = new List<Mm2> { sections[0].Points[0].Position };
        var sagittas = new List<int>();
        foreach (var section in sections)
        {
            Assert.Equal(points[^1], section.Points[0].Position);
            points.AddRange(section.Points[1..].ToArray().Select(point => point.Position));
            sagittas.AddRange(section.Primitives.ToArray().Select(primitive => primitive.SagittaMm));
        }

        return ([.. points], [.. sagittas]);
    }

    internal static void AssertSame((Mm2[] Points, int[] Sagittas) expected, (Mm2[] Points, int[] Sagittas) actual)
    {
        Assert.Equal(expected.Points, actual.Points);
        Assert.Equal(expected.Sagittas, actual.Sagittas);
    }

    internal static (Mm2[] Points, int[] Sagittas) Flat(Stroke stroke) =>
        (stroke.Points.ToArray().Select(point => point.Position).ToArray(),
         stroke.Primitives.ToArray().Select(primitive => primitive.SagittaMm).ToArray());

    internal static int[] ArcIndices(Stroke stroke) =>
        Enumerable.Range(0, stroke.Primitives.Length).Where(i => stroke.Primitives[i].SagittaMm != 0).ToArray();

    private static int ArcCount(Stroke section) => section.Primitives.ToArray().Count(primitive => primitive.SagittaMm != 0);

    internal static long DistanceSquared(Mm2 a, Mm2 b)
    {
        var (dx, dz) = ((long)b.X - a.X, (long)b.Z - a.Z);

        return (dx * dx) + (dz * dz);
    }

    // From (80; 100) east, a click every 2 m turning 20° more towards +Z each time, and 20 m out of the last.
    internal static Mm2[] Chain(int turns)
    {
        var points = new List<Mm2> { new(80_000, 100_000), new(100_000, 100_000) };
        var (x, z) = (100_000.0, 100_000.0);
        for (var turn = 1; turn <= turns; turn++)
        {
            var leg = turn == turns ? 20_000 : 2_000;
            var radians = turn * 20 * Math.PI / 180;
            (x, z) = (x + (leg * Math.Cos(radians)), z + (leg * Math.Sin(radians)));
            points.Add(new((int)Math.Round(x), (int)Math.Round(z)));
        }

        return [.. points];
    }

    internal enum ClickAt
    {
        JustUnder,
        Spacing,
    }

    // CA-H077-4c: in from the west along Z = 100 m, 20° towards +Z, a line of 0.5 m, 20° back and out to the east,
    // with a click on the way in just under (or at) the spacing from the end of the first curve, and when asked one
    // on the way out just under the spacing from the start of the second.
    internal static (Stroke Stroke, Mm2 EndOfFirst, Mm2 StartOfSecond) FrontierCase(ClickAt clickBefore, bool clickAfter)
    {
        var plain = new Path(60_000, 100_000, 0).Line(20_000).Arc(20).Line(500).Arc(-20).Line(20_000).Build();
        var arcs = ArcIndices(plain);
        var (endOfFirst, startOfSecond) = (plain.Points[arcs[0] + 1].Position, plain.Points[arcs[1]].Position);
        var (points, sagittas) = Flat(plain);
        var list = points.ToList();
        var sagittaList = sagittas.ToList();

        var before = ClickOnTheLine(list[0], list[1], endOfFirst, clickBefore, towardsTheEnd: true);
        if (clickAfter)
        {
            var after = ClickOnTheLine(list[^2], list[^1], startOfSecond, ClickAt.JustUnder, towardsTheEnd: false);
            list.Insert(list.Count - 1, after);
            sagittaList.Add(0);
        }

        list.Insert(1, before);
        sagittaList.Insert(0, 0);

        return (Of([.. list], [.. sagittaList]), endOfFirst, startOfSecond);
    }

    // The point of a line along X whose squared distance to the target is the last under s² (or the first at s² or
    // over), walking from the far end of the line towards the target.
    private static Mm2 ClickOnTheLine(Mm2 from, Mm2 to, Mm2 target, ClickAt at, bool towardsTheEnd)
    {
        var spacingSquared = (long)Spacing * Spacing;
        var step = towardsTheEnd ? 1 : -1;
        var x = towardsTheEnd ? from.X : to.X;
        while (DistanceSquared(new(x + step, from.Z), target) >= spacingSquared)
        {
            x += step;
        }

        // x is the last at the spacing or over; one more step is the first under it.
        return new(at == ClickAt.Spacing ? x : x + step, from.Z);
    }

    private static Stroke ArcBetweenLines(int dx, int dz)
    {
        var (start, end) = (new Mm2(20_000, 0), new Mm2(20_000 + dx, dz));

        return Of([new(0, 0), start, end, new(end.X + 20_000, dz)], [0, 170, 0]);
    }

    private static (int Dx, int Dz) LargestChordUnder(int spacing)
    {
        var limit = (long)spacing * spacing;
        var best = (Dx: 0, Dz: 0, Squared: 0L);
        for (var dx = spacing - 100; dx < spacing; dx++)
        {
            var dz = (int)Math.Sqrt(limit - 1 - ((long)dx * dx));
            while ((long)dx * dx + ((long)dz * dz) >= limit)
            {
                dz--;
            }

            var squared = ((long)dx * dx) + ((long)dz * dz);
            if (squared > best.Squared)
            {
                best = (dx, dz, squared);
            }
        }

        return (best.Dx, best.Dz);
    }

    private static StraightVertex Vertex(Stroke stroke, int i) => StraightStroke.Classify(
        new(stroke.Points[i - 1].Position, stroke.Points[i].Position, stroke.Points[i + 1].Position), Wide, Straight);

    private static void AssertHalfOf(Circle circle, int sagitta, Mm2 start, Mm2 end, int halfSagitta)
    {
        Assert.Equal(Math.Sign(sagitta), Math.Sign(halfSagitta));
        Assert.True(ArcRadius.IsAtLeast(start, end, halfSagitta, MinRadiusMm));
        var vertices = new Mm2[ArcSampling.ChordCount(start, end, halfSagitta) + 1];
        ArcSampling.WriteVertices(start, end, halfSagitta, vertices);
        Assert.All(vertices, vertex => Assert.InRange(circle.Off(vertex), 0, ToleranceMm + 1));
    }

    // CA-H077-8: two nodes in a row the spacing apart at least, unless both are clicks.
    private static void AssertSpacedInARow(Stroke stroke, IReadOnlyList<Stroke> sections)
    {
        var clicks = Clicks(stroke);
        var nodes = new[] { stroke.Points[0].Position }.Concat(InnerNodes(sections)).Append(stroke.Points[^1].Position).ToArray();
        for (var i = 1; i < nodes.Length; i++)
        {
            Assert.True(
                (clicks.Contains(nodes[i - 1]) && clicks.Contains(nodes[i]))
                || DistanceSquared(nodes[i - 1], nodes[i]) >= (long)Spacing * Spacing,
                $"Nodes {nodes[i - 1]} and {nodes[i]} closer than the spacing");
        }
    }

    // The ends and the vertices between two lines that stay on the axis (rule 5).
    internal static HashSet<Mm2> Clicks(Stroke stroke)
    {
        var clicks = new HashSet<Mm2> { stroke.Points[0].Position, stroke.Points[^1].Position };
        for (var i = 1; i < stroke.Points.Length - 1; i++)
        {
            if (stroke.Primitives[i - 1].SagittaMm == 0 && stroke.Primitives[i].SagittaMm == 0
                && Vertex(stroke, i) is StraightVertex.Aligned or StraightVertex.Gentle)
            {
                clicks.Add(stroke.Points[i].Position);
            }
        }

        return clicks;
    }

    private static void CheckProperties(Stroke stroke, Tally tally)
    {
        var label = string.Join(" → ", stroke.Points.ToArray().Select(point => point.Position));
        var sections = StrokeNodes.Split(stroke, Limits);
        var reversed = StrokeNodes.Split(Reverse(stroke), Limits);

        Assert.True(InnerNodes(sections).Reverse().SequenceEqual(InnerNodes(reversed)), $"Not the same both ways: {label}");
        AssertSpacedInARow(stroke, sections);
        var cut = AssertSameAxis(stroke, sections, label);
        CountShortLines(stroke, sections, cut, tally, label);
    }

    // Every primitive of the stroke is in the sections as it was, or cut at a middle into two arcs bent the same way,
    // neither tighter than the minimum radius: no arc becomes a line. Returns which primitives were cut.
    private static bool[] AssertSameAxis(Stroke stroke, IReadOnlyList<Stroke> sections, string label)
    {
        var (points, sagittas) = Joined(sections);
        var cut = new bool[stroke.Primitives.Length];
        var at = 0;
        for (var i = 0; i < stroke.Primitives.Length; i++)
        {
            Assert.Equal(stroke.Points[i].Position, points[at]);
            var sagitta = stroke.Primitives[i].SagittaMm;
            if (points[at + 1] == stroke.Points[i + 1].Position)
            {
                Assert.Equal(sagitta, sagittas[at]);
                at++;
                continue;
            }

            cut[i] = true;
            Assert.True(sagitta != 0, $"A line was cut: {label}");
            for (var half = 0; half < 2; half++, at++)
            {
                Assert.Equal(Math.Sign(sagitta), Math.Sign(sagittas[at]));
                Assert.True(ArcRadius.IsAtLeast(points[at], points[at + 1], sagittas[at], MinRadiusMm), $"Half under the radius: {label}");
            }

            Assert.Equal(stroke.Points[i + 1].Position, points[at]);
        }

        Assert.Equal(points.Length - 1, at);

        return cut;
    }

    // Between two curves with a line under the spacing: one node at most, among the ends of that line, and neither
    // curve cut at its middle.
    private static void CountShortLines(Stroke stroke, IReadOnlyList<Stroke> sections, bool[] cut, Tally tally, string label)
    {
        var arcs = ArcIndices(stroke);
        var nodes = InnerNodes(sections).ToHashSet();
        var spacingSquared = (long)Spacing * Spacing;
        for (var j = 1; j < arcs.Length; j++)
        {
            var (first, second) = (arcs[j - 1], arcs[j]);
            if (DistanceSquared(stroke.Points[first + 1].Position, stroke.Points[second].Position) >= spacingSquared)
            {
                continue;
            }

            tally.ShortLinesBetweenCurves++;
            var between = Enumerable.Range(first + 1, second - first).Count(i => nodes.Contains(stroke.Points[i].Position));
            Assert.True(between <= 1, $"Two nodes between curves: {label}");
            Assert.False(cut[first] || cut[second], $"A curve by a short line cut at its middle: {label}");
            tally.WithNoNodeBetweenCurves += between == 0 ? 1 : 0;
        }
    }

    // From (100; 100) east, 3 to 8 legs of 2 to 4 m turning 10° to 35° either way.
    internal static Mm2[] RandomChain(Random random)
    {
        var points = new List<Mm2> { new(100_000, 100_000) };
        var (x, z, heading) = (100_000.0, 100_000.0, 0.0);
        var legs = random.Next(3, 9);
        for (var leg = 0; leg < legs; leg++)
        {
            var length = leg == 0 || leg == legs - 1 ? 10_000 : random.Next(2_000, 4_001);
            (x, z) = (x + (length * Math.Cos(heading)), z + (length * Math.Sin(heading)));
            points.Add(new((int)Math.Round(x), (int)Math.Round(z)));
            heading += random.Next(10, 36) * (random.Next(2) == 0 ? 1 : -1) * Math.PI / 180;
        }

        return [.. points];
    }

    private sealed class Tally
    {
        public int ShortLinesBetweenCurves { get; set; }

        public int WithNoNodeBetweenCurves { get; set; }
    }

    // The circle of an arc, in doubles: only to measure how far a point is off it.
    internal readonly record struct Circle(double CentreX, double CentreZ, double Radius)
    {
        public static Circle Of(Mm2 start, Mm2 end, int sagitta)
        {
            var (x, z) = ((double)end.X - start.X, (double)end.Z - start.Z);
            var chord = Math.Sqrt((x * x) + (z * z));
            var radius = ((chord * chord / 4) + ((double)sagitta * sagitta)) / (2 * Math.Abs(sagitta));
            var fromMiddle = sagitta - (Math.Sign(sagitta) * radius);
            var (wayX, wayZ) = (x / chord, z / chord);

            return new(start.X + (x / 2) + (wayZ * fromMiddle), start.Z + (z / 2) - (wayX * fromMiddle), radius);
        }

        public double Off(Mm2 point)
        {
            var (x, z) = (point.X - CentreX, point.Z - CentreZ);

            return Math.Abs(Math.Sqrt((x * x) + (z * z)) - Radius);
        }
    }

    // A stroke walked with lines and arcs of the minimum radius tangent to them, each vertex rounded to the grid and
    // each sagitta rounded towards the line until the arc is not tighter than the radius. East is +X, south +Z, and
    // a positive turn goes towards +Z.
    internal sealed class Path
    {
        private readonly List<Mm2> _points = [];
        private readonly List<int> _sagittas = [];
        private double _x;
        private double _z;
        private double _heading;

        public Path(double x, double z, double headingDegrees)
        {
            (_x, _z, _heading) = (x, z, headingDegrees * Math.PI / 180);
            _points.Add(Rounded());
        }

        public Path Line(double lengthMm)
        {
            (_x, _z) = (_x + (lengthMm * Math.Cos(_heading)), _z + (lengthMm * Math.Sin(_heading)));
            _points.Add(Rounded());
            _sagittas.Add(0);

            return this;
        }

        public Path Arc(double turnDegrees)
        {
            var radius = (double)MinRadiusMm;
            var sign = Math.Sign(turnDegrees);
            var turn = turnDegrees * Math.PI / 180;
            var (centreX, centreZ) = (_x - (sign * radius * Math.Sin(_heading)), _z + (sign * radius * Math.Cos(_heading)));
            _heading += turn;
            (_x, _z) = (centreX + (sign * radius * Math.Sin(_heading)), centreZ - (sign * radius * Math.Cos(_heading)));
            var (start, end) = (_points[^1], Rounded());
            var sagitta = (int)(radius * (1 - Math.Cos(turn / 2)));
            while (!ArcRadius.IsAtLeast(start, end, sign * sagitta, MinRadiusMm))
            {
                sagitta--;
            }

            _points.Add(end);
            _sagittas.Add(sign * sagitta);

            return this;
        }

        public Stroke Build() => Of([.. _points], [.. _sagittas]);

        private Mm2 Rounded() =>
            new((int)Math.Round(_x, MidpointRounding.AwayFromZero), (int)Math.Round(_z, MidpointRounding.AwayFromZero));
    }
}
