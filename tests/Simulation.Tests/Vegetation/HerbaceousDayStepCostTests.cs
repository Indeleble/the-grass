using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Tests.Water;
using TheGrass.Simulation.Tests.World.Terraforming;
using TheGrass.Simulation.Vegetation;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Vegetation;

/// <summary>What a day of grass costs on a map of 4 km with roads, works, stockpiles and piles (vegetacion 028).</summary>
[Collection(ThreadPoolAlone.Name)]
public sealed class HerbaceousDayStepCostTests(ITestOutputHelper output)
{
    private const int Side = 2048;
    private const int ChunkSide = 16;
    private const int CellMm = 2_000;

    // From the acceptance criteria of the story.
    private const int BudgetThreads = 8;
    private const double BudgetMs = 15;

    // Derived memory, on the dearest ground: two substrates in every chunk.
    private const long BudgetBytes = 7_000_000;

    // On top of it, once some dry layer is full. It is kept from one day to the next.
    private const long SurplusBudgetBytes = 9_000_000;
    private const long LaterDayBudgetBytes = 100_000;

    private const int Rounds = 11;
    private const int WarmUpPasses = 4;
    private static readonly TimeSpan PromotionPause = TimeSpan.FromMilliseconds(250);

    private static readonly GridShape Shape = new(Side, Side, ChunkSide);

    [Trait("Category", "Slow")]
    [Fact]
    public void Run_WholeMapChanging_FitsItsTime()
    {
        Assert.SkipUnless(
            typeof(HerbaceousDayStep).Assembly.GetCustomAttribute<DebuggableAttribute>()?.IsJITOptimizerDisabled != true,
            "The budget is of a Release build.");
        var world = Busy();
        var (moist, dry) = (Everywhere(60), Everywhere(10));
        var pool = new PooledPartitionRunner(BudgetThreads);

        // The runtime promotes hot methods only after a pause without new compilations.
        for (var pass = 0; pass < WarmUpPasses; pass++)
        {
            Measure(world, moist, dry, pool, rounds: 2);
            Thread.Sleep(PromotionPause);
        }

        // One thread first: it warms up what the pauses did not, and only the eight have a budget.
        var one = Measure(world, moist, dry, new PooledPartitionRunner(1), Rounds);
        var many = Measure(world, moist, dry, pool, Rounds);

        // Years later, what withers no longer fits in the dry grass and goes to the soil. The banks of a river are less
        // than 1 % of the map, so a quarter is already far more than a game has; the whole map is only for the record.
        Array.ForEach(world.Cells[..(world.Cells.Length / 4)], cell => FillDry(world.Layer, cell));
        Measure(world, moist, dry, pool, rounds: WarmUpPasses);
        var quarterFull = Measure(world, moist, dry, pool, Rounds);
        Array.ForEach(world.Cells, cell => FillDry(world.Layer, cell));
        Measure(world, moist, dry, pool, rounds: WarmUpPasses);
        var allFull = Measure(world, moist, dry, pool, Rounds);

        output.WriteLine($"8 threads: growing_ms={many.Growing:F2} withering_ms={many.Withering:F2}");
        output.WriteLine($"1 thread: growing_ms={one.Growing:F2} withering_ms={one.Withering:F2}");
        output.WriteLine($"8 threads, dry full: quarter_ms={quarterFull.Withering:F2} whole_ms={allFull.Withering:F2}");
        Assert.InRange(Math.Max(many.Growing, many.Withering), 0, BudgetMs);
        Assert.InRange(quarterFull.Withering, 0, BudgetMs);
    }

    // Vegetacion 021b: no more than a day.
    [Trait("Category", "Slow")]
    [Fact]
    public void Start_OfTheWholeMap_FitsTheTimeOfADay()
    {
        Assert.SkipUnless(
            typeof(HerbaceousDayStep).Assembly.GetCustomAttribute<DebuggableAttribute>()?.IsJITOptimizerDisabled != true,
            "The budget is of a Release build.");
        var world = Busy();
        var moist = Everywhere(60);
        var pool = new PooledPartitionRunner(BudgetThreads);
        for (var pass = 0; pass < WarmUpPasses; pass++)
        {
            TimeOfAStart(world, moist, pool);
            TimeOfAStart(world, moist, pool);
            Thread.Sleep(PromotionPause);
        }

        var median = Median([.. Enumerable.Range(0, Rounds).Select(_ => TimeOfAStart(world, moist, pool))]);

        output.WriteLine($"8 threads: start_ms={median:F2}");
        Assert.InRange(median, 0, BudgetMs);
    }

    [Trait("Category", "Slow")]
    [Fact]
    public void WholeMap_FitsItsMemory()
    {
        var world = new HerbaceousDayStepTests.Meadow(
            Shape,
            substrateAt: cell => cell.Value % 2 == 0 ? HerbaceousDayStepTests.Loam : HerbaceousDayStepTests.Clay,
            organicMatter: new OrganicMatterTally());
        var dry = Everywhere(10);
        using var runner = new PartitionRunner(1);

        // Setting the sources makes the step anew.
        var derived = AllocatedIn(() =>
        {
            world.Sources = world.Sources with { };
            world.Step.Run(HerbaceousGrowthTests.DailyStep, dry, runner);
        });
        foreach (var cell in world.Cells)
        {
            FillDry(world.Layer, cell);
            world.Layer.Grow(cell, HerbaceousLayer.FullCover - world.Layer.CoverAt(cell));
        }

        var firstSurplus = AllocatedIn(() => world.Step.Run(HerbaceousGrowthTests.DailyStep, dry, runner));
        var laterSurplus = AllocatedIn(() => world.Step.Run(HerbaceousGrowthTests.DailyStep, dry, runner));

        output.WriteLine($"derived_bytes={derived} first_surplus_bytes={firstSurplus} later_bytes={laterSurplus}");
        Assert.InRange(derived, 0, BudgetBytes);
        Assert.InRange(firstSurplus, 0, SurplusBudgetBytes);
        Assert.InRange(laterSurplus, 0, LaterDayBudgetBytes);
    }

    private static long AllocatedIn(Action action)
    {
        var before = GC.GetAllocatedBytesForCurrentThread();
        action();

        return GC.GetAllocatedBytesForCurrentThread() - before;
    }

    // Whatever cover it had goes too.
    private static void FillDry(HerbaceousLayer layer, CellIndex cell)
    {
        layer.Wither(cell, layer.CoverAt(cell));
        while (layer.DryAt(cell) < ushort.MaxValue)
        {
            layer.Grow(cell, HerbaceousLayer.FullCover);
            layer.Wither(cell, HerbaceousLayer.FullCover);
        }
    }

    // Days that green and days that wither by turns, so that every cell changes in all of them.
    private static (double Growing, double Withering) Measure(
        HerbaceousDayStepTests.Meadow world, ICellMoisture moist, ICellMoisture dry, IPartitionRunner runner, int rounds)
    {
        var (growing, withering) = (new List<double>(), new List<double>());
        for (var round = 0; round < rounds; round++)
        {
            growing.Add(TimeOf(world, moist, feltPct: 28, runner));
            withering.Add(TimeOf(world, dry, feltPct: 14, runner));
        }

        return (Median(growing), Median(withering));
    }

    private static double TimeOf(
        HerbaceousDayStepTests.Meadow world, ICellMoisture moisture, double feltPct, IPartitionRunner runner)
    {
        // Far from every owner of the map, so it is free.
        var cell = new CellIndex(Shape.CellCount - 1);
        Array.ForEach(world.Cells, each => world.Layer.SetEffectiveMoisturePct(each, feltPct));
        var before = world.Layer.CoverAt(cell);

        var start = Stopwatch.GetTimestamp();
        world.Step.Run(HerbaceousGrowthTests.DailyStep, moisture, runner);
        var elapsed = Stopwatch.GetElapsedTime(start).TotalMilliseconds;

        Assert.NotEqual(before, world.Layer.CoverAt(cell));

        return elapsed;
    }

    private static double TimeOfAStart(
        HerbaceousDayStepTests.Meadow world, ICellMoisture moisture, IPartitionRunner runner)
    {
        Array.ForEach(world.Cells, cell => world.Layer.Clear(cell));

        var start = Stopwatch.GetTimestamp();
        world.Step.Start(moisture, runner);
        var elapsed = Stopwatch.GetElapsedTime(start).TotalMilliseconds;

        Assert.Equal(HerbaceousLayer.FullCover, world.Layer.CoverAt(new CellIndex(Shape.CellCount - 1)));

        return elapsed;
    }

    private static double Median(List<double> times) => times.Order().ElementAt(times.Count / 2);

    private static WaterProximityMoisture Everywhere(double percent) => new(
        Shape,
        new ProvisionalMoistureParameters
        {
            NearWaterPct = percent,
            FullDistanceM = 4,
            ReachM = 12,
            DryGroundPct = percent,
        });

    // Loam and clay in patches, with a river and what a big colony leaves on it.
    private static HerbaceousDayStepTests.Meadow Busy()
    {
        var fills = Square(new GridCell(200, 200), 150).Select(cell => new FillStratumRow(cell, 1, 5_000, HasSoil: true));
        var world = new HerbaceousDayStepTests.Meadow(Shape, substrateAt: PatchAt, fills: [.. fills], organicMatter: new OrganicMatterTally());
        new TerrainEditor(world.Terrain).Apply(TerrainEdit.ObstacleRise(
            Square(new GridCell(600, 100), 50).Select(cell => new CellThickness(cell, 10_000)).ToArray()));
        foreach (var cell in Square(new GridCell(100, 600), 20))
        {
            world.DropPile(cell);
        }

        world.Sources = world.Sources with
        {
            Water = River(),
            Roads = new RoadSurfaceCells(Roads(), Shape),
            Works = Works(),
            Stockpiles = StockpilesOf(world),
        };

        return world;
    }

    // Slanted patches of about 100 m, so that many chunks have both.
    private static byte PatchAt(CellIndex cell)
    {
        var (x, z) = (cell.Value % Side, cell.Value / Side);

        return (((x + (z / 3)) / 53) + (z / 47)) % 2 == 0 ? HerbaceousDayStepTests.Loam : HerbaceousDayStepTests.Clay;
    }

    private static CellIndex[] Square(GridCell corner, int side) =>
        [.. from z in Enumerable.Range(corner.Z, side)
            from x in Enumerable.Range(corner.X, side)
            select Shape.IndexOf(new GridCell(x, z))];

    private static CellWaterStates River()
    {
        var states = new CellWaterStates(Shape, visibleMinDepthM: 0.05, dryMaxMoisturePct: 15, mudStripDays: 10);
        var sheet = new int[Shape.CellCount];
        for (var z = 0; z < Side; z++)
        {
            var west = (Side / 2) + (int)(300 * Math.Sin(z / 150.0));
            Array.Fill(sheet, CellWaterStates.VisibleUnits(1), (z * Side) + west, 6);
        }

        states.Evaluate(new WaterSheet(1, sheet), Everywhere(10));

        return states;
    }

    // Forty roads of 200 m, each 4 m wide.
    private static RoadNetwork Roads()
    {
        const int ChunksPerSide = 64;
        var network = new RoadNetwork(ChunksPerSide, ChunksPerSide, Side / ChunksPerSide * CellMm);
        for (var road = 0; road < 40; road++)
        {
            var z = 1_600_000 + (road * 20_000);
            var (from, to) = (new Mm2(400_000, z), new Mm2(600_000, z));
            var id = network.AddSection(new RoadSectionDraft(
                network.AddRoad(), network.AddNode(from, 0), network.AddNode(to, 0), 0, 4_000,
                RoadPlanMode.Straight, RoadProfileMode.FollowTerrain,
                new Stroke([new(from), new(to)], [default(Primitive)])));
            network.Transition(id, RoadSectionState.UnderConstruction);
        }

        return network;
    }

    private static WorkOrders Works()
    {
        var works = new WorkOrders();
        for (var order = 0; order < 30; order++)
        {
            var cells = Square(new GridCell(100 + (order * 30), 1_500), 20);
            works.Create(
                [new SegmentDefinition(
                    SegmentTask.Cut, new Duration(1), [.. cells.Select(cell => new TargetCell(cell, new Elevation(0)))])],
                cells);
        }

        return works;
    }

    private static Stockpiles StockpilesOf(HerbaceousDayStepTests.Meadow world)
    {
        var stockpiles = new Stockpiles(
            world.Resources.Sites, new RecordedClosures(), TerraformingSamples.Parameters, visibleMinDepthM: 0.05);
        for (var stockpile = 0; stockpile < 30; stockpile++)
        {
            stockpiles.Add(
                [.. Square(new GridCell(100 + (stockpile * 10), 1_700), 5)],
                world.Resources.Sites.Create(SiteKind.Storage));
        }

        return stockpiles;
    }
}
