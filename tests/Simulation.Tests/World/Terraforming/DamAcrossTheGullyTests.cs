using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Tests.Session;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

// Story herramientas-de-trazado 088d, the crossing test (epic practice 5): a stone wall across the river holds the
// water back. Where the river runs, its level and its banks are read from the game, not written here, so that the
// test holds whatever flow data/ gives the river.
public sealed class DamAcrossTheGullyTests(ITestOutputHelper output)
{
    private const string Seed = "1";
    private const int CellMm = GridResolve.CellSizeMm;
    private const int WallHeight = 2 * Elevation.UnitsPerMetre;
    private const int UnitsPerMm = Elevation.UnitsPerMetre / 1_000;
    private const int StepsBetweenSheets = 30;

    // [PREGUNTA: aplicada la recomendada — the water has settled when no level moves more than this over this many
    // sheets in a row, looked at from a minimum of steps on and within a day]
    private const int SettledMm = 1;
    private const int SettledSheets = 4;
    private const int MinSteps = 360;

    // The river is taken as filled when its wet surface grows by less than one part in this between two sheets.
    private const int FilledGrowth = 200;

    // How far each end of the wall is from the river, in cells along each axis.
    private const int HalfWall = 20;
    private const int Margin = 2 * HalfWall;

    // Off the centres, so that an oblique line does not run through the corners of its cells.
    private const int OffCentreMm = CellMm / 4;

    // The tolerance of the level of a sheet (hydrology, CA-01b), in millimetres.
    private const int LevelToleranceMm = 3;

    // Both walls against the same river without one: they are three games of the same seed, run side by side.
    [Trait("Category", "Slow")]
    [Fact]
    public void AStoneWallAcrossTheRiver_HoldsTheWaterBackWithoutPassingItsCrown()
    {
        RiverGame free = null!, straight = null!, oblique = null!;
        Parallel.Invoke(() => free = new RiverGame(), () => straight = new RiverGame(), () => oblique = new RiverGame());
        var dams = new[] { new Dam(straight, isOblique: false), new Dam(oblique, isOblique: true) };
        SessionFixture.Run(free.Session, 1);

        var isSettled = false;
        for (var steps = StepsBetweenSheets;
            !isSettled && steps <= free.Session.Calendar.StepsPerDay;
            steps += StepsBetweenSheets)
        {
            Parallel.Invoke(free.RunToSheet, straight.RunToSheet, oblique.RunToSheet);
            foreach (var dam in dams)
            {
                output.WriteLine($"step {steps}: {dam.Watch(free)}");
            }

            isSettled = steps >= MinSteps && dams.All(dam => dam.IsSettled);
        }

        Assert.True(isSettled, "the water does not settle in a day");
        Assert.All(dams, dam => dam.AssertHolds(free));
    }

    private sealed class Dam
    {
        private readonly RiverGame _game;
        private readonly CellIndex[] _wall;
        private CellIndex[] _upstream;
        private CellIndex[] _downstream;
        private bool _isFlowKnown;
        private readonly int _crownMm;
        private readonly List<int[]> _levels = [];
        private int _deepestInTheWall;
        private int _highest;
        private int _largestDrop;

        public Dam(RiverGame game, bool isOblique)
        {
            _game = game;
            var site = game.FindSite(isOblique);
            (_upstream, _downstream) = game.Sides(site);
            var line = Assert.Single(game.Raise(site).Walls);
            _wall = [.. line.Cells];
            _crownMm = line.FlatCrown!.Value.Units / UnitsPerMm;
        }

        /// <summary>Whether neither side of the wall, nor the river without it, has moved over the last sheets.</summary>
        public bool IsSettled
        {
            get
            {
                var last = _levels.TakeLast(SettledSheets + 1).ToList();
                return last.Count > SettledSheets && Enumerable.Range(0, last[0].Length)
                    .All(at => last.Max(levels => levels[at]) - last.Min(levels => levels[at]) <= SettledMm);
            }
        }

        public string Watch(RiverGame free)
        {
            // The river is too flat to tell where it comes from by its level: the wall has just cut it, so the water
            // piles up on that side and runs off on the other.
            if (!_isFlowKnown && _game.Level(_downstream) > _game.Level(_upstream))
            {
                (_upstream, _downstream) = (_downstream, _upstream);
            }

            _isFlowKnown = true;
            var (above, below) = (_game.Level(_upstream), _game.Level(_downstream));
            var (freeAbove, freeBelow) = (free.Level(_upstream), free.Level(_downstream));
            _levels.Add([above, below, freeAbove, freeBelow]);
            _highest = Math.Max(_highest, above);
            _largestDrop = Math.Max(_largestDrop, above - below);
            _deepestInTheWall = Math.Max(_deepestInTheWall, _wall.Max(_game.DepthMm));
            return $"above {above} (without a wall {freeAbove}), below {below} "
                + $"(without a wall {freeBelow}), crown {_crownMm}, in the wall {_deepestInTheWall}";
        }

        public void AssertHolds(RiverGame free)
        {
            Assert.True(_game.Level(_upstream) > free.Level(_upstream) + LevelToleranceMm, "the wall holds nothing back");
            Assert.True(_highest <= _crownMm + LevelToleranceMm, "the water stands over the crown");

            // Whatever goes through the wall, on a diagonal too, goes through one of its cells.
            Assert.Equal(0, _deepestInTheWall);
            Assert.True(_largestDrop >= free.VisibleMm, "the water is as high below the wall as above it");
        }
    }

    private readonly record struct Site(CellIndex River, Mm2 From, Mm2 To);

    private sealed class RiverGame
    {
        private readonly PublishedStockpileWater _depths;
        private readonly GridShape _shape;

        public RiverGame()
        {
            var content = SessionFixture.Content;
            var size = SessionBase.TableOf<MapGenerationData>(content).Get(0).River.MapSizeM;
            var core = SessionBase.TableOf<WaterCoreParameters>(content).Get(0);
            Session = SessionCreation.Create(new NewGameRequest(content, Seed, size, core.ReadDelaySteps)).Session!;
            _shape = Session.Terrain.Shape;
            _depths = new PublishedStockpileWater(Session.Water.Publication);
            var hydrology = SessionBase.TableOf<HydrologyParameters>(content).Get(0);
            VisibleMm = (int)Math.Round(hydrology.Surface.VisibleMinDepthM * 1_000);
            FillTheRiver();
        }

        public GameSession Session { get; }

        /// <summary>The depth water starts to be seen at.</summary>
        public int VisibleMm { get; }

        public int DepthMm(CellIndex cell) => _depths.DepthMm(cell);

        private int WetCells() => Enumerable.Range(0, _shape.CellCount).Count(cell => IsWet(new CellIndex(cell)));

        // The highest water of some cells, in millimetres of elevation; the ground where they are dry.
        public int Level(IEnumerable<CellIndex> cells) =>
            cells.Max(cell => (Session.Terrain.Surface(cell).Units / UnitsPerMm) + DepthMm(cell));

        public void RunToSheet()
        {
            Session.Water.Publication.RequestSheet();
            SessionFixture.Run(Session, StepsBetweenSheets);
        }

        // The first cell where a wall of this kind parts the river in two and stands on dry ground at both ends.
        public Site FindSite(bool isOblique)
        {
            (int X, int Z)[] ways = isOblique ? [(1, 1), (1, -1)] : [(1, 0), (0, 1)];
            var sites =
                from cell in Enumerable.Range(0, _shape.CellCount)
                where IsAwayFromTheEdges(cell) && IsWet(new CellIndex(cell))
                from way in ways
                where Crosses(cell, way)
                select new Site(new CellIndex(cell), Off(cell, way, -HalfWall), Off(cell, way, HalfWall));
            return sites.First(site => Sides(site) is { One.Length: > 0, Other.Length: > 0 });
        }

        public ConfirmWorkOrderCommand Raise(Site site)
        {
            var content = SessionFixture.Content;
            var substrates = SessionBase.TableOf<Substrate>(content);
            var ids = Session.Terrain.SubstrateIds;
            var evaluator = new TerraformingPlanEvaluator(
                new SubstrateCatalogue([.. ids.Select(id => substrates.Get(substrates.IdOf(id)))], ids));
            var materials = SessionBase.TableOf<TerraformingParameters>(content).Get(0).WallMaterials;
            var stone = Enumerable.Range(0, materials.Count).Single(at => materials[at].ResourceId == "stone");
            var plan = new TerraformingPlan(
                TerraformingAction.FreeWall, TerraformingForm.Line, [new([site.From, site.To], CellMm, 0)], stone, WallHeight);
            var command = evaluator.CommandOf(plan, new StateReaders(Session.Terrain), default);
            Session.Commands.SinkForSystem(SessionFixture.Creation).Emit(command);
            SessionFixture.Run(Session, 1);
            Assert.True(Session.Terraforming.Orders.TryGetState(new WorkOrderId(1), out _), "the order was rejected");
            return command;
        }

        // The wet cells beside the wall, split by which of them the water joins nearby without going through it.
        public (CellIndex[] One, CellIndex[] Other) Sides(Site site)
        {
            var river = site.River;
            var wall = GridResolve.PolylineCells([site.From, site.To], _shape.WidthCells, _shape.HeightCells)
                .Select(_shape.IndexOf).ToHashSet();
            var beside = wall.Where(cell => IsWet(cell) && Near(cell, river)).SelectMany(Neighbours)
                .Where(cell => IsWet(cell) && !wall.Contains(cell)).Distinct().OrderBy(cell => cell.Value).ToList();
            var seen = new HashSet<CellIndex> { beside[0] };
            var open = new Queue<CellIndex>(seen);
            while (open.TryDequeue(out var cell))
            {
                foreach (var next in Neighbours(cell).Where(next => IsWet(next) && !wall.Contains(next) && Near(next, river)))
                {
                    if (seen.Add(next))
                    {
                        open.Enqueue(next);
                    }
                }
            }

            return ([.. beside.Where(seen.Contains)], [.. beside.Where(cell => !seen.Contains(cell))]);
        }

        private void FillTheRiver()
        {
            var wet = -1;
            for (var sheet = 0; sheet < Session.Calendar.StepsPerDay / StepsBetweenSheets; sheet++)
            {
                RunToSheet();
                var now = WetCells();
                if (now > 0 && (long)(now - wet) * FilledGrowth < now)
                {
                    return;
                }

                wet = now;
            }
        }

        // Only the run of water of the cell itself is on the line, and the crown over an end is not too high for it.
        private bool Crosses(int cell, (int X, int Z) way)
        {
            var line = Enumerable.Range(-HalfWall, (2 * HalfWall) + 1).Select(step => At(cell, way, step)).ToList();
            var wet = line.Select((at, step) => (at, step)).Where(entry => IsWet(entry.at)).Select(entry => entry.step).ToList();
            var bed = line.Min(at => Session.Terrain.Surface(at).Units);
            return wet[^1] - wet[0] == wet.Count - 1
                && wet[0] > HalfWall / 2 && wet[^1] < HalfWall * 3 / 2
                && Session.Terrain.Surface(line[0]).Units - bed < Elevation.UnitsPerMetre;
        }

        private bool IsWet(CellIndex cell) => DepthMm(cell) >= VisibleMm;

        private CellIndex At(int cell, (int X, int Z) way, int steps) =>
            new(cell + (steps * way.X) + (steps * way.Z * _shape.WidthCells));

        private Mm2 Off(int cell, (int X, int Z) way, int steps)
        {
            var at = _shape.CellAt(At(cell, way, steps));
            return new((at.X * CellMm) + (CellMm / 2) + OffCentreMm, (at.Z * CellMm) + (CellMm / 2));
        }

        private bool IsAwayFromTheEdges(int cell)
        {
            var (x, z) = (cell % _shape.WidthCells, cell / _shape.WidthCells);
            return x >= Margin && z >= Margin && x < _shape.WidthCells - Margin && z < _shape.HeightCells - Margin;
        }

        private bool Near(CellIndex cell, CellIndex river)
        {
            var (a, b) = (_shape.CellAt(cell), _shape.CellAt(river));
            return Math.Abs(a.X - b.X) <= HalfWall && Math.Abs(a.Z - b.Z) <= HalfWall;
        }

        private IEnumerable<CellIndex> Neighbours(CellIndex cell) =>
            [new(cell.Value - _shape.WidthCells), new(cell.Value - 1), new(cell.Value + 1), new(cell.Value + _shape.WidthCells)];
    }

    // The wall is armed from the ground of the game: the command reads nothing else.
    private sealed class StateReaders(ITerrainReader terrain) : IWorldReaders
    {
        public IRoadNetworkReader Roads => throw new NotSupportedException("A wall reads no roads.");

        public ITerrainReader Terrain => terrain;
    }
}
