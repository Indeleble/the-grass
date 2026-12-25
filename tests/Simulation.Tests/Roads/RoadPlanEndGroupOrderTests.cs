using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story herramientas-de-trazado 074, previa r785, finding 8: the order of the strokes never decides whether a plan
// is buildable. Chains and fans of two to four ends beside a street, of the plan or built, in every order.
public sealed class RoadPlanEndGroupOrderTests
{
    private const int Path = 1_500;
    private const int Cases = 300;

    private static readonly RoadPlanRules Rules = RoadRulesOfData.Rules;
    private static readonly (Mm2 Start, Mm2 End) Street = (new(100_000, 100_000), new(120_000, 100_000));

    // T reaches for U; U and W reach for each other; all three have their foot on the street.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Ends_InAChainBesideAStreet_ShareOneStopInEveryOrder(bool isBuilt)
    {
        RoadPlanSection[] ends =
        [
            Straight(new(110_000, 101_400), new(100_000, 110_000)),
            Straight(new(111_300, 101_300), new(111_300, 110_000)),
            Straight(new(112_400, 101_300), new(120_000, 110_000)),
        ];

        Assert.All(OrdersOf(isBuilt ? ends : [.. ends, Straight(Street.Start, Street.End)]), order =>
        {
            var network = NetworkOf(isBuilt);
            var topology = RoadPlanTopology.Resolve(Plan(order.Select(item => item.Section)), network, Rules);
            var starts = order.Select((item, at) => (item.Original, Stop: topology[at].Stops[0]))
                .Where(item => item.Original < ends.Length).Select(item => item.Stop.Identity);
            Assert.Single(starts.Distinct());
        });
    }

    [Theory]
    [Trait("Category", "Slow")]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Ends_BesideAStreet_GetTheSameVerdictInEveryOrder(bool isFan, bool isBuilt)
    {
        var dependent = new List<string>();
        for (var seed = 0; seed < Cases; seed++)
        {
            var random = new Random(seed);
            var ends = isFan ? Fan(random) : Chain(random);
            RoadPlanSection[] sections = isBuilt ? ends : [.. ends, Straight(Street.Start, Street.End)];
            var verdicts = OrdersOf(sections).Select(order => (order, Verdict: VerdictOf(order, isBuilt)))
                .DistinctBy(item => item.Verdict).Take(2).ToList();
            if (verdicts.Count > 1)
            {
                dependent.Add($"seed {seed}: {Describe(ends)}\n" + string.Join('\n', verdicts.Select(item =>
                    $"  order {string.Join(string.Empty, item.order.Select(section => section.Original))}: {item.Verdict}")));
            }
        }

        Assert.True(dependent.Count == 0, $"{dependent.Count} plans depend on the order\n{string.Join('\n', dependent.Take(4))}");
    }

    // Ends one after another along the street, each within reach of the next.
    private static RoadPlanSection[] Chain(Random random)
    {
        var count = random.Next(2, 5);
        var x = 108_000;
        return [.. Enumerable.Range(0, count).Select(i =>
        {
            x += 100 * random.Next(9, 17);
            var near = new Mm2(x, 100_000 + (100 * random.Next(7, 20)));
            return Straight(near, new(98_000 + (i * 8_000), 111_000), Width(random));
        })];
    }

    // Ends around one point beside the street, each stroke leaving its own way.
    private static RoadPlanSection[] Fan(Random random)
    {
        var count = random.Next(2, 5);
        var centre = new Mm2(110_000, 100_000 + (100 * random.Next(8, 22)));
        return [.. Enumerable.Range(0, count).Select(i =>
        {
            var near = new Mm2(centre.X + (100 * random.Next(-9, 10)), centre.Z + (100 * random.Next(-7, 8)));
            return Straight(near, new(98_000 + (i * 8_000), 111_000), Width(random));
        })];
    }

    private static int Width(Random random) => random.Next(4) == 0 ? 2 * Path : Path;

    private static string Describe(RoadPlanSection[] ends) => string.Join(" ", ends.Select(section =>
    {
        var points = section.Stroke.Points;
        return $"({points[0].Position.X},{points[0].Position.Z})->({points[^1].Position.X},{points[^1].Position.Z})w{section.WidthMm}";
    }));

    // Class and reason codes of each section, listed in the order they were drawn in here.
    private static string VerdictOf((RoadPlanSection Section, int Original)[] order, bool isBuilt)
    {
        var evaluation = new PlanEvaluation();
        new RoadPlanEvaluator(Rules).Evaluate(
            Plan(order.Select(item => item.Section)), new RoadTestWorld(NetworkOf(isBuilt), TestTerrain.Flat), evaluation);

        return string.Join(" | ", order.Zip(evaluation.Parts).OrderBy(item => item.First.Original).Select(item =>
            $"{item.Second.Class} {string.Join(',', item.Second.Reasons.Select(reason => reason.Code).Distinct().Order(StringComparer.Ordinal))}"));
    }

    private static IEnumerable<(RoadPlanSection Section, int Original)[]> OrdersOf(RoadPlanSection[] sections) =>
        Permutations([.. sections.Select((section, i) => (section, i))]);

    private static IEnumerable<T[]> Permutations<T>(T[] items) =>
        items.Length <= 1
            ? [items]
            : items.SelectMany((first, i) =>
                Permutations<T>([.. items[..i], .. items[(i + 1)..]]).Select(rest => (T[])[first, .. rest]));

    private static RoadTestNetwork NetworkOf(bool isBuilt)
    {
        var network = new RoadTestNetwork();
        if (isBuilt)
        {
            network.AddSection(Street.Start, 0, Street.End, 0, Path, RoadProfileMode.FixedGrade);
        }

        return network;
    }

    private static RoadPlan Plan(IEnumerable<RoadPlanSection> sections) => new([.. sections]);

    private static RoadPlanSection Straight(Mm2 start, Mm2 end, int widthMm = Path) =>
        new(new Stroke([new StrokePoint(start), new StrokePoint(end)], [new Primitive(0)]), widthMm);
}
