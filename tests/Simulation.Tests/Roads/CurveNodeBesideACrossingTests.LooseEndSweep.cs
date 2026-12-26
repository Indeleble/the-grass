using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story herramientas-de-trazado 079b-6: the platform is the outline of every loose end together, however many there are.
public sealed partial class CurveNodeBesideACrossingTests
{
    private const int FarMm = 20_000;

    private static readonly int[][] StubLengths = [[2_000], [3_000], [2_000, 3_000, 2_500], [4_000, 2_000]];

    private static int[][] StubWidths => [[Narrowest], [Widest], [Narrowest, Widest], [Widest, Narrowest]];

    // CA-H079b6-1: from one to five loose ends side by side, with every angle, width and length the rules allow, beside
    // no road, one, two or three.
    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void AnyNumberOfLooseEnds_ArePartOfThePlatform(int count)
    {
        var sweep = new Sweep();
        foreach (var gap in new[] { 20, 22, 25, 30, 35, 45, 60, 90 })
        {
            foreach (var widths in StubWidths)
            {
                foreach (var lengths in StubLengths)
                {
                    foreach (var turn in new[] { 0, 17 })
                    {
                        var stubs = Enumerable.Range(0, count)
                            .Select(i => new Arm(turn + (i * gap), lengths[i % lengths.Length], widths[i % widths.Length], IsLoose: true)).ToArray();
                        var last = turn + ((count - 1) * gap);
                        if (count > 1)
                        {
                            sweep.Look(stubs);
                        }

                        foreach (var road in new[] { Narrowest, Widest })
                        {
                            Arm Long(double degrees) => new(degrees, FarMm, road, IsLoose: false);
                            sweep.Look([Long((turn + last + 360) / 2.0), .. stubs]);
                            sweep.Look([Long(last + gap), .. stubs]);
                            sweep.Look([Long(last + gap), Long(turn - gap), .. stubs]);
                            sweep.Look([Long(last + gap), Long(turn - gap), Long((turn + last + 360) / 2.0), .. stubs]);
                        }
                    }
                }
            }
        }

        sweep.AssertAllCovered(atLeast: 50);
    }

    // CA-H079b6-2: loose ends with roads between them, and none of them the same width as the next.
    [Fact]
    public void LooseEndsAmongRoads_ArePartOfThePlatform()
    {
        var sweep = new Sweep();
        foreach (var gap in new[] { 20, 30, 40, 55 })
        {
            foreach (var widths in StubWidths)
            {
                for (var loose = 1; loose < 1 << 5; loose++)
                {
                    sweep.Look([.. Enumerable.Range(0, 5).Select(i => (loose & (1 << i)) != 0
                        ? new Arm(9 + (i * gap), 2_000 + (i * 300), widths[i % widths.Length], IsLoose: true)
                        : new Arm(9 + (i * gap), FarMm, widths[(i + 1) % widths.Length], IsLoose: false))]);
                }
            }
        }

        sweep.AssertAllCovered(atLeast: 100);
    }

    // CA-H079b6-3: two nodes fused into one junction, with one road that goes on or two and the rest loose.
    [Trait("Category", "Slow")]
    [Fact]
    public void LooseEndsOfAFusedJunction_ArePartOfThePlatform()
    {
        var sweep = new Sweep();
        foreach (var apart in new[] { 2_000, 3_000 })
        {
            foreach (var widths in StubWidths)
            {
                foreach (var (first, second) in new[] { (90, 180), (120, 240), (140, 220), (60, 200), (100, 260) })
                {
                    foreach (var (third, fourth) in new[] { (0, 90), (-60, 60), (-30, 40), (20, -80), (-120, 80) })
                    {
                        for (var loose = 0b0001; loose < 0b1111; loose++)
                        {
                            Arm Of(int i, int degrees) => (loose & (1 << i)) != 0
                                ? new(degrees, 2_000 + (i * 200), widths[i % widths.Length], IsLoose: true)
                                : new(degrees, FarMm, widths[i % widths.Length], IsLoose: false);
                            sweep.LookFused(apart, [Of(0, first), Of(1, second)], [Of(2, third), Of(3, fourth)]);
                        }
                    }
                }
            }
        }

        sweep.AssertAllCovered(atLeast: 100);
    }

    private readonly record struct Arm(double Degrees, int LengthMm, int WidthMm, bool IsLoose)
    {
        public JunctionBranch From(Mm2 node, long id, bool isWhole) =>
            new(id, At(node, Direction(Degrees), isWhole ? FarMm : LengthMm), WidthMm) { EndsLoose = IsLoose && !isWhole };
    }

    // Every combination that the rules take with long roads, and which of them do not cover the same with the short ones.
    private sealed class Sweep
    {
        private readonly List<string> _failed = [];
        private int _count;

        public void Look(Arm[] arms) => Look([(X, 100, arms)], inner: null);

        public void LookFused(int apartMm, Arm[] first, Arm[] second)
        {
            var other = At(X, Direction(0), apartMm);
            Look([(X, 100, first), (other, 101, second)], inner: (X, other));
        }

        public void AssertAllCovered(int atLeast)
        {
            Assert.True(_count >= atLeast, $"only {_count} combinations");
            Assert.True(_failed.Count == 0, $"{_failed.Count} of {_count}: {string.Join(" | ", _failed.Take(5))}");
        }

        private void Look((Mm2 At, long Id, Arm[] Arms)[] nodes, (Mm2 From, Mm2 To)? inner)
        {
            CompoundJunction Built(bool isWhole)
            {
                var ends = nodes.Select((node, n) => new JunctionNode(
                    node.Id,
                    node.At,
                    [
                        .. node.Arms.Select((arm, i) => arm.From(node.At, (10 * n) + i + 1, isWhole)),
                        .. inner is { } road ? new JunctionBranch[] { new(99, n == 0 ? road.To : road.From, Narrowest) } : [],
                    ]));

                return CompoundJunction.Merge([.. ends], Rules.JunctionShape, Rules.JunctionLimits)[0];
            }

            var whole = Built(isWhole: true);
            if (whole.Cause is not null || whole.NodeIds.Length != nodes.Length)
            {
                return;
            }

            _count++;
            var label = string.Join(" + ", nodes.Select(node => string.Join(
                ", ", node.Arms.Select(arm => $"{arm.Degrees}° {arm.LengthMm}×{arm.WidthMm}{(arm.IsLoose ? " loose" : string.Empty)}"))));
            if (Built(isWhole: false).Pieces is not { } pieces)
            {
                _failed.Add($"{label}: not drawn");
                return;
            }

            foreach (var node in nodes)
            {
                foreach (var arm in node.Arms)
                {
                    if (FirstPointLeftOut(pieces, whole.Pieces!, node.At, (Direction(arm.Degrees), arm.LengthMm, arm.WidthMm)) is { } point)
                    {
                        _failed.Add($"{label}: {arm.Degrees}° left out {point}");
                        return;
                    }
                }
            }
        }
    }
}
