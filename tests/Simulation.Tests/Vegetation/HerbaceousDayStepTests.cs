using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Tests.Resources;
using TheGrass.Simulation.Tests.World.Terraforming;
using TheGrass.Simulation.Vegetation;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Vegetation;

/// <summary>The grass of a map day after day (vegetacion 028: CA-17, CA-18, CA-33, CA-40).</summary>
public sealed class HerbaceousDayStepTests
{
    private const int Side = 16;
    private const int Seed = 28;
    private const int SummerDays = 15;
    private const int YearDays = 60;
    internal const byte Loam = 0;
    private const byte Gravel = 1;
    private const byte Rock = 2;
    internal const byte Clay = 3;

    // The slowest the schema allows.
    private const double SlowestPerDay = 0.001;
    private const double LongestMemoryDays = 365;

    private static readonly HerbParameters Herb = HerbaceousGrowthTests.Herb;

    private static readonly GridShape Small = new(Side, Side, Side);

    // Several chunks each way, and not as many of one as of the other.
    private static readonly GridShape Chunked = new(4 * Side, 3 * Side, Side);

    private static readonly CellIndex Cell = new(37);
    private static readonly CellIndex Other = new(38);

    [Fact]
    public void Run_MoistAndThenDrier_GreensAndTurnsWhatItLosesDry()
    {
        var world = new Meadow(Small);
        world.Settle(30);
        world.Settle(Other, 10);

        world.Run(days: 1);
        Assert.Equal(0.26, world.Cover(Cell), 0.01);
        world.Run(days: 4);
        Assert.Equal(0.78, world.Cover(Cell), 0.01);
        Assert.Equal((0, 0), (world.Layer.CoverAt(Other), world.Layer.DryAt(Cell)));

        var before = world.Layer.CoverAt(Cell);
        world.Settle(12);
        world.Run(days: 1);

        Assert.Equal(0.716, world.Cover(Cell), 0.005);
        Assert.Equal(before - world.Layer.CoverAt(Cell), world.Layer.DryAt(Cell));
        Assert.Equal(
            0.019, world.Layer.DryAt(Cell) * Herb.BiomassKgPerM2 / HerbaceousLayer.FullCover, 0.001);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(0)]
    public void Run_DrySummer_LeavesTheBareCellsBareAndLittleOfTheRest(double moisturePct)
    {
        var world = new Meadow(Small);
        world.Settle(moisturePct);
        world.Layer.Grow(Cell, HerbaceousLayer.FullCover);

        world.Run(SummerDays);

        Assert.Equal(0.065, world.Cover(Cell), 0.002);
        Assert.Equal(HerbaceousLayer.FullCover, world.Layer.CoverAt(Cell) + world.Layer.DryAt(Cell));
        Assert.All(world.Cells.Where(cell => cell != Cell), cell => Assert.Equal(0, world.Layer.CoverAt(cell)));
    }

    // To the nearest unit alone, the slowest grass would stop 82 units short and the approved one 2 or 3.
    [Theory]
    [InlineData(0.05, 0.03, 100)]
    [InlineData(SlowestPerDay, SlowestPerDay, 1200)]
    public void Run_ForLongEnough_ReachesItsTargetWhole(double growthPerDay, double witheringPerDay, int days)
    {
        var world = new Meadow(
            Small, Herb with { GrowthPerDay = growthPerDay, WitheringPerDay = witheringPerDay });
        world.Settle(30);
        world.Settle(Other, 12);
        world.Layer.Grow(Other, HerbaceousLayer.FullCover);

        world.Run(days);

        Assert.Equal(HerbaceousLayer.FullCover, world.Layer.CoverAt(Cell));
        Assert.Equal(0.4 * HerbaceousLayer.FullCover, world.Layer.CoverAt(Other));
    }

    [Theory]
    [InlineData(0.05, 0.03)]
    [InlineData(SlowestPerDay, SlowestPerDay)]
    public void Run_AtItsTarget_StaysThere(double growthPerDay, double witheringPerDay)
    {
        var world = new Meadow(
            Small, Herb with { GrowthPerDay = growthPerDay, WitheringPerDay = witheringPerDay });
        world.Settle(12.3456);
        world.Layer.Grow(Cell, HerbaceousLayer.FullCover);
        world.Run(days: 1500);
        var (cover, dry) = (world.Layer.CoverAt(Cell), world.Layer.DryAt(Cell));

        world.Run(days: 1);

        Assert.Equal((cover, dry), (world.Layer.CoverAt(Cell), world.Layer.DryAt(Cell)));
    }

    [Fact]
    public void Run_OnGroundThatDried_FollowsItWithTheMemoryOfTheGrass()
    {
        var world = new Meadow(Small);
        world.Settle(30);
        world.Moisture.Set(10);

        world.Run(days: 1);

        // 10 + 20 e^(-6.0875 / 10).
        Assert.Equal(20.88, world.Layer.EffectiveMoisturePctAt(Cell), 0.01);
    }

    [Theory]
    [InlineData(10, 60)]
    [InlineData(LongestMemoryDays, 900)]
    public void Run_OnGroundThatDriedLongAgo_FeelsItsMoistureWhole(double memoryDays, int days)
    {
        var world = new Meadow(Small, Herb with { MoistureMemoryDays = memoryDays });
        world.Settle(60);
        world.Moisture.Set(10);

        world.Run(days);

        Assert.Equal(10, world.Layer.EffectiveMoisturePctAt(Cell));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    public void Run_OnGroundWithoutARealMoisture_Throws(double moisturePct)
    {
        var world = new Meadow(Small);
        world.Moisture.Set(moisturePct);

        Assert.Throws<ArgumentOutOfRangeException>(() => world.Run(days: 1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Run_OfNoRealTime_ThrowsAndMovesNothing(double elapsedNaturalDays)
    {
        var world = new Meadow(Small);
        world.Settle(30);
        world.Layer.Grow(Cell, 5);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => world.Step.Run(elapsedNaturalDays, world.Moisture, new WatchedRunner()));

        Assert.Equal((5, 0), (world.Layer.CoverAt(Cell), world.Layer.CoverAt(Other)));
    }

    [Theory]
    [InlineData(3)]
    [InlineData(5)]
    public void New_WithoutOneFertilityPerSubstrate_Throws(int fertilities)
    {
        var world = new Meadow(Small);
        var conditions = new HerbaceousConditions(
            new FreeCells(world.Sources), [.. Enumerable.Repeat(25.0, fertilities)], Herb);

        Assert.Throws<ArgumentException>(() => new HerbaceousDayStep(world.Layer, conditions, world.Soil));
    }

    // As many cells, so that only the shape tells them apart.
    [Fact]
    public void New_WithALayerOfAnotherShape_Throws()
    {
        var world = new Meadow(Chunked);
        var conditions = new HerbaceousConditions(new FreeCells(world.Sources), [25, 25, 0, 25], Herb);
        var layer = new HerbaceousLayer(new GridShape(Chunked.HeightCells, Chunked.WidthCells, Side));

        Assert.Throws<ArgumentException>(() => new HerbaceousDayStep(layer, conditions, world.Soil));
    }

    [Fact]
    public void Run_OnEachSubstrate_TendsToWhatItsFertilityAllows()
    {
        var world = new Meadow(Small, substrateAt: cell => (byte)(cell.Value % 3));
        world.Settle(30);

        world.Run(days: 100);

        Assert.Equal(3000, world.Layer.CoverAt(new CellIndex(Loam)));
        Assert.Equal(375, world.Layer.CoverAt(new CellIndex(Gravel)));
        Assert.Equal(0, world.Layer.CoverAt(new CellIndex(Rock)));
    }

    [Fact]
    public void Run_OfACellThatIsNoLongerFree_LosesItsGrassLittleByLittleAndKeepsItDry()
    {
        var world = new Meadow(Small);
        world.Settle(30);
        world.Layer.Grow(Cell, HerbaceousLayer.FullCover);
        world.Layer.Grow(Other, HerbaceousLayer.FullCover);
        world.DropPile(Cell);

        world.Run(days: 1);

        // e^(-0.03 * 6.0875).
        Assert.Equal(0.8331, world.Cover(Cell), 0.0003);
        Assert.Equal(HerbaceousLayer.FullCover - world.Layer.CoverAt(Cell), world.Layer.DryAt(Cell));
        Assert.Equal(HerbaceousLayer.FullCover, world.Layer.CoverAt(Other));

        world.Run(days: 100);
        Assert.Equal((0, HerbaceousLayer.FullCover), (world.Layer.CoverAt(Cell), world.Layer.DryAt(Cell)));
    }

    // Rule 18, with every owner on the map: the whole map at once is asked otherwise than one cell.
    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    public void Run_WithEveryOwnerOnTheMap_GreensOnlyTheFreeCells(int threads)
    {
        var (world, taken) = WithEveryOwner();
        world.Settle(30);

        world.Run(days: 1, threads);

        // A day covers 1 - e^(-0.05 * 6.0875) of the way to 3000 on loam and to 375 on gravel.
        var free = new FreeCells(world.Sources);
        Assert.All(taken, cell => Assert.False(free.IsFree(cell)));
        Assert.All(world.Cells, cell => Assert.Equal(
            !free.IsFree(cell) ? 0 : PatchAt(cell) == Gravel ? 98 : 787, world.Layer.CoverAt(cell)));
        Assert.Equal(
            Chunked.ChunkCount, world.Cells.Where(free.IsFree).Select(cell => Chunked.ChunkOf(cell)).Distinct().Count());
    }

    // The ground of a chunk is only read again when its version says so.
    [Fact]
    public void Run_AfterTheGroundChanges_FollowsIt()
    {
        var world = new Meadow(Small);
        world.Settle(30);
        world.Run(days: 1);
        var before = world.Layer.CoverAt(Cell);

        world.Change(TerrainEdit.ObstacleRise(new[] { new CellThickness(Cell, 10_000) }), step: 1);
        world.Run(days: 1);
        Assert.InRange(world.Layer.CoverAt(Cell), 1, before - 1);
        Assert.True(world.Layer.CoverAt(Other) > before);

        world.Change(TerrainEdit.ObstacleRise(new[] { new CellThickness(Cell, 0) }), step: 2);
        world.Change(TerrainEdit.Fill(new[] { new CellThickness(Other, 5_000) }, Rock, hasSoil: false), step: 3);
        var (freed, covered) = (world.Layer.CoverAt(Cell), world.Layer.CoverAt(Other));
        world.Run(days: 1);
        Assert.True(world.Layer.CoverAt(Cell) > freed);
        Assert.True(world.Layer.CoverAt(Other) < covered);
    }

    // The cells of the roads are worked out at the first question after a change, which two threads must not do at once.
    [Fact]
    public void Run_NeverAsksTheRoadsFromTheThreads()
    {
        var world = new Meadow(Small);
        var runner = new WatchedRunner();
        var roads = new WatchedRoads(runner);
        world.Sources = world.Sources with { Roads = roads };
        world.Settle(30);

        world.Step.Run(HerbaceousGrowthTests.DailyStep, world.Moisture, runner);

        Assert.False(roads.WasAskedFromAThread);
        Assert.True(world.Layer.CoverAt(Cell) > 0);
    }

    // One value of the byte of a substrate stands for the ground where nothing grows.
    [Theory]
    [InlineData(255, false)]
    [InlineData(256, true)]
    public void New_WithMoreSubstratesThanFit_Throws(int substrates, bool isRejected)
    {
        var world = new Meadow(Small);
        var sources = world.Sources with { Substrates = [.. Enumerable.Repeat(FreeCellsTests.Soil, substrates)] };

        var error = Record.Exception(() => world.Sources = sources);

        Assert.Equal(isRejected, error is ArgumentException);
    }

    [Fact]
    public void Run_AfterAWorkEnds_GreensItsCellsAgain()
    {
        var world = new Meadow(Small);
        var works = new WorkOrders();
        world.Sources = world.Sources with { Works = works };
        world.Settle(30);
        var order = Work(works, Cell);
        world.Run(days: 1);
        Assert.Equal(0, world.Layer.CoverAt(Cell));

        Assert.True(works.TryMove(order, WorkOrderState.Cancelled));
        world.Run(days: 1);

        Assert.True(world.Layer.CoverAt(Cell) > 0);
    }

    // The order of a road is still published once it ends, and the batters are of its footprint and not of the strip.
    [Theory]
    [InlineData(WorkOrderState.Finished)]
    [InlineData(WorkOrderState.Cancelled)]
    public void Run_AfterTheWorkOfARoadEnds_GreensItsBattersAgain(WorkOrderState end)
    {
        var world = new Meadow(Small);
        var works = new WorkOrders();
        world.Sources = world.Sources with { Works = works, Roads = new OneRoad(Other) };
        world.Settle(30);
        var order = Work(works, new RoadGroupId(1), Cell, Other);
        world.Run(days: 1);
        Assert.Equal(0, world.Layer.CoverAt(Cell));

        End(works, order, end);
        world.Run(days: 1);

        Assert.True(new FreeCells(world.Sources).IsFree(Cell));
        Assert.True(world.Layer.CoverAt(Cell) > 0);
        Assert.Equal(0, world.Layer.CoverAt(Other));
    }

    [Fact]
    public void Run_WithNoRoomForMoreDryGrass_GivesTheRestToTheSoil()
    {
        var world = new Meadow(Small);
        world.Settle(10);
        world.FillDry(Cell, room: 100);
        world.Layer.Grow(Cell, HerbaceousLayer.FullCover);

        world.Run(days: 1);

        var lost = HerbaceousLayer.FullCover - world.Layer.CoverAt(Cell);
        Assert.Equal(ushort.MaxValue, world.Layer.DryAt(Cell));
        Assert.Equal([(Cell, lost - 100)], world.Soil.Received);
    }

    // The rows of chunks go in several rounds, and each has more than one chunk (ADR-0008: whatever makes a list for
    // another system goes by growing cell).
    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    public void Run_WithNoRoomForMoreDryGrassAnywhere_GivesItToTheSoilByCell(int threads)
    {
        var world = new Meadow(new GridShape(8, 160, 4));
        world.Settle(10);
        foreach (var cell in world.Cells)
        {
            world.FillDry(cell, room: 0);
            world.Layer.Grow(cell, HerbaceousLayer.FullCover);
        }

        world.Run(days: 1, threads);
        world.Run(days: 1, threads);

        Assert.Equal([.. world.Cells, .. world.Cells], world.Soil.Received.Select(given => given.Cell));
        Assert.Equal(
            world.Cells.Sum(cell => HerbaceousLayer.FullCover - world.Layer.CoverAt(cell)),
            world.Soil.Received.Sum(given => given.Units));
    }

    [Fact]
    public void Clear_OfACell_GivesAllItsMassToTheSoilAndLeavesTheRestAlone()
    {
        var world = new Meadow(Small);
        world.Settle(30);
        foreach (var cell in new[] { Cell, Other })
        {
            world.Layer.Grow(cell, 2000);
            world.Layer.Wither(cell, 700);
        }

        world.Step.Clear([Cell]);

        Assert.Equal((0, 0), (world.Layer.CoverAt(Cell), world.Layer.DryAt(Cell)));
        Assert.Equal((1300, 700), (world.Layer.CoverAt(Other), world.Layer.DryAt(Other)));
        Assert.Equal([(Cell, 2000)], world.Soil.Received);
        Assert.Equal(30, world.Layer.EffectiveMoisturePctAt(Cell));
    }

    [Fact]
    public void Clear_OfABareCellOrOfTheSameOneTwice_GivesNothingMore()
    {
        var world = new Meadow(Small);
        world.Layer.Grow(Cell, 5);

        world.Step.Clear([Other, Cell, Cell]);

        Assert.Equal([(Cell, 5)], world.Soil.Received);
    }

    [Fact]
    public void Tally_AddsUpWhatItIsGiven()
    {
        var soil = new OrganicMatterTally();

        soil.Add(Cell, 68_535);
        soil.Add(Other, 5);

        Assert.Equal(68_540, soil.TotalUnits);
    }

    // The year ends with some dry layers full, so the three ways out of the green cover are taken.
    [Fact]
    public void Year_WithRainSummerAndWorks_LosesNoMassAndLeavesNoRange()
    {
        var random = new Random(Seed);
        var world = new Meadow(Small);
        world.Settle(10);
        world.FillDry(Cell, room: 500);
        var kept = world.TotalDry();
        long lost = 0;
        for (var day = 0; day < YearDays; day++)
        {
            var isSummer = day / SummerDays == 2;
            foreach (var cell in world.Cells)
            {
                world.Moisture.Set(cell, isSummer ? random.Next(0, 15) : random.Next(0, 101));
            }

            lost += world.LostIn(() => world.Run(days: 1));
            if (day % 7 == 0)
            {
                CellIndex[] changed = [new(random.Next(Small.CellCount)), new(random.Next(Small.CellCount))];
                lost += world.LostIn(() => world.Step.Clear(changed));
            }

            Assert.All(world.Cells, cell => Assert.InRange(world.Layer.CoverAt(cell), 0, HerbaceousLayer.FullCover));
            Assert.All(world.Cells, cell => Assert.InRange(world.Layer.EffectiveMoisturePctAt(cell), 0, 100));
        }

        Assert.True(lost > HerbaceousLayer.FullCover);
        Assert.True(world.Soil.Received.Count > 0);
        Assert.Equal(kept + lost, world.TotalDry() + world.Soil.Received.Sum(given => (long)given.Units));
    }

    [Fact]
    public void Days_WithOneThreadOrMany_GiveTheSameHashAndTheSameToTheSoil()
    {
        var one = Several(threads: 1);
        var many = Several(threads: 8);

        Assert.Equal(one.Hash, many.Hash);
        Assert.Equal(one.Given, many.Given);
        Assert.True(one.Given.Count > 100);
        Assert.NotEqual(one.Hash, HashOf(new HerbaceousLayer(new GridShape(256, 256, 32))));
    }

    private static (ulong Hash, List<(CellIndex Cell, int Units)> Given) Several(int threads)
    {
        var random = new Random(Seed);
        var world = new Meadow(new GridShape(256, 256, 32), substrateAt: cell => (byte)(cell.Value / 5 % 3));
        foreach (var cell in world.Cells)
        {
            world.Layer.SetEffectiveMoisturePct(cell, random.Next(0, 101));
            world.Moisture.Set(cell, random.Next(0, 101));
            if (cell.Value % 97 == 0)
            {
                world.FillDry(cell, room: 10);
            }

            world.Layer.Grow(cell, random.Next(0, HerbaceousLayer.FullCover + 1));
        }

        world.Run(days: 5, threads);

        return (HashOf(world.Layer), world.Soil.Received);
    }

    private static ulong HashOf(HerbaceousLayer layer) => new StateHasher([layer]).Compute().Total;

    private static WorkOrderId Work(WorkOrders works, CellIndex cell) => Work(works, default, cell);

    private static WorkOrderId Work(WorkOrders works, RoadGroupId road, params CellIndex[] cells) => works.Create(
        [new SegmentDefinition(SegmentTask.Cut, new Duration(1), [new TargetCell(cells[0], new Elevation(0))])],
        cells,
        group: road);

    private static void End(WorkOrders works, WorkOrderId order, WorkOrderState end)
    {
        if (end == WorkOrderState.Finished)
        {
            Assert.True(works.TryMove(order, WorkOrderState.Started));
            var segment = works.Segments.Of(order)[0];
            Assert.True(works.TryMove(segment, SegmentState.InProgress));
            Assert.True(works.TryMove(segment, SegmentState.Finished));
        }

        Assert.True(works.TryMove(order, end));
    }

    // Patches that change within a chunk and from one to the next, rock among them.
    private static byte PatchAt(CellIndex cell)
    {
        var (x, z) = (cell.Value % Chunked.WidthCells, cell.Value / Chunked.WidthCells);

        return (byte)(((x / 7) + (z / 5)) % 3);
    }

    // One cell for each owner, in as many chunks, on ground where grass would grow.
    private static (Meadow World, CellIndex[] Taken) WithEveryOwner()
    {
        var world = new Meadow(Chunked, substrateAt: PatchAt);
        var taken = Enumerable.Range(2, 7)
            .Select(chunk => world.Cells.Last(
                cell => Chunked.ChunkOf(cell).Value == chunk && PatchAt(cell) == Loam))
            .ToArray();
        world.DropPile(taken[0]);
        var stockpiles = new Stockpiles(
            world.Resources.Sites, new RecordedClosures(), TerraformingSamples.Parameters, visibleMinDepthM: 0.05);
        stockpiles.Add([taken[1]], world.Resources.Sites.Create(SiteKind.Storage));
        var works = new WorkOrders();
        Work(works, taken[2]);
        var water = new CellWaterStates(Chunked, visibleMinDepthM: 0.05, dryMaxMoisturePct: 15, mudStripDays: 10);
        var sheet = new int[Chunked.CellCount];
        sheet[taken[3].Value] = CellWaterStates.VisibleUnits(0.05);
        water.Evaluate(new WaterSheet(1, sheet), new GroundMoisture(Chunked));
        new TerrainEditor(world.Terrain).Apply(
            TerrainEdit.ObstacleRise(new[] { new CellThickness(taken[4], 10_000) }));
        world.Sources = world.Sources with
        {
            Stockpiles = stockpiles,
            Works = works,
            Water = water,
            Roads = new OneRoad(taken[5]),
            Buildings = new OneBuilding(taken[6]),
        };

        return (world, taken);
    }

    /// <summary>A flat map of loam with its grass and nothing else on it, unless the test says so.</summary>
    internal sealed class Meadow
    {
        // Gravel, 0.125 of what the grass wants.
        private static readonly double[] Fertility = [25, 2.5, 0, 25];

        private readonly HerbParameters _herb;
        private readonly IOrganicMatterInput _organicMatter;
        private FreeCellSources _sources;

        public Meadow(
            GridShape shape,
            HerbParameters? herb = null,
            Func<CellIndex, byte>? substrateAt = null,
            IReadOnlyList<FillStratumRow>? fills = null,
            IOrganicMatterInput? organicMatter = null)
        {
            _herb = herb ?? Herb;
            _organicMatter = organicMatter ?? Soil;
            Cells = [.. Enumerable.Range(0, shape.CellCount).Select(cell => new CellIndex(cell))];
            Terrain = TerrainOf(shape, substrateAt ?? (_ => Loam), fills ?? []);
            Layer = new HerbaceousLayer(shape);
            Moisture = new GroundMoisture(shape);
            Resources = new ResourceState(ResourceFixtures.Catalogue());
            var soil = FreeCellsTests.Soil;
            _sources = new FreeCellSources(Terrain, [soil, soil, soil with { Type = SubstrateType.Rock }, soil])
            {
                Resources = Resources.Sites,
            };
            Step = StepOf(_sources);
        }

        public CellIndex[] Cells { get; }

        public TerrainGrid Terrain { get; }

        public HerbaceousLayer Layer { get; }

        public GroundMoisture Moisture { get; }

        public ResourceState Resources { get; }

        /// <summary>Gets nothing if the test gives another one.</summary>
        public RecordingSoil Soil { get; } = new();

        public HerbaceousDayStep Step { get; private set; }

        public FreeCellSources Sources
        {
            get => _sources;
            set => (_sources, Step) = (value, StepOf(value));
        }

        public double Cover(CellIndex cell) => (double)Layer.CoverAt(cell) / HerbaceousLayer.FullCover;

        public long TotalDry() => Cells.Sum(cell => (long)Layer.DryAt(cell));

        /// <summary>The ground has been that moist for so long that the grass feels it whole.</summary>
        public void Settle(double percent) => Array.ForEach(Cells, cell => Settle(cell, percent));

        public void Settle(CellIndex cell, double percent)
        {
            Moisture.Set(cell, percent);
            Layer.SetEffectiveMoisturePct(cell, percent);
        }

        public void Change(TerrainEdit edit, long step)
        {
            new TerrainEditor(Terrain).Apply(edit);
            var context = default(StepContext) with { Step = step };
            Terrain.ChangeRecorder.Run(in context);
        }

        public void DropPile(CellIndex cell) =>
            Resources.Sites.DropOnPile(cell, Lot.Create(ResourceFixtures.Catalogue(), "wood", 4));

        public void FillDry(CellIndex cell, int room)
        {
            while (Layer.DryAt(cell) < ushort.MaxValue - room)
            {
                var units = Math.Min(HerbaceousLayer.FullCover, ushort.MaxValue - room - Layer.DryAt(cell));
                Layer.Grow(cell, units);
                Layer.Wither(cell, units);
            }
        }

        public void Run(int days, int threads = 1)
        {
            using var runner = new PartitionRunner(threads);
            for (var day = 0; day < days; day++)
            {
                Step.Run(HerbaceousGrowthTests.DailyStep, Moisture, runner);
            }
        }

        /// <returns>The green cover that went down in it, cell by cell.</returns>
        public long LostIn(Action action)
        {
            var before = Cells.Select(Layer.CoverAt).ToArray();
            action();

            return Cells.Sum(cell => (long)Math.Max(0, before[cell.Value] - Layer.CoverAt(cell)));
        }

        // The substrates that a test adds are as poor as rock.
        private HerbaceousDayStep StepOf(FreeCellSources sources)
        {
            var fertility = sources.Substrates.Select((_, at) => Fertility.ElementAtOrDefault(at)).ToArray();

            return new(Layer, new HerbaceousConditions(new FreeCells(sources), fertility, _herb), _organicMatter);
        }

        private static TerrainGrid TerrainOf(
            GridShape shape, Func<CellIndex, byte> substrateAt, IReadOnlyList<FillStratumRow> fills)
        {
            const int Ground = 100_000;
            const int Depth = 10_000;
            var substrates = Enumerable.Range(0, shape.CellCount).Select(cell => substrateAt(new(cell))).ToArray();
            var surface = Enumerable.Repeat(Ground, shape.CellCount).ToArray();

            return new TerrainGrid(new InitialTerrain
            {
                Shape = shape,
                SubstrateIds = ["loam", "gravel", "rock", "clay"],
                Surface = surface,
                ReferenceSurface = surface,
                TopLayerSubstrate = substrates,
                BottomSubstrate = substrates,
                BottomTop = Enumerable.Repeat(Ground - Depth, shape.CellCount).ToArray(),
                Occupancy = new byte[shape.CellCount],
                FillStrata = fills,
            });
        }
    }

    internal sealed class GroundMoisture(GridShape shape) : ICellMoisture
    {
        private readonly double[] _percent = new double[shape.CellCount];

        public double PercentAt(CellIndex cell) => _percent[cell.Value];

        public void Set(double percent) => Array.Fill(_percent, percent);

        public void Set(CellIndex cell, double percent) => _percent[cell.Value] = percent;
    }

    internal sealed class RecordingSoil : IOrganicMatterInput
    {
        public List<(CellIndex Cell, int Units)> Received { get; } = [];

        public void Add(CellIndex cell, int units) => Received.Add((cell, units));
    }

    private sealed class OneRoad(CellIndex at) : IRoadSurfaceReader
    {
        public IReadOnlyCollection<CellIndex> CoveredCells => [at];

        public bool CoversGround(CellIndex cell) => cell == at;
    }

    private sealed class WatchedRunner : IPartitionRunner
    {
        public bool IsRunning { get; private set; }

        public void Run(int partitionCount, Action<int> body)
        {
            IsRunning = true;
            for (var partition = 0; partition < partitionCount; partition++)
            {
                body(partition);
            }

            IsRunning = false;
        }
    }

    private sealed class WatchedRoads(WatchedRunner runner) : IRoadSurfaceReader
    {
        public bool WasAskedFromAThread { get; private set; }

        public IReadOnlyCollection<CellIndex> CoveredCells
        {
            get
            {
                WasAskedFromAThread |= runner.IsRunning;

                return [];
            }
        }

        public bool CoversGround(CellIndex cell)
        {
            WasAskedFromAThread |= runner.IsRunning;

            return false;
        }
    }

    private sealed class OneBuilding(CellIndex at) : IRoadObstacleReader
    {
        public DeckObstacle At(CellIndex cell) => cell == at ? DeckObstacle.Building : DeckObstacle.None;
    }
}
