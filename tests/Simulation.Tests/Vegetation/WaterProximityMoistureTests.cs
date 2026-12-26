using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Tests.Water;
using TheGrass.Simulation.Vegetation;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Vegetation;

/// <summary>The moisture the grass takes from the water near it, until there is infiltration (vegetacion 040, F1).</summary>
[Collection(ThreadPoolAlone.Name)]
public sealed class WaterProximityMoistureTests(ITestOutputHelper output)
{
    private const int Side = 32;
    private const double Dry = 10;
    private const double Tolerance = 1e-9;

    // From the acceptance criteria of the story.
    private const int BigSide = 2048;
    private const int BudgetThreads = 8;
    private const double BudgetMs = 5;
    private const long BudgetBytes = 8_000_000;
    private const int Rounds = 30;
    private const int WarmUpPasses = 4;
    private static readonly TimeSpan PromotionPause = TimeSpan.FromMilliseconds(250);

    private static readonly int Metre = (int)CpuWaterSolver.UnitsPerElevationUnit * Elevation.UnitsPerMetre;

    private static readonly ProvisionalMoistureParameters Approved =
        new() { NearWaterPct = 60, FullDistanceM = 4, ReachM = 12, DryGroundPct = 10 };

    private static readonly GridShape Square = new(Side, Side, 16);

    private static readonly GridCell Middle = new(16, 16);

    // Cells of 2 m, from centre to centre.
    [Theory]
    [InlineData(0, 60)]
    [InlineData(1, 60)]
    [InlineData(2, 60)]
    [InlineData(3, 47.5)]
    [InlineData(4, 35)]
    [InlineData(5, 22.5)]
    [InlineData(6, 10)]
    [InlineData(7, 10)]
    [InlineData(15, 10)]
    public void PercentAt_FromASingleWaterCell_FallsInAStraightLine(int cellsAway, double expected)
    {
        var moisture = Evaluated(Square, Middle);

        Assert.All(
            new[] { (cellsAway, 0), (-cellsAway, 0), (0, cellsAway), (0, -cellsAway) },
            step => Assert.Equal(
                expected, At(moisture, Square, Middle.X + step.Item1, Middle.Z + step.Item2), Tolerance));
    }

    [Fact]
    public void PercentAt_OnTheDiagonal_TakesTheStraightDistance()
    {
        var moisture = Evaluated(Square, Middle);

        Assert.All(
            new[] { (2, 2), (2, -2), (-2, 2), (-2, -2) },
            step => Assert.Equal(
                49.64, At(moisture, Square, Middle.X + step.Item1, Middle.Z + step.Item2), 0.01));
    }

    [Fact]
    public void PercentAt_BetweenTwoWaters_FollowsTheNearest()
    {
        var moisture = Evaluated(Square, new GridCell(10, 10), new GridCell(19, 10));

        Assert.Equal(35, At(moisture, Square, 14, 10), Tolerance);
        Assert.Equal(35, At(moisture, Square, 15, 10), Tolerance);
        Assert.Equal(47.5, At(moisture, Square, 16, 10), Tolerance);
    }

    // Rule 14 of hydrology: a cell flooded beside the channel has water too. The nearest wet cell is out of reach.
    [Fact]
    public void PercentAt_NearAFloodedCell_CountsItAsWater()
    {
        var shape = new GridShape(16, 16, 16);
        var states = States(shape);
        var channel = Enumerable.Range(0, 16).Select(x => new CellIndex(x)).ToArray();
        var banks = new BankElevation(
            shape,
            [.. channel.Select(cell => new ChannelBankPoint(new Mm2((cell.Value * 2000) + 1000, 1000), new Elevation(0)))],
            60);
        var limits = new HydrologyFloodParameters
        {
            MarginM = 0.2,
            HysteresisM = 0.05,
            BankToleranceM = 60,
            PeakInflowFactor = new Ratio(1, 1),
            PeakDays = 1,
            MudStripDays = 10,
        };
        var flood = new FloodStates(banks, channel, _ => new Elevation(0), limits);
        var wet = channel.Select(cell => shape.CellAt(cell))
            .Concat(Enumerable.Range(1, 9).Select(z => new GridCell(2, z)));
        states.Evaluate(Sheet(shape, wet), new DampGround(), flood);
        var moisture = new WaterProximityMoisture(shape, Approved);

        Evaluate(moisture, states);

        Assert.Equal(CellWaterState.Flooded, states.At(shape.IndexOf(new GridCell(2, 9))));
        Assert.Equal(35, At(moisture, shape, 2, 13), Tolerance);
    }

    [Fact]
    public void PercentAt_WithoutWater_IsThatOfDryGroundEverywhere()
    {
        var moisture = Evaluated(Square);

        Assert.All(Cells(Square), cell => Assert.Equal(Dry, moisture.PercentAt(cell)));
    }

    [Fact]
    public void PercentAt_BeforeTheFirstEvaluation_IsThatOfDryGround()
    {
        var moisture = new WaterProximityMoisture(Square, Approved);

        Assert.All(Cells(Square), cell => Assert.Equal(Dry, moisture.PercentAt(cell)));
    }

    // Every cell against the plain search of the nearest water, on maps longer than wide, wider than long, and narrower
    // than the reach, with water on the edges and in the corners.
    [Theory]
    [InlineData(160, 48, 16, 40)]
    [InlineData(48, 160, 16, 40)]
    [InlineData(208, 208, 16, 300)]
    [InlineData(4, 200, 4, 5)]
    [InlineData(200, 4, 4, 5)]
    [InlineData(1, 1, 1, 1)]
    public void PercentAt_OnAnyMap_IsThatOfTheNearestWater(int width, int height, int chunk, int waters)
    {
        var shape = new GridShape(width, height, chunk);
        var random = new Random(40);
        GridCell[] water =
        [
            new(0, 0), new(width - 1, height - 1),
            .. Enumerable.Range(0, waters).Select(_ => new GridCell(random.Next(width), random.Next(height))),
        ];

        var moisture = Evaluated(shape, water);

        Assert.All(
            Cells(shape),
            cell => Assert.Equal(Expected(shape.CellAt(cell), water, Approved), moisture.PercentAt(cell), Tolerance));
    }

    // The values are of data/: the shortest and the longest reach the schema lets through.
    [Theory]
    [InlineData(0, 0.5)]
    [InlineData(0, 3)]
    [InlineData(5, 30)]
    public void PercentAt_WithOtherDistances_FollowsThem(double fullDistanceM, double reachM)
    {
        var parameters = Approved with { FullDistanceM = fullDistanceM, ReachM = reachM };
        var moisture = new WaterProximityMoisture(Square, parameters);

        Evaluate(moisture, States(Square, Middle));

        Assert.All(
            Cells(Square),
            cell => Assert.Equal(
                Expected(Square.CellAt(cell), [Middle], parameters), moisture.PercentAt(cell), Tolerance));
    }

    [Fact]
    public void Constructor_ReachBeyondWhatALayerCellHolds_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new WaterProximityMoisture(Square, Approved with { ReachM = 32 }));

    [Fact]
    public void Evaluate_WaterThatMoves_CountsWhereItIsNow()
    {
        var states = States(Square, new GridCell(4, 4));
        var moisture = new WaterProximityMoisture(Square, Approved);
        Evaluate(moisture, states);

        states.Evaluate(Sheet(Square, [new GridCell(27, 27)]), new DampGround());
        Evaluate(moisture, states);

        Assert.Equal(Dry, At(moisture, Square, 4, 4));
        Assert.Equal(60, At(moisture, Square, 27, 27));
    }

    [Fact]
    public void Evaluate_SameWater_GivesTheSameWithOneAndWithManyThreads()
    {
        var shape = new GridShape(256, 320, 16);
        var random = new Random(41);
        var states = States(
            shape, [.. Enumerable.Range(0, 500).Select(_ => new GridCell(random.Next(256), random.Next(320)))]);
        var moisture = new WaterProximityMoisture(shape, Approved);
        Evaluate(moisture, states);
        var once = All(moisture, shape);
        Assert.Contains(60, once);

        Evaluate(moisture, states);
        Assert.Equal(once, All(moisture, shape));

        Evaluate(moisture, states, threads: 8);
        Assert.Equal(once, All(moisture, shape));
    }

    // A budget of time: only an optimised build is held to it. The scattered map is no valley of the game, so it is
    // only told, as the dearest there can be.
    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Evaluate_WholeMap_FitsItsTime(bool scattered)
    {
        Assert.SkipUnless(IsOptimised(typeof(WaterProximityMoisture).Assembly), "The budget is of a Release build.");
        var shape = new GridShape(BigSide, BigSide, 16);
        var states = States(shape, scattered ? Scattered() : River());
        var moisture = new WaterProximityMoisture(shape, Approved);
        var runner = new PooledPartitionRunner(BudgetThreads);

        // The runtime promotes hot methods only after a pause without new compilations.
        for (var pass = 0; pass < WarmUpPasses; pass++)
        {
            Repeat(Rounds, () => moisture.Evaluate(states, runner));
            Thread.Sleep(PromotionPause);
        }

        var times = new List<double>();
        for (var round = 0; round < Rounds; round++)
        {
            var start = Stopwatch.GetTimestamp();
            moisture.Evaluate(states, runner);
            times.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
        }

        times.Sort();
        output.WriteLine($"scattered={scattered} median_ms={times[Rounds / 2]:F2} min_ms={times[0]:F2} max_ms={times[^1]:F2}");
        if (!scattered)
        {
            Assert.InRange(times[Rounds / 2], 0, BudgetMs);
        }
    }

    [Trait("Category", "Slow")]
    [Fact]
    public void WholeMap_FitsItsMemory()
    {
        var shape = new GridShape(BigSide, BigSide, 16);
        var states = States(shape, River());
        var runner = new InlineRunner();

        var before = GC.GetAllocatedBytesForCurrentThread();
        var moisture = new WaterProximityMoisture(shape, Approved);
        moisture.Evaluate(states, runner);
        var used = GC.GetAllocatedBytesForCurrentThread() - before;

        output.WriteLine($"bytes={used}");
        Assert.InRange(used, 0, BudgetBytes);
    }

    private static void Repeat(int times, Action action)
    {
        for (var time = 0; time < times; time++)
        {
            action();
        }
    }

    private static double Expected(
        GridCell cell, IEnumerable<GridCell> water, ProvisionalMoistureParameters parameters)
    {
        var metres = water.Min(other => 2 * Math.Sqrt(Math.Pow(cell.X - other.X, 2) + Math.Pow(cell.Z - other.Z, 2)));
        var part = (metres - parameters.FullDistanceM) / (parameters.ReachM - parameters.FullDistanceM);

        return parameters.NearWaterPct
            - ((parameters.NearWaterPct - parameters.DryGroundPct) * Math.Clamp(part, 0, 1));
    }

    // A river 12 m wide that winds from north to south.
    private static GridCell[] River() =>
        [.. from z in Enumerable.Range(0, BigSide)
            let west = (BigSide / 2) + (int)(300 * Math.Sin(z / 150.0))
            from x in Enumerable.Range(west, 6)
            select new GridCell(x, z)];

    // The dearest map: water so scattered that hardly any cell is out of reach and few have it beside.
    private static GridCell[] Scattered() =>
        [.. from z in Enumerable.Range(0, BigSide / 9)
            from x in Enumerable.Range(0, BigSide / 9)
            select new GridCell(x * 9, z * 9)];

    private static bool IsOptimised(Assembly assembly) =>
        assembly.GetCustomAttribute<DebuggableAttribute>()?.IsJITOptimizerDisabled != true;

    private static WaterProximityMoisture Evaluated(GridShape shape, params GridCell[] water)
    {
        var moisture = new WaterProximityMoisture(shape, Approved);
        Evaluate(moisture, States(shape, water));

        return moisture;
    }

    private static void Evaluate(WaterProximityMoisture moisture, CellWaterStates states, int threads = 1)
    {
        using var runner = new PartitionRunner(threads);
        moisture.Evaluate(states, runner);
    }

    private static CellWaterStates States(GridShape shape, params GridCell[] water)
    {
        var states = new CellWaterStates(shape, visibleMinDepthM: 0.05, dryMaxMoisturePct: 20, mudStripDays: 10);
        states.Evaluate(Sheet(shape, water), new DampGround());

        return states;
    }

    private static WaterSheet Sheet(GridShape shape, IEnumerable<GridCell> water)
    {
        var sheet = new int[shape.CellCount];
        foreach (var cell in water)
        {
            sheet[shape.IndexOf(cell).Value] = Metre;
        }

        return new WaterSheet(1, sheet);
    }

    private static double At(WaterProximityMoisture moisture, GridShape shape, int x, int z) =>
        moisture.PercentAt(shape.IndexOf(new GridCell(x, z)));

    private static double[] All(WaterProximityMoisture moisture, GridShape shape) =>
        [.. Cells(shape).Select(moisture.PercentAt)];

    private static IEnumerable<CellIndex> Cells(GridShape shape) =>
        Enumerable.Range(0, shape.CellCount).Select(cell => new CellIndex(cell));

    // Damp ground, so that a cell that is damp and not wet would show if it counted as water.
    private sealed class DampGround : ICellMoisture
    {
        public double PercentAt(CellIndex cell) => 50;
    }

    private sealed class InlineRunner : IPartitionRunner
    {
        public void Run(int partitionCount, Action<int> body)
        {
            for (var partition = 0; partition < partitionCount; partition++)
            {
                body(partition);
            }
        }
    }
}
