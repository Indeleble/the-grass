using System;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Tests.Water;
using TheGrass.Simulation.Vegetation;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using WaterState = TheGrass.Simulation.Water.WaterState;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>What the grass costs in a mounted game of 4 km, the distance to the water included (vegetacion 029).</summary>
[Collection(ThreadPoolAlone.Name)]
public sealed class SessionVegetationCostTests(ITestOutputHelper output)
{
    private const int Side = 2048;
    private const int ChunkSide = 16;
    private const int Ground = 100_000;

    // From the acceptance criteria of the story: the memory without the three layers of the grass.
    private const long BudgetBytes = 20_000_000;
    private const int BytesPerCell = 3 * sizeof(ushort);

    // Those of the stories 028 (the grass) and 040 (the distance to the water).
    private const double BudgetMs = 15 + 5;
    private const int Rounds = 11;
    private const int WarmUpPasses = 4;
    private static readonly TimeSpan PromotionPause = TimeSpan.FromMilliseconds(250);

    private static readonly GridShape Shape = new(Side, Side, ChunkSide);

    [Trait("Category", "Slow")]
    [Fact]
    public void Grass_InAGameOfFourKilometres_FitsItsMemory()
    {
        var (session, request) = Game();

        // Mounted once more on the owners of the game, which is what the root did.
        var before = GC.GetTotalAllocatedBytes(precise: true);
        var grass = SessionVegetation.Mount(BaseOf(session, request), OwnersOf(session));
        CloseADay(session, grass);
        var mounted = GC.GetTotalAllocatedBytes(precise: true) - before;

        // Years later: the dry grass of the whole map is full, and what withers goes to the soil.
        FillWhole(grass.Grass);
        before = GC.GetTotalAllocatedBytes(precise: true);
        CloseADay(session, grass);
        var surplus = GC.GetTotalAllocatedBytes(precise: true) - before;

        var added = mounted + surplus - ((long)BytesPerCell * Shape.CellCount);
        output.WriteLine($"added_bytes={added} of_them_surplus={surplus}");
        Assert.NotEqual(0, grass.OrganicMatter.TotalUnits);
        Assert.InRange(added, 0, BudgetBytes);
    }

    [Trait("Category", "Slow")]
    [Fact]
    public void ADayOfTheGrass_InAGameOfFourKilometres_FitsItsTime()
    {
        Assert.SkipUnless(
            typeof(GameSession).Assembly.GetCustomAttribute<DebuggableAttribute>()?.IsJITOptimizerDisabled != true,
            "The budget is of a Release build.");
        var (session, _) = Game();

        // The runtime promotes hot methods only after a pause without new compilations.
        for (var pass = 0; pass < WarmUpPasses; pass++)
        {
            TimeOfADay(session);
            TimeOfADay(session);
            Thread.Sleep(PromotionPause);
        }

        var times = Enumerable.Range(0, Rounds).Select(_ => TimeOfADay(session)).Order().ToArray();

        output.WriteLine($"median_ms={times[Rounds / 2]:F2} min_ms={times[0]:F2} max_ms={times[^1]:F2}");
        Assert.InRange(times[Rounds / 2], 0, BudgetMs);
    }

    // The dearest day: the grass of the whole map withers.
    private static double TimeOfADay(GameSession session)
    {
        var grass = session.Vegetation.Grass;
        var corner = new CellIndex(0);
        for (var at = 0; at < Shape.CellCount; at++)
        {
            var cell = new CellIndex(at);
            grass.Clear(cell);
            grass.Grow(cell, HerbaceousLayer.FullCover);
        }

        var start = Stopwatch.GetTimestamp();
        CloseADay(session, session.Vegetation);
        var elapsed = Stopwatch.GetElapsedTime(start).TotalMilliseconds;

        Assert.NotEqual(0, grass.DryAt(corner));

        return elapsed;
    }

    private static void CloseADay(GameSession session, SessionVegetation grass)
    {
        var step = 1_080;
        var date = session.Calendar.DateAt(step);
        var day = new DayAnnouncement(date, new Ratio(487, 80), SeasonChange: null, YearChange: null);
        var context = new StepContext(step, 60, date, date, step, day.NaturalDays, ClosesDay: true, day);
        foreach (var process in grass.Processes)
        {
            process.Run(in context);
        }
    }

    private static void FillWhole(HerbaceousLayer grass)
    {
        for (var at = 0; at < Shape.CellCount; at++)
        {
            var cell = new CellIndex(at);
            grass.Wither(cell, grass.CoverAt(cell));
            while (grass.DryAt(cell) < ushort.MaxValue)
            {
                grass.Grow(cell, HerbaceousLayer.FullCover);
                grass.Wither(cell, HerbaceousLayer.FullCover);
            }

            grass.Grow(cell, HerbaceousLayer.FullCover);
        }
    }

    private static SessionBase BaseOf(GameSession session, SessionRequest request) => new(
        request, SessionBase.TableOf<TheGrass.Simulation.Time.WorldTimeParameters>(request.Content).Get(0),
        session.Random, session.Purposes);

    private static CellOwners OwnersOf(GameSession session) => new(
        session.Terrain,
        session.World.SavableStates().OfType<ResourceState>().Single().Sites,
        session.Water.CellStates,
        session.Terraforming)
    {
        Roads = session.Roads,
    };

    // Two soils in every chunk, the dearest ground to remember, and a river that winds from north to south.
    private static (GameSession Session, SessionRequest Request) Game()
    {
        var levels = Enumerable.Repeat(Ground, Shape.CellCount).ToArray();
        var soils = Enumerable.Range(0, Shape.CellCount).Select(cell => (byte)(cell % 2)).ToArray();
        var fixture = SessionFixture.Request();
        var request = fixture with
        {
            Ports = fixture.Ports with { WaterSolver = (_, _, _) => new StillSolver() },
            Terrain = new InitialTerrain
            {
                Shape = Shape,
                SubstrateIds = ["silt", "clay"],
                Surface = levels,
                ReferenceSurface = levels,
                TopLayerSubstrate = soils,
                BottomSubstrate = soils,
                BottomTop = levels,
                Occupancy = new byte[Shape.CellCount],
                RiverInlets = [new CellIndex(1)],
                RiverOutlets = [new CellIndex(0), new CellIndex(2)],
            },
        };
        var session = GameSession.Build(request);
        var sheet = new int[Shape.CellCount];
        for (var z = 0; z < Side; z++)
        {
            var west = (Side / 2) + (int)(300 * Math.Sin(z / 150.0));
            Array.Fill(sheet, CellWaterStates.VisibleUnits(1), (z * Side) + west, 6);
        }

        session.Water.CellStates.Evaluate(new WaterSheet(1, sheet), AbsentCellMoisture.Instance);

        return (session, request);
    }

    /// <summary>For a game that runs no step: the twin of a map of 4 km takes hundreds of megabytes.</summary>
    private sealed class StillSolver : IWaterSolver
    {
        public void Load(WaterState state)
        {
        }

        public void BeginStep(long worldStep, WaterStepInput input, int substeps) => throw new NotSupportedException();

        public int Advance(int maxSubsteps) => throw new NotSupportedException();

        public bool TryTakeSummary(long worldStep, out WaterChunkSummary summary) => throw new NotSupportedException();

        public WaterChunkSummary WaitSummary(long worldStep) => throw new NotSupportedException();

        public void RequestSheet(long worldStep) => throw new NotSupportedException();

        public bool TryTakeSheet(out WaterSheet sheet) => throw new NotSupportedException();

        public WaterSheet WaitSheet(long worldStep) => throw new NotSupportedException();

        public WaterState ExportState() => throw new NotSupportedException();

        public void Dispose()
        {
        }
    }
}
