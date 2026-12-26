using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TheGrass.Simulation.Geometry;
using Xunit;
using static TheGrass.Simulation.Tests.Geometry.JunctionCatalog;

namespace TheGrass.Simulation.Tests.Geometry;

// Story herramientas-de-trazado 079b-6 (CA-H079b6-9): what two fused nodes cover is their roads, the road between them and
// the corners, with nothing left out and nothing to spare, whatever the angles, the widths and the distance; and it
// changes little by little as a road turns. It looks at the ground covered, not at how it is worked out.
public class FusedJunctionCoverTests
{
    private const int Narrow = 1_500;
    private const int Wide = 4_000;

    // Past the farthest that two nodes of the widest roads are fused.
    private const int FarthestApartMm = 12_000;

    // The plans of the fifth review, the ones at four metres and those of the sixth.
    [Theory]
    [InlineData(3_000, 90, 130, Narrow)]
    [InlineData(3_000, 120, 134, Narrow)]
    [InlineData(3_000, 120, 136, Narrow)]
    [InlineData(4_000, 90, 130, Narrow)]
    [InlineData(4_000, 90, 135, Narrow)]
    [InlineData(4_000, 45, 150, Narrow)]
    [InlineData(4_000, 116, 134, Narrow)]
    [InlineData(7_500, 106, 140, Narrow)]
    [InlineData(9_500, 100, 140, Wide)]
    public void Merge_RoadsOpeningOnOneSide_CoverTheirGroundAndNoMore(int apartMm, int east, int west, int mainMm)
    {
        var plan = Tees(apartMm, east, west, (mainMm, Narrow, Narrow));
        var pieces = Assert.Single(Merged(plan)).Pieces;

        Assert.NotNull(pieces);
        Assert.Null(WrongGround(plan, pieces));
    }

    // One road degree by degree, the other every few, on the same side and on opposite ones, up to where the nodes are no
    // longer fused.
    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(Narrow, Narrow, Narrow)]
    [InlineData(Narrow, Narrow, Wide)]
    [InlineData(Narrow, Wide, Narrow)]
    [InlineData(Narrow, Wide, Wide)]
    [InlineData(Wide, Narrow, Narrow)]
    [InlineData(Wide, Narrow, Wide)]
    [InlineData(Wide, Wide, Narrow)]
    [InlineData(Wide, Wide, Wide)]
    public void Merge_AnyTwoTees_CoverTheirGroundAndNoMore(int mainMm, int eastMm, int westMm) =>
        AssertTurns(east => (apart, west) => Tees(apart, east, west, (mainMm, eastMm, westMm)));

    // Roads that end loose before their corners do.
    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(2_000, 0)]
    [InlineData(0, 2_000)]
    [InlineData(2_000, 3_000)]
    public void Merge_TeesThatEndLoose_CoverTheirGroundAndNoMore(int eastLooseMm, int westLooseMm) =>
        AssertTurns(east => (apart, west) =>
            Tees(apart, east, west, (Narrow, Narrow, Narrow), looseMm: (eastLooseMm, westLooseMm)));

    // The main road bends at both nodes, to one side or the other.
    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(20, 0)]
    [InlineData(-20, 0)]
    [InlineData(20, 160)]
    [InlineData(-20, 200)]
    [InlineData(-40, 160)]
    [InlineData(-40, 220)]
    public void Merge_TeesOnAMainRoadThatBends_CoverTheirGroundAndNoMore(int mainEast, int mainWest) =>
        AssertTurns(east => (apart, west) =>
            Tees(apart, east, west, (Narrow, Narrow, Narrow), bends: (mainEast, mainWest == 0 ? 180 : mainWest)));

    private readonly record struct Arm(int Node, int Bearing, int WidthMm, int LengthMm);

    private readonly record struct Plan(int ApartMm, int BetweenMm, Arm[] Arms)
    {
        public override string ToString() => $"{ApartMm} mm × {BetweenMm}: "
            + string.Join(", ", Arms.Select(arm => $"{arm.Node}:{arm.Bearing}° {arm.WidthMm}×{arm.LengthMm}"));
    }

    private static Plan Tees(
        int apartMm,
        int east,
        int west,
        (int Main, int East, int West) widths,
        (int East, int West) looseMm = default,
        (int East, int West)? bends = null) => new(
            apartMm,
            widths.Main,
            [
                new(0, bends?.West ?? 180, widths.Main, LengthMm),
                new(0, west, widths.West, looseMm.West == 0 ? LengthMm : looseMm.West),
                new(1, bends?.East ?? 0, widths.Main, LengthMm),
                new(1, east, widths.East, looseMm.East == 0 ? LengthMm : looseMm.East),
            ]);

    private static void AssertTurns(Func<int, Func<int, int, Plan>> planOf)
    {
        const int Threads = 8;
        const int MostlyDrawn = 45_000;
        int[] easts = [.. Enumerable.Range(0, 21).SelectMany(i => new[] { 30 + (6 * i), -30 - (6 * i) })];
        var turns = easts.SelectMany(east => Enumerable.Range(4, (FarthestApartMm / 500) - 3).Select(half => (east, apart: half * 500)))
            .ToArray();
        var results = new (int Drawn, List<string> Failures)[turns.Length];

        // Nothing is shared, so the threads change nothing but the time.
        Parallel.For(0, turns.Length, new ParallelOptions { MaxDegreeOfParallelism = Threads }, i =>
            results[i] = Turn(west => planOf(turns[i].east)(turns[i].apart, west)));

        var drawn = results.Sum(result => result.Drawn);
        var failed = results.SelectMany(result => result.Failures).ToArray();
        Assert.True(failed.Length == 0, $"{failed.Length}, {drawn} drawn: {string.Join(" | ", failed.Take(8))}");
        Assert.True(drawn > MostlyDrawn, $"only {drawn} drawn");
    }

    // A road turned degree by degree: each plan covers its ground, and the area does not jump from one to the next.
    private static (int Drawn, List<string> Failures) Turn(Func<int, Plan> planOf)
    {
        const double MostSquareMetres = 0.15;
        var (drawn, failures) = (0, new List<string>());
        var areas = new List<double>();
        for (var west = 30; west <= 150; west++)
        {
            var plan = planOf(west);
            var junctions = Merged(plan);
            if (junctions.Length != 1 || junctions[0].Pieces is not { } pieces)
            {
                if (junctions.Length == 1 && HasRoom(plan))
                {
                    failures.Add($"{plan}: not drawn, {junctions[0].Cause}");
                }

                areas.Clear();
                continue;
            }

            drawn++;
            if (WrongGround(plan, pieces) is { } wrong)
            {
                failures.Add($"{plan}: {wrong} [{junctions[0].Cause}]");
            }

            areas.Add(AreaOf(pieces));
            if (Opens(plan) && JumpOf(areas) is var jump && jump > MostSquareMetres)
            {
                failures.Add($"{plan}: jumped {jump:F2} m² a degree before");
            }
        }

        return (drawn, failures);
    }

    // How much more the area changes between the two plans before the last than in the step before and in the one after.
    private static double JumpOf(List<double> areas)
    {
        if (areas.Count < 4)
        {
            return 0;
        }

        var (before, step, after) = (areas[^3] - areas[^4], areas[^2] - areas[^3], areas[^1] - areas[^2]);

        return Math.Max(step - Math.Max(before, after), Math.Min(before, after) - step);
    }

    // Whether the two roads do not run over each other: there the ground they share changes fast.
    private static bool Opens(Plan plan) => plan.Arms[3].Bearing < 0 || plan.Arms[1].Bearing >= plan.Arms[3].Bearing;

    // On the same side of a straight road, opening, and far enough apart for both widths.
    private static bool HasRoom(Plan plan)
    {
        double Sine(int degrees) => Math.Sin(degrees * Math.PI / 180);
        var (west, east) = (plan.Arms[1], plan.Arms[3]);

        return plan.Arms[0].Bearing == 180 && plan.Arms[2].Bearing == 0
            && east.Bearing > 0 && Opens(plan)
            && plan.ApartMm * Math.Min(Sine(east.Bearing), Sine(west.Bearing)) > (east.WidthMm + west.WidthMm) / 2.0;
    }

    // The first node to the west and the second that far east of it.
    private static CompoundJunction[] Merged(Plan plan)
    {
        var second = new Mm2(Node.X + plan.ApartMm, Node.Z);
        JunctionBranch Of(Arm arm, int i)
        {
            var end = At(arm.Bearing, arm.LengthMm);

            return new(100 + i, new(end.X + (arm.Node * plan.ApartMm), end.Z), arm.WidthMm) { EndsLoose = arm.LengthMm < LengthMm };
        }

        return CompoundJunction.Merge(
            [
                new(10, Node, [new(2, second, plan.BetweenMm), Of(plan.Arms[0], 0), Of(plan.Arms[1], 1)]),
                new(11, second, [new(2, Node, plan.BetweenMm), Of(plan.Arms[2], 2), Of(plan.Arms[3], 3)]),
            ],
            Shape,
            CompoundJunctionTests.Limits());
    }

    // The first place of a road that is left out, or of the outline with neither a road nor a corner under it.
    private static string? WrongGround(Plan plan, JunctionPieces pieces)
    {
        Band[] bands =
        [
            Band.From(0, 0, plan.ApartMm, plan.BetweenMm),
            .. plan.Arms.Select(arm => Band.From(arm.Node * plan.ApartMm, arm.Bearing, arm.LengthMm, arm.WidthMm)),
        ];
        foreach (var band in bands)
        {
            var (x, y) = band.Middle;
            if (!JunctionOverlap.Contains(pieces.Vertices, pieces.Outline, new(Node.X + (int)x, Node.Z - (int)y)))
            {
                return $"left out the road at ({x:F0}, {y:F0})";
            }
        }

        for (var i = 0; i < pieces.Outline.Length; i++)
        {
            var from = pieces.Vertices[pieces.Outline[i]];
            var to = pieces.Vertices[pieces.Outline[(i + 1) % pieces.Outline.Length]];

            // The middle of every road is in, so what is left out of one has the outline running inside it.
            if (Array.Exists(bands, band => band.IsEnteredBy(from.X - Node.X, Node.Z - from.Z, to.X - from.X, from.Z - to.Z)))
            {
                return $"left out by the edge from ({from.X - Node.X}, {Node.Z - from.Z}) to ({to.X - Node.X}, {Node.Z - to.Z})";
            }

            foreach (var part in new[] { 0, 0.5 })
            {
                var x = from.X + (part * (to.X - from.X)) - Node.X;
                var y = Node.Z - from.Z - (part * (to.Z - from.Z));
                if (!Array.Exists(bands, band => band.Has(x, y)) && !IsRoundANode(plan, x, y) && !IsInACorner(bands, x, y))
                {
                    return $"to spare ({x:F0}, {y:F0})";
                }
            }
        }

        return null;
    }

    // Outside the bend of two roads the platform goes round their node.
    private static bool IsRoundANode(Plan plan, double x, double y) => Array.Exists(
        plan.Arms, arm => Math.Sqrt(Math.Pow(x - (arm.Node * plan.ApartMm), 2) + (y * y)) <= (arm.WidthMm / 2) + Band.MarginMm);

    // A corner fills the angle between two roads: a line no longer than its two tangents goes through the place from a road
    // on one side to a road on the other.
    private static bool IsInACorner(Band[] bands, double x, double y)
    {
        const int StepDegrees = 3;
        var longest = 2 * (Shape.MaxTangentMm + Band.MarginMm);
        for (var degrees = 0; degrees < 180; degrees += StepDegrees)
        {
            var (dx, dy) = (Math.Cos(degrees * Math.PI / 180), Math.Sin(degrees * Math.PI / 180));
            if (bands.Min(band => band.DistanceTo(x, y, dx, dy)) + bands.Min(band => band.DistanceTo(x, y, -dx, -dy)) <= longest)
            {
                return true;
            }
        }

        return false;
    }

    private static double AreaOf(JunctionPieces pieces)
    {
        double twice = 0;
        var first = pieces.Vertices[pieces.Outline[0]];
        for (var i = 1; i < pieces.Outline.Length - 1; i++)
        {
            twice -= Predicates.Cross(first, pieces.Vertices[pieces.Outline[i]], pieces.Vertices[pieces.Outline[i + 1]]);
        }

        return twice / 2e6;
    }

    // The ground of one road, in millimetres east and north of the first node.
    private readonly record struct Band(double X, double AlongX, double AlongY, int LengthMm, int HalfMm)
    {
        // What rounding to the grid may leave along an edge.
        public const int MarginMm = 5;

        public static Band From(int x, int bearing, int lengthMm, int widthMm) => new(
            x, Math.Cos(bearing * Math.PI / 180), Math.Sin(bearing * Math.PI / 180), lengthMm, widthMm / 2);

        public bool Has(double x, double y)
        {
            var (along, left) = Local(x - X, y);

            return along >= -MarginMm && along <= LengthMm + MarginMm && Math.Abs(left) <= HalfMm + MarginMm;
        }

        public (double X, double Y) Middle => (X + (LengthMm * AlongX / 2), LengthMm * AlongY / 2);

        // Whether the edge passes farther inside the road than rounding puts it.
        public bool IsEnteredBy(double x, double y, double runX, double runY)
        {
            var (along, left) = Local(x - X, y);
            var (runAlong, runLeft) = Local(runX, runY);
            var (enter, leave) = (0.0, 1.0);
            Narrow(ref enter, ref leave, along, runAlong, MarginMm, LengthMm - MarginMm);
            Narrow(ref enter, ref leave, left, runLeft, MarginMm - HalfMm, HalfMm - MarginMm);

            return enter < leave;
        }

        // How far that way the road is, from outside it; infinite when the way misses it.
        public double DistanceTo(double x, double y, double wayX, double wayY)
        {
            var (along, left) = Local(x - X, y);
            var (wayAlong, wayLeft) = Local(wayX, wayY);
            var (enter, leave) = (0.0, double.PositiveInfinity);
            Narrow(ref enter, ref leave, along, wayAlong, 0, LengthMm);
            Narrow(ref enter, ref leave, left, wayLeft, -HalfMm, HalfMm);

            return enter <= leave ? enter : double.PositiveInfinity;
        }

        private static void Narrow(ref double enter, ref double leave, double at, double way, double low, double high)
        {
            var (first, second) = ((low - at) / way, (high - at) / way);
            (enter, leave) = (Math.Max(enter, Math.Min(first, second)), Math.Min(leave, Math.Max(first, second)));
        }

        private (double Along, double Left) Local(double x, double y) =>
            ((x * AlongX) + (y * AlongY), (y * AlongX) - (x * AlongY));
    }
}
