using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Preview;

/// <summary>Story obras-hidraulicas 041, criterion 7: a cell of a bed or a trench is a hole until it is filled,
/// whatever its size, its height and the ground around it.</summary>
public sealed partial class DitchPlanEvaluatorTests
{
    private const int CellMm = 2_000;

    // The hollows of these tests start at this column, and the straight trace crosses them by the middle.
    private const int FirstColumn = 2;
    private const int TraceRow = 5;

    private static readonly int[] Fills = [0, HoleDepth / 2, HoleDepth];
    private static readonly bool[] NoAndYes = [false, true];

    /// <summary>The ground around a hollow. What is dug before the first trench is not published.</summary>
    public enum Around
    {
        AsItWas,
        DugDownToTheBottom,
        DugAndNotPublished,
    }

    // Finding 11: what a trace does along a hollow does not depend on who dug the ground beside it.
    [Theory]
    [InlineData(true, Around.DugDownToTheBottom)]
    [InlineData(true, Around.DugAndNotPublished)]
    [InlineData(false, Around.DugDownToTheBottom)]
    [InlineData(false, Around.DugAndNotPublished)]
    public void Evaluate_AHollowWithTheGroundDugAround_IsStillAHole(bool isTrench, Around around) =>
        Assert.Empty(FaultsOf(new Hollow(isTrench, Width: 1, Length: 7, Filled: 0, HasWayOut: false, around)));

    // Every size up to seven cells, open, filled halfway or filled back; closed or with a way out; and with the ground
    // around as it was or dug down to the bottom. Across it, into it and along it.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Evaluate_AnyHollow_IsAHoleUntilItIsFilled(bool isTrench)
    {
        var hollows =
            from width in Enumerable.Range(1, 6)
            from length in Enumerable.Range(1, 7)
            from filled in Fills
            from hasWayOut in NoAndYes
            from around in Enum.GetValues<Around>()
            select new Hollow(isTrench, width, length, filled, hasWayOut, around);

        var faults = hollows.SelectMany(FaultsOf).ToList();

        Assert.True(faults.Count == 0, $"{faults.Count}: {string.Join('\n', faults.Take(10))}");
    }

    // Finding 12: the bed bends away to the east at both ends of the trace. It was filled to 20 cm under its bank to
    // the west, and its bank to the east is 20 cm lower than the fill.
    [Fact]
    public void Evaluate_AlongABendOfTheBedFilledOverOneBank_IsBuiltWhole()
    {
        const int Step = 2_000;
        int FirstOf(GridCell cell) => cell.Z is >= 2 and <= 8 ? 4 : 7;
        bool IsBed(GridCell cell) => cell.X >= FirstOf(cell) && cell.X < FirstOf(cell) + 3;
        var world = new World(height: index => Shape.CellAt(index) is var cell && IsBed(cell) ? Ground - HoleDepth
            : cell.X < FirstOf(cell) ? Ground : Ground - (2 * Step));
        world.Water.UnionWith(AllCells().Where(cell => IsBed(Shape.CellAt(cell))));
        world.Fill(HoleDepth - Step, [.. world.Water]);

        Assert.Null(WhyNotWhole(world, Line(new(11_000, 5_000), new(11_000, 17_000))));
    }

    // Its bank down the hill is lower than its bottom: the ditch is parted there too, but there is no mouth where the
    // ground does not go down into the hole.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Evaluate_AcrossAHollowOnAHillside_OpensOnlyByTheBankAboveIt(bool isTrench)
    {
        var world = new World(height: cell => (cell.Value % Side) switch
        {
            < 4 => Ground,
            4 => Ground - (HoleDepth / 2),
            _ => Ground - HoleDepth,
        });
        var cells = AllCells().Where(cell => cell.Value % Side == 4);
        if (isTrench)
        {
            Dig(world, 1, new([new(9_000, 1_000), new(9_000, 63_000)], CellMm, new(Ground - (HoleDepth / 2))), cells);
        }
        else
        {
            world.Water.UnionWith(cells);
        }

        Assert.Null(WhyNotParted(world, Straight(), (false, true), (false, false)));
    }

    private static IEnumerable<CellIndex> AllCells() =>
        Enumerable.Range(0, Shape.CellCount).Select(cell => new CellIndex(cell));

    private static void Dig(World world, long order, ExcavationShape shape, IEnumerable<CellIndex> cells) =>
        world.Excavations.Add(new(order, [shape], [.. cells]));

    private static string? WhyNotWhole(World world, Stroke stroke)
    {
        var plan = world.EvaluatePlan(Trace(stroke));

        // Either way along the stroke: the ground says where the ditch starts.
        return plan.Traces is [{ Order: { } order }]
            && (order.Faces.SequenceEqual(FacesOf(stroke)) || order.Faces.Reverse().SequenceEqual(FacesOf(stroke)))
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
        // Where the ground was dug down to its bottom there is no step for a mouth.
        var (isHole, isLower) = (hollow.Filled == 0, hollow.Around == Around.AsItWas);
        var results = new List<(string Way, string? Fault)>
        {
            ("across", isHole
                ? WhyNotParted(hollow.World(), Straight(), (false, isLower), (isLower, false))
                : WhyNotWhole(hollow.World(), Straight())),
            ("into", isHole
                ? WhyNotParted(hollow.World(), hollow.Into(), (false, isLower))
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
    private sealed record Hollow(bool IsTrench, int Width, int Length, int Filled, bool HasWayOut, Around Around)
    {
        private int FirstRow => TraceRow - ((Length - 1) / 2);

        private int EndRow => FirstRow + Length;

        private int MiddleX => ((FirstColumn + (Width / 2)) * CellMm) + 1_000;

        public Stroke Into() => Line(new(1_000, 11_000), new(((FirstColumn + Width) * CellMm) - 1_000, 11_000));

        // Inside it from end to end.
        public Stroke Along() => Line(
            new(MiddleX, (FirstRow * CellMm) + 1_000), new(MiddleX, (EndRow * CellMm) - 1_000));

        public World World()
        {
            CellIndex[] cells = [.. AllCells().Where(cell => Holds(Shape.CellAt(cell)))];
            bool IsOut(CellIndex cell) => HasWayOut && Shape.CellAt(cell).Z >= EndRow;
            var world = new World(height: cell => IsOut(cell) ? Ground - (2 * HoleDepth)
                : Around != Around.AsItWas || Holds(Shape.CellAt(cell)) ? Ground - HoleDepth : Ground);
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

            if (Around == Around.DugDownToTheBottom)
            {
                world.Excavations.Add(new(2, [], [.. AllCells().Where(cell => !Holds(Shape.CellAt(cell)) && !IsOut(cell))]));
            }

            if (Filled > 0)
            {
                world.Fill(Filled, cells);
                world.Excavations.Add(new(3, [], []) { Filled = [.. cells] });
            }

            return world;
        }

        private bool Holds(GridCell cell) =>
            cell.X >= FirstColumn && cell.X < FirstColumn + Width && cell.Z >= FirstRow && cell.Z < EndRow;
    }
}
