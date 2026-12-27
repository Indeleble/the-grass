using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story herramientas-de-trazado 068d, findings D1 to D3 of its review: whatever meets at a node, two lines, two arcs or one
// of each, a turn that is only the rounding to the grid is no corner; and a corner is never taken for rounding.
public sealed class JointsWithinTheRoundingTests
{
    // The minimum of min_node_spacing_m in limits.schema.json.
    private const int LeastNodeSpacingMm = 500;

    private static readonly RoadPlanRules Rules = RoadRulesOfData.Rules;

    private static int WidthMm => Rules.Types[0].MinWidthMm;

    // D1: two arcs that touch; D3: a line of 12.7 mm between the end of an arc and an aligned click.
    private static Mm2[] CaseOf(string name) => name switch
    {
        "two arcs" => [new(83_262, 110_948), new(100_000, 100_000), new(101_737, 99_006), new(94_424, 117_621)],
        "two lines" => [new(91_452, 81_919), new(100_000, 100_000), new(103_025, 96_627), new(116_378, 81_738)],
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    [Theory]
    [InlineData("two arcs", false)]
    [InlineData("two arcs", true)]
    [InlineData("two lines", false)]
    [InlineData("two lines", true)]
    public void NodeThatOnlyTheRoundingTurns_IsBuilt(string name, bool reversed)
    {
        var points = CaseOf(name);
        var plan = SplitOf(reversed ? [.. points.Reverse()] : points, Rules);
        var game = new CurveNodeGame();

        Assert.Empty(ReasonsOf(plan, Rules));
        Assert.True(game.Build(plan).Applied);
    }

    // Rule 4 of the nodes (ADR-0016 D3): a kink left with no arc is no point of cut, though the arc of the next one starts there.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void KinkWithNoArcWhereAnotherArcStarts_IsNoNode(bool reversed)
    {
        // 3.3°, 107.4° and 13.4°, with 0.8 and 2.4 m between them.
        Mm2[] points = [new(81_283, 92_952), new(100_000, 100_000), new(100_773, 100_343), new(101_040, 98_007), new(98_655, 78_150)];
        var plan = SplitOf(reversed ? [.. points.Reverse()] : points, Rules);

        Assert.DoesNotContain(points[1], plan.Sections.Select(section => section.Stroke.Points[0].Position));
        Assert.DoesNotContain(points[1], plan.Sections.Select(section => section.Stroke.Points[^1].Position));
        Assert.Empty(ReasonsOf(plan, Rules));
    }

    // A corner that a stroke of curves draws beside an arc of the radius keeps its node: it is a corner of the junctions.
    [Fact]
    public void CornerBesideAnArcOfTheRadius_IsANode()
    {
        var arc = Arc(new(100_000, 100_000), 0, 6_000, turnsRight: true);
        var end = arc.Points[1].Position;
        var stroke = new Stroke([.. arc.Points.ToArray(), new(Towards(end, 80, 20_000))], [arc.Primitives[0], default]);

        var sections = StrokeNodes.Split(stroke, new(Rules.MinNodeSpacingMm, WidthMm, TightKinksTests.Limits));

        Assert.Equal(2, sections.Count);
        Assert.Equal(end, sections[1].Points[0].Position);
    }

    // Two or three turns, slight or sharp, on any heading, with 0.5 to 2.5 m between the clicks: with the spacing of the data
    // from the leg it lets the tool draw, and with the least the schema allows from half a metre.
    [Theory]
    [InlineData(2_000, 2_000, 2_500)]
    [InlineData(2_000, 500, 2_500)]
    [InlineData(LeastNodeSpacingMm, 500, 2_500)]
    public void ShortLegsOnAnyHeading_AreNeverRejected(int spacingMm, int leastLegMm, int mostLegMm)
    {
        const int Trials = 1_500;
        var rules = WithSpacing(spacingMm);
        var random = new Random(686 + spacingMm + leastLegMm);
        var rejected = new List<string>();
        for (var trial = 0; trial < Trials; trial++)
        {
            var (points, label) = RandomStroke(random, spacingMm, leastLegMm, mostLegMm);
            var reasons = ReasonsOf(SplitOf(points, rules), rules);
            if (reasons.Length > 0)
            {
                rejected.Add($"{label}: {string.Join(" → ", points)}: {string.Join(", ", reasons)}");
            }
        }

        Assert.True(rejected.Count == 0, $"{rejected.Count} of {Trials}:\n{string.Join("\n", rejected.Take(10))}");
    }

    // A slight turn beside a sharp one, whose arc takes nearly the whole leg: from the leg the tool lets draw. The least of
    // them are left with no arc, and the arc of the sharp one starts there.
    [Theory]
    [InlineData(15, 60)]
    [InlineData(4, 135)]
    public void SlightTurnBesideASharpOne_IsNeverRejected(int mostSlight, int leastSharp)
    {
        const int Trials = 2_500;
        var random = new Random(687);
        var rejected = new List<string>();
        for (var trial = 0; trial < Trials; trial++)
        {
            var (slight, sharp) = (Turn(random, 3, mostSlight), Turn(random, leastSharp, 145));
            var points = Turning(random.NextDouble() * 360, random.Next(2) == 0 ? [slight, sharp] : [sharp, slight], [random.Next(2_000, 2_500)]);
            if (IsAKink(points, 1) && IsAKink(points, 2) && ReasonsOf(SplitOf([.. points], Rules), Rules) is { Length: > 0 } reasons)
            {
                rejected.Add($"{slight:0.0}°, {sharp:0.0}°: {string.Join(" → ", points)}: {string.Join(", ", reasons)}");
            }
        }

        Assert.True(rejected.Count == 0, $"{rejected.Count} of {Trials}:\n{string.Join("\n", rejected.Take(10))}");
    }

    // Previa r991, E1: a square U of 2 m leaves half a metre between its sides.
    [Theory]
    [InlineData(2_000, false)]
    [InlineData(2_000, true)]
    [InlineData(2_500, false)]
    [InlineData(2_500, true)]
    public void SquareUWiderThanTheRoad_IsBuilt(int legMm, bool reversed)
    {
        Mm2[] points = [new(80_000, 100_000), new(100_000, 100_000), new(100_000, 100_000 + legMm), new(80_000, 100_000 + legMm)];
        var plan = SplitOf(reversed ? [.. points.Reverse()] : points, Rules);

        Assert.Empty(ReasonsOf(plan, Rules));
        Assert.True(new CurveNodeGame().Build(plan).Applied);
    }

    // The same with any two sharp turns that add up to 150° to 180°, on any heading.
    [Fact]
    public void UWithItsSidesMoreThanAWidthApart_IsNeverRejected()
    {
        const int Trials = 2_500;
        var random = new Random(689);
        var rejected = new List<string>();
        var built = 0;
        for (var trial = 0; trial < Trials; trial++)
        {
            var side = random.Next(2) == 0 ? 1 : -1;
            var sum = 150 + (30 * random.NextDouble());
            var first = sum - 145 + ((290 - sum) * random.NextDouble());
            double[] turns = [side * first, side * (sum - first)];
            var points = Turning(random.NextDouble() * 360, turns, [random.Next(2_000, 2_500)]);
            if (FoldsBack(points, turns) || !IsAKink(points, 1) || !IsAKink(points, 2))
            {
                continue;
            }

            built++;
            if (ReasonsOf(SplitOf([.. points], Rules), Rules) is { Length: > 0 } reasons)
            {
                rejected.Add($"{first:0.0}°, {sum - first:0.0}°: {string.Join(" → ", points)}: {string.Join(", ", reasons)}");
            }
        }

        Assert.True(built > Trials / 2, $"only {built} of {Trials} are wide enough");
        Assert.True(rejected.Count == 0, $"{rejected.Count} of {built}:\n{string.Join("\n", rejected.Take(10))}");
    }

    // A narrower one is rejected for its ends, two nodes closer than the data allow, or for closing on itself.
    [Theory]
    [InlineData(1_800, RoadPlanReasons.NodeSpacing)]
    [InlineData(1_400, RoadPlanReasons.MinRing)]
    public void NarrowerSquareU_IsRejected(int legMm, string reason) => Assert.Equal(
        [reason],
        ReasonsOf(SplitOf([new(80_000, 100_000), new(100_000, 100_000), new(100_000, 100_000 + legMm), new(80_000, 100_000 + legMm)], Rules), Rules).Distinct());

    // A corner of 10° between two arcs of 6 m, far over what the grid turns them, is a junction; without it, no node of one.
    [Theory]
    [InlineData(0, true)]
    [InlineData(10, false)]
    [InlineData(45, false)]
    public void CornerBetweenTwoArcs_IsAJunction(int turnDegrees, bool isCurveNode)
    {
        var node = new Mm2(100_000, 100_000);
        var before = Arc(node, 180, 6_000, turnsRight: true);
        var after = Arc(node, turnDegrees, 6_000, turnsRight: true);

        Assert.Equal(isCurveNode, IsCurveNode(PlanOf(before, after), node));
    }

    // The two lines of an aligned click are one road; those of a corner are not.
    [Theory]
    [InlineData(12, 0, true)]
    [InlineData(12, 1, true)]
    [InlineData(20_000, 2_000, false)]
    public void NodeBetweenTwoLines_IsOfACurveOnlyIfItIsAligned(int lengthMm, int asideMm, bool isCurveNode)
    {
        var node = new Mm2(100_000, 100_000);

        Assert.Equal(isCurveNode, IsCurveNode(PlanOf(Line(new(80_000, 100_000), node), Line(node, new(node.X + lengthMm, node.Z + asideMm))), node));
    }

    // D2, written by hand: arcs of the minimum radius on both sides of a line of 3 to 8 mm that turns half of a corner at each
    // end. In one section, in two with the node at either end of the line, and in three.
    [Theory]
    [InlineData(3, 45)]
    [InlineData(3, -45)]
    [InlineData(3, 20)]
    [InlineData(8, 20)]
    [InlineData(8, -20)]
    public void CornerHiddenInALineOfMillimetres_IsRejected(int lineMm, int halfTurnDegrees)
    {
        var stroke = ArcsAcrossALine(lineMm, halfTurnDegrees);
        Stroke[][] plans =
        [
            [stroke],
            [Part(stroke, 0, 1), Part(stroke, 1, 3)],
            [Part(stroke, 0, 2), Part(stroke, 2, 3)],
            [Part(stroke, 0, 1), Part(stroke, 1, 2), Part(stroke, 2, 3)],
        ];

        Assert.All(plans, sections =>
        {
            Assert.NotEmpty(ReasonsOf(PlanOf(sections), Rules));
            Assert.NotEmpty(ReasonsOf(PlanOf([.. sections.Reverse().Select(Reversed)]), Rules));
        });
    }

    // The same between two lines: 45° at each end of a line of a millimetre, which an aligned click may be off by.
    [Fact]
    public void CornerOfTwoLinesHiddenInAThird_IsRejected()
    {
        var stroke = new Stroke(
            [new(new(80_000, 100_000)), new(new(100_000, 100_000)), new(new(100_001, 100_001)), new(new(100_001, 120_000))],
            [default, default, default]);

        Assert.NotEmpty(ReasonsOf(PlanOf(stroke), Rules));
    }

    // The same corner with the line and its arc already built: the arc of the plan starts at the free end of the line.
    [Fact]
    public void CornerHiddenInALineOfTheNetwork_IsRejected()
    {
        var stroke = ArcsAcrossALine(3, 45);
        var game = new CurveNodeGame();
        Assert.True(game.Build(PlanOf(Part(stroke, 0, 2))).Applied);

        Assert.Contains(
            RoadPlanReasons.Overlap,
            game.Preview(PlanOf(Part(stroke, 2, 3))).Parts.SelectMany(part => part.Reasons).Select(reason => reason.Code));
    }

    private static Stroke ArcsAcrossALine(int lineMm, int halfTurnDegrees)
    {
        var start = new Mm2(100_000, 100_000);
        var before = Reversed(Arc(start, 180, 6_000, turnsRight: true));
        var end = Towards(start, halfTurnDegrees, lineMm);
        var after = Arc(end, 2 * halfTurnDegrees, 6_000, turnsRight: true);

        return new([before.Points[0], new(start), .. after.Points.ToArray()], [before.Primitives[0], default, after.Primitives[0]]);
    }

    // A sixth of a turn that leaves the point on that heading. One that turns right, towards +Z going east, bulges to the left.
    private static Stroke Arc(Mm2 from, double headingDegrees, int radiusMm, bool turnsRight)
    {
        var side = turnsRight ? 1 : -1;
        var sagitta = (int)Math.Round(radiusMm * (1 - Math.Cos(Math.PI / 6)));

        return new([new(from), new(Towards(from, headingDegrees + (side * 30), radiusMm))], [new(side * sagitta)]);
    }

    private static (Mm2[] Points, string Label) RandomStroke(Random random, int spacingMm, int leastLegMm, int mostLegMm)
    {
        while (true)
        {
            var turns = Enumerable.Range(0, random.Next(2, 4))
                .Select(_ => random.Next(2) == 0 ? Turn(random, 3, 15) : Turn(random, 15, 145))
                .ToArray();
            var points = Turning(
                random.NextDouble() * 360, turns, [.. Enumerable.Range(1, turns.Length - 1).Select(_ => random.Next(leastLegMm, mostLegMm))]);
            if (!ComesBack(points) && !EndsNear(points, spacingMm) && !FoldsBack(points, turns) && Enumerable.Range(1, turns.Length).All(i => IsAKink(points, i)))
            {
                return ([.. points], $"{string.Join(", ", turns.Select(turn => $"{turn:0.0}°"))}");
            }
        }
    }

    // CA-H068d-4 over the class: half a turn in two kinks less than a width apart, so that the road goes back over itself.
    [Fact]
    public void StrokeThatComesBackWithinItsWidth_IsAlwaysRejected()
    {
        var random = new Random(688);
        for (var trial = 0; trial < 500; trial++)
        {
            var first = Turn(random, 60, 120);
            var points = Turning(
                random.NextDouble() * 360, [first, (Math.Sign(first) * 180) - first], [random.Next(LeastNodeSpacingMm, WidthMm - 100)]);

            Assert.True(ReasonsOf(SplitOf([.. points], Rules), Rules).Length > 0, string.Join(" → ", points));
        }
    }

    // Either way, in degrees.
    private static double Turn(Random random, int least, int most) =>
        (random.Next(2) == 0 ? 1 : -1) * (least + ((most - least) * random.NextDouble()));

    // Those legs between ends of 20 m.
    private static List<Mm2> Turning(double headingDegrees, double[] turns, int[] legsMm)
    {
        var points = new List<Mm2> { new(100_000, 100_000) };
        points.Insert(0, Towards(points[0], headingDegrees, -20_000));
        foreach (var (turn, leg) in turns.Zip([.. legsMm, 20_000]))
        {
            headingDegrees += turn;
            points.Add(Towards(points[^1], headingDegrees, leg));
        }

        return points;
    }

    // A slight turn on a short leg is a kink that is never rounded, and is rejected for the radius (previa r457 S1).
    private static bool IsAKink(List<Mm2> points, int i) => StraightStroke.IsToRound(
        new(points[i - 1], points[i], points[i + 1]), WidthMm, TightKinksTests.Limits);

    // Two sharp turns in a row the same way that come near half a turn, with less than a width between the legs beside them:
    // they may overlap. With more between them they are a U the player may draw (previa r991, E1).
    private static bool FoldsBack(List<Mm2> points, double[] turns) => Enumerable.Range(1, turns.Length - 1).Any(i =>
        turns[i - 1] * turns[i] > 0 && Math.Min(Math.Abs(turns[i - 1]), Math.Abs(turns[i])) >= 15 && Math.Abs(turns[i - 1] + turns[i]) > 150
        && GapBetween((points[i - 1], points[i]), (points[i + 1], points[i + 2])) < WidthMm);

    // Its ends cross or lie within a width of each other: they may overlap. Two kinks alone are for FoldsBack to say.
    private static bool ComesBack(List<Mm2> points) =>
        points.Count > 4 && GapBetween((points[0], points[1]), (points[^2], points[^1])) < WidthMm;

    // Its ends, which are nodes, are closer than two nodes may be: node_spacing, whatever is between them.
    private static bool EndsNear(List<Mm2> points, int spacingMm) =>
        Math.Sqrt(Math.Pow((double)points[^1].X - points[0].X, 2) + Math.Pow((double)points[^1].Z - points[0].Z, 2)) < spacingMm;

    // The least distance between two legs, none if they cross.
    private static double GapBetween((Mm2 From, Mm2 To) one, (Mm2 From, Mm2 To) other) =>
        AreAcross(one, other) && AreAcross(other, one)
            ? 0
            : new[] { Gap(one.From, other), Gap(one.To, other), Gap(other.From, one), Gap(other.To, one) }.Min();

    // Whether the ends of the second lie on both sides of the line of the first.
    private static bool AreAcross((Mm2 From, Mm2 To) line, (Mm2 From, Mm2 To) ends) =>
        Math.Sign(Side(line, ends.From)) * Math.Sign(Side(line, ends.To)) < 0;

    private static long Side((Mm2 From, Mm2 To) line, Mm2 point) =>
        (((long)line.To.X - line.From.X) * ((long)point.Z - line.From.Z)) - (((long)line.To.Z - line.From.Z) * ((long)point.X - line.From.X));

    private static double Gap(Mm2 point, (Mm2 From, Mm2 To) leg)
    {
        var (x, z) = ((double)leg.To.X - leg.From.X, (double)leg.To.Z - leg.From.Z);
        var at = Math.Clamp((((point.X - leg.From.X) * x) + ((point.Z - leg.From.Z) * z)) / ((x * x) + (z * z)), 0, 1);

        return Math.Sqrt(Math.Pow(point.X - leg.From.X - (at * x), 2) + Math.Pow(point.Z - leg.From.Z - (at * z), 2));
    }

    private static bool IsCurveNode(RoadPlan plan, Mm2 position)
    {
        var game = new CurveNodeGame();
        var graph = new RoadPlanGraph(plan, game.Network, Rules);
        var set = new PlanJunctionSet(game.Network, Rules, graph.Stops, graph.Edges);

        return set.IsCurveNode(set.Nodes.Single(node => node.Position == position));
    }

    private static Mm2 Towards(Mm2 from, double headingDegrees, double distanceMm)
    {
        var heading = headingDegrees * Math.PI / 180;

        return new(from.X + (int)Math.Round(distanceMm * Math.Cos(heading)), from.Z + (int)Math.Round(distanceMm * Math.Sin(heading)));
    }

    private static Stroke Line(Mm2 from, Mm2 to) => new([new(from), new(to)], [default]);

    private static Stroke Part(Stroke stroke, int from, int to) =>
        new([.. stroke.Points.ToArray()[from..(to + 1)]], [.. stroke.Primitives.ToArray()[from..to]]);

    private static Stroke Reversed(Stroke stroke) => new(
        [.. stroke.Points.ToArray().Reverse()],
        [.. stroke.Primitives.ToArray().Reverse().Select(primitive => new Primitive(-primitive.SagittaMm))]);

    private static RoadPlanRules WithSpacing(int spacingMm) => new(
        Rules.MaxRoadWidthMm, Rules.JunctionShape, Rules.JunctionLimits with { MinNodeSpacingMm = spacingMm },
        Rules.Elevation, Rules.Types, Rules.SurfaceWorkPerM2);

    private static RoadPlan SplitOf(Mm2[] points, RoadPlanRules rules) => PlanOf(
    [
        .. StrokeNodes.Split(
            StraightStroke.Round(points, WidthMm, TightKinksTests.Limits)!.Stroke,
            new(rules.MinNodeSpacingMm, WidthMm, TightKinksTests.Limits)),
    ]);

    private static RoadPlan PlanOf(params Stroke[] sections) =>
        new([.. sections.Select(section => new RoadPlanSection(section, WidthMm))]);

    private static string[] ReasonsOf(RoadPlan plan, RoadPlanRules rules) =>
        [.. new CurveNodeGame(rules: rules).Preview(plan).Parts.SelectMany(part => part.Reasons).Select(reason => reason.Code)];
}
