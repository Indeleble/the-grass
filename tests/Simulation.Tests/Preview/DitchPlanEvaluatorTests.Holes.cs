using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Preview;

/// <summary>Story obras-hidraulicas 041, criterion 7: which cells of a bed or a trench are a hole, whatever its size,
/// what was filled back, what was dug around it and where it comes out.</summary>
public sealed partial class DitchPlanEvaluatorTests
{
    private const int CellMm = 2_000;

    // The hollows of these tests start at this column, and the straight trace crosses them by the middle.
    private const int FirstColumn = 2;
    private const int TraceRow = 5;

    private static readonly int[] Fills = [0, HoleDepth / 2, HoleDepth];
    private static readonly bool[] NoAndYes = [false, true];

    // Finding 9: five cells wide and four long, with a way out by the end.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Evaluate_AcrossAHollowFilledHalfwayAndWiderThanLong_GivesTwoDitches(bool isTrench) =>
        AssertCrossedAsAHole(new Hollow(isTrench, 5, 4, HoleDepth / 2, HasWayOut: true, IsDugAround: false).World());

    // Finding 10: the ground around was dug down to its bottom.
    [Theory]
    [InlineData(true, 1)]
    [InlineData(true, 3)]
    [InlineData(false, 1)]
    [InlineData(false, 3)]
    public void Evaluate_AlongAHollowWithTheGroundDugAround_IsBuiltWhole(bool isTrench, int width)
    {
        var hollow = new Hollow(isTrench, width, 7, Filled: 0, HasWayOut: false, IsDugAround: true);

        AssertBuiltWhole(hollow.World(), hollow.Along());
    }

    // Every size up to seven cells, open, filled halfway or filled back; closed or with a way out; and with the ground
    // around as it was or dug down to the bottom. Across it, into it and along it.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Evaluate_AnyHollow_IsAHoleWhileItIsLowerThanItsBanks(bool isTrench)
    {
        var hollows =
            from width in Enumerable.Range(1, 6)
            from length in Enumerable.Range(1, 7)
            from filled in Fills
            from hasWayOut in NoAndYes
            from isDugAround in NoAndYes
            select new Hollow(isTrench, width, length, filled, hasWayOut, isDugAround);

        var faults = hollows.SelectMany(FaultsOf).ToList();

        Assert.True(faults.Count == 0, $"{faults.Count}: {string.Join('\n', faults.Take(10))}");
    }

    // A trench at any angle, filled halfway or not, with a way out by its end: the ragged cells there are no way
    // through its sides.
    [Theory]
    [InlineData(0)]
    [InlineData(HoleDepth / 2)]
    public void Evaluate_AcrossATrenchAtAnyAngleWithAWayOut_GivesTwoDitches(int filled) =>
        AssertAskew(9, (random, trench) =>
        {
            var place = random.Next(1_000, trench.Length);
            var stroke = Line(trench.At(place, -12_000), trench.At(place, 12_000));
            var chain = CellsOf(stroke, FacesOf(stroke));
            if (chain.Exists(trench.IsOut) || !chain.Exists(trench.Cells.Contains))
            {
                return null;
            }

            // More than two where the trace leaves the ragged side and comes back.
            var plan = trench.World(filled, isDugAround: false).EvaluatePlan(Trace(stroke));

            return plan.Traces.Length >= 2 && plan.Command is not null
                ? string.Empty
                : $"{plan.Traces.Length} by {place} of {trench}";
        });

    // Inside it from end to end: in the hole while it is lower than its banks, and on land when it is not.
    [Theory]
    [InlineData(0, false, true)]
    [InlineData(HoleDepth / 2, false, true)]
    [InlineData(HoleDepth, false, false)]
    [InlineData(0, true, false)]
    public void Evaluate_AlongATrenchAtAnyAngle_IsDiscardedOnlyInAHole(int filled, bool isDugAround, bool isHole) =>
        AssertAskew(10, (_, trench) =>
        {
            var stroke = Line(trench.At(500, 0), trench.At(trench.Length - 500, 0));
            if (!CellsOf(stroke, FacesOf(stroke)).TrueForAll(trench.Cells.Contains))
            {
                return null;
            }

            var world = trench.World(filled, isDugAround);

            return (isHole ? WhyNotParted(world, stroke) : WhyNotWhole(world, stroke)) is { } fault
                ? $"{fault}, {trench}"
                : string.Empty;
        });

    // One bank as it was and the other dug down to the bottom of the trench: a step of the ground, as where a trace
    // crosses a trench with a bank that is no higher.
    [Fact]
    public void Evaluate_AlongATrenchDugOutByOneSide_IsBuiltWhole()
    {
        bool IsDug(CellIndex cell) => Shape.CellAt(cell).Z > TraceRow;
        bool IsTrench(CellIndex cell) => Shape.CellAt(cell).Z == TraceRow;
        var world = new World(height: cell => IsDug(cell) || IsTrench(cell) ? Ground - HoleDepth : Ground);
        Dig(world, 1, EastWest(), AllCells().Where(IsTrench));
        world.Excavations.Add(new(2, [], [.. AllCells().Where(IsDug)]));

        AssertBuiltWhole(world, Straight());
    }

    // The level area is dug at the end of a trench that another one meets: where they meet there is a way down to it,
    // but only along the trench.
    [Theory]
    [InlineData(0)]
    [InlineData(HoleDepth / 2)]
    public void Evaluate_AcrossTwoTrenchesThatMeet_GivesTwoDitches(int filled)
    {
        CellIndex[] southwards = [.. Enumerable.Range(2, 7).Select(z => Cell(4, z))];
        CellIndex[] eastwards = [.. Enumerable.Range(4, 4).Select(x => Cell(x, TraceRow))];
        CellIndex[] pit = [.. AllCells().Where(cell => Shape.CellAt(cell).Z >= 9)];
        HashSet<CellIndex> dug = [.. southwards, .. eastwards, .. pit];
        var bottom = new Elevation(Ground - HoleDepth);
        var world = new World(height: cell => dug.Contains(cell) ? bottom.Units : Ground);
        Dig(world, 1, new([new(9_000, 5_000), new(9_000, 17_000)], CellMm, bottom), southwards);
        Dig(world, 2, new([new(9_000, 11_000), new(15_000, 11_000)], CellMm, bottom), eastwards);
        world.Excavations.Add(new(3, [], [.. pit]));
        FillBack(world, 4, filled, southwards.Union(eastwards));

        // Across the first trench where they meet and along the second.
        var plan = world.EvaluatePlan(Trace(Line(new(3_000, 11_000), new(19_000, 11_000))));

        Assert.Equal([(false, true), (true, false)], plan.Traces.Select(MouthsOf));
    }

    // A trench along a hillside, filled back to the ground it had: one bank is higher and the other lower, as it was
    // before, and the ground also rises a little beyond both its ends.
    [Fact]
    public void Evaluate_AlongATrenchFilledBackOnAHillside_IsBuiltWhole()
    {
        int HeightOf(CellIndex cell) => Shape.CellAt(cell) is var at
            ? Ground + ((at.Z - TraceRow) * 500) + (Math.Abs(at.X - 4) * 20)
            : Ground;
        CellIndex[] cells = [.. AllCells().Where(cell => Shape.CellAt(cell) is { Z: TraceRow, X: < 12 })];
        var world = new World(height: cell => HeightOf(cell) - (cells.Contains(cell) ? HoleDepth : 0));
        Dig(world, 1, EastWest(), cells);
        FillBack(world, 2, HoleDepth, cells);

        AssertBuiltWhole(world, Straight());
    }

    // A river with a pit dug beside it, lower than its bed, still gives water: the ditch ends in it with a mouth.
    [Fact]
    public void Evaluate_IntoARiverWithAPitDugBeyondIt_StopsAtTheShoreWithAMouth()
    {
        var world = new World(height: cell => (cell.Value % Side) switch
        {
            < 6 => Ground,
            < 9 => Ground - HoleDepth,
            _ => Ground - (2 * HoleDepth),
        });
        world.Water.UnionWith(AllCells().Where(cell => cell.Value % Side is >= 6 and < 9));
        world.Excavations.Add(new(1, [], [.. AllCells().Where(cell => cell.Value % Side >= 9)]));

        Assert.Equal((false, true), MouthsOf(Assert.Single(world.Evaluate(Trace(Straight())))));
    }

    // What is wrong of each trench; empty if nothing is, and null if it is no case.
    private static void AssertAskew(int seed, Func<Random, Askew, string?> faultOf)
    {
        const int Trenches = 400;
        var random = new Random(seed);
        var told = Enumerable.Range(0, Trenches).Select(_ => faultOf(random, new Askew(
            random.NextDouble() * 2 * Math.PI, random.Next(4_000, 16_000), random.Next(2_000, 10_000))))
            .OfType<string>().ToList();

        var faults = told.Where(fault => fault.Length > 0).ToList();
        Assert.True(told.Count > Trenches / 2, $"Only {told.Count} cases.");
        Assert.True(faults.Count == 0, $"{faults.Count} of {told.Count}: {string.Join('\n', faults.Take(10))}");
    }

    private static IEnumerable<CellIndex> AllCells() =>
        Enumerable.Range(0, Shape.CellCount).Select(cell => new CellIndex(cell));

    private static ExcavationShape EastWest() => new(
        [new(1_000, 11_000), new(63_000, 11_000)], CellMm, new Elevation(Ground - HoleDepth));

    private static void Dig(World world, long order, ExcavationShape shape, IEnumerable<CellIndex> cells) =>
        world.Excavations.Add(new(order, [shape], [.. cells.OrderBy(cell => cell.Value)]));

    private static void FillBack(World world, long order, int thickness, IEnumerable<CellIndex> cells)
    {
        if (thickness == 0)
        {
            return;
        }

        CellIndex[] filled = [.. cells.OrderBy(cell => cell.Value)];
        world.Fill(thickness, filled);
        world.Excavations.Add(new(order, [], []) { Filled = [.. filled] });
    }

    private static void AssertBuiltWhole(World world, Stroke stroke) => Assert.Null(WhyNotWhole(world, stroke));

    private static string? WhyNotWhole(World world, Stroke stroke)
    {
        var plan = world.EvaluatePlan(Trace(stroke));

        return plan.Traces is [{ Order: { } order }] && order.Faces.SequenceEqual(FacesOf(stroke))
            && !order.Profile.OpensAtStart && !order.Profile.OpensAtEnd && world.Send(plan.Command!.Value).Applied
            ? null
            : $"{plan.Traces.Length} ditches and not the whole trace";
    }

    private static string? WhyNotParted(World world, Stroke stroke, params (bool, bool)[] mouths)
    {
        var plan = world.EvaluatePlan(Trace(stroke));

        return plan.Traces.All(trace => trace.Order is not null) && plan.Traces.Select(MouthsOf).SequenceEqual(mouths)
            && (mouths.Length == 0 || world.Send(plan.Command!.Value).Applied)
            ? null
            : $"{plan.Traces.Length} ditches and not {mouths.Length}, or other mouths";
    }

    private static IEnumerable<string> FaultsOf(Hollow hollow)
    {
        var isHole = hollow.IsLowerThanItsBanks;
        var results = new List<(string Way, string? Fault)>
        {
            ("across", isHole
                ? WhyNotParted(hollow.World(), Straight(), (false, true), (true, false))
                : WhyNotWhole(hollow.World(), Straight())),
            ("into", isHole
                ? WhyNotParted(hollow.World(), hollow.Into(), (false, true))
                : WhyNotWhole(hollow.World(), hollow.Into())),
        };
        if (hollow.Length > 1)
        {
            results.Add(("along", isHole
                ? WhyNotParted(hollow.World(), hollow.Along())
                : WhyNotWhole(hollow.World(), hollow.Along())));
        }

        return results.Where(each => each.Fault is not null).Select(each => $"{hollow}, {each.Way}: {each.Fault}");
    }

    // A metre deep, from north to south, with its middle in the row of the straight trace. Its way out is the end to the
    // south, where the ground is lower than all.
    private sealed record Hollow(bool IsTrench, int Width, int Length, int Filled, bool HasWayOut, bool IsDugAround)
    {
        private int FirstRow => TraceRow - ((Length - 1) / 2);

        private int EndRow => FirstRow + Length;

        private int MiddleX => ((FirstColumn + (Width / 2)) * CellMm) + 1_000;

        public bool IsLowerThanItsBanks => !IsDugAround && Filled < HoleDepth;

        public Stroke Into() => Line(new(1_000, 11_000), new(((FirstColumn + Width) * CellMm) - 1_000, 11_000));

        // Inside it from end to end.
        public Stroke Along() => Line(
            new(MiddleX, (FirstRow * CellMm) + 1_000), new(MiddleX, (EndRow * CellMm) - 1_000));

        public World World()
        {
            CellIndex[] cells = [.. AllCells().Where(cell => Holds(Shape.CellAt(cell)))];
            bool IsOut(CellIndex cell) => HasWayOut && Shape.CellAt(cell).Z >= EndRow;
            var world = new World(height: cell => IsOut(cell) ? Ground - (2 * HoleDepth)
                : IsDugAround || Holds(Shape.CellAt(cell)) ? Ground - HoleDepth : Ground);
            if (IsTrench)
            {
                var middle = ((2 * FirstColumn) + Width) * CellMm / 2;
                Dig(world, 1, new(
                    [new(middle, (FirstRow * CellMm) + 1), new(middle, (EndRow * CellMm) - 1)], Width * CellMm,
                    new Elevation(Ground - HoleDepth)), cells);
            }
            else
            {
                world.Water.UnionWith(cells);
            }

            if (IsDugAround)
            {
                world.Excavations.Add(new(2, [], [.. AllCells().Where(cell => !Holds(Shape.CellAt(cell)) && !IsOut(cell))]));
            }

            FillBack(world, 3, Filled, cells);

            return world;
        }

        private bool Holds(GridCell cell) =>
            cell.X >= FirstColumn && cell.X < FirstColumn + Width && cell.Z >= FirstRow && cell.Z < EndRow;
    }

    // A trench a metre deep from the middle of the map. The ground past its end is lower than all.
    private sealed class Askew
    {
        private const int Middle = Side * CellMm / 2;

        private readonly double _angle;
        private readonly int _width;

        public Askew(double angle, int length, int width)
        {
            (_angle, Length, _width) = (angle, length, width);
            Cells = [.. StrokeBand.Cells(Axis, width, Shape).Where(cell => !IsOut(cell))];
        }

        public int Length { get; }

        public HashSet<CellIndex> Cells { get; }

        private Mm2[] Axis => [At(0, 0), At(Length, 0)];

        public Mm2 At(double along, double aside) => new(
            (int)(Middle + (Math.Cos(_angle) * along) - (Math.Sin(_angle) * aside)),
            (int)(Middle + (Math.Sin(_angle) * along) + (Math.Cos(_angle) * aside)));

        public bool IsOut(CellIndex cell)
        {
            var at = Shape.CellAt(cell);
            var (x, z) = ((at.X * CellMm) + 1_000 - Middle, (at.Z * CellMm) + 1_000 - Middle);

            return (x * Math.Cos(_angle)) + (z * Math.Sin(_angle)) > Length;
        }

        public World World(int filled, bool isDugAround)
        {
            var world = new World(height: cell => IsOut(cell) ? Ground - (2 * HoleDepth)
                : isDugAround || Cells.Contains(cell) ? Ground - HoleDepth : Ground);
            Dig(world, 1, new([.. Axis], _width, new Elevation(Ground - HoleDepth)), Cells);
            if (isDugAround)
            {
                world.Excavations.Add(new(2, [], [.. AllCells().Where(cell => !Cells.Contains(cell) && !IsOut(cell))]));
            }

            FillBack(world, 3, filled, Cells);

            return world;
        }

        public override string ToString() => $"{Length} long, {_width} wide, at {_angle:F2}";
    }
}
