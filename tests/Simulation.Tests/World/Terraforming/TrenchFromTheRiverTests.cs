using System;
using System.Collections.Generic;
using System.Linq;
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

// Story herramientas-de-trazado 087, the crossing test (epic practice 5; risk (a) of the plan of H3): a trench dug
// from the river lets the water in. The bank, the level of the water and the depth are read from the game, not
// written here, so that the test holds whatever flow data/ gives the river.
public sealed class TrenchFromTheRiverTests(ITestOutputHelper output)
{
    private const string Seed = "1";
    private const int Metre = Elevation.UnitsPerMetre;
    private const int CellMm = GridResolve.CellSizeMm;
    private const int TrenchWidthMm = 2_000;
    private const int TrenchCells = 20_000 / CellMm;
    private const int BottomUnderTheWater = Metre / 2;
    private const int DepthStep = Metre / 4;
    private const int ElevationUnitsPerMm = Metre / 1_000;
    private const int WaterUnitsPerMm = (int)WaterKernelCoefficients.UnitsPerElevationUnit * ElevationUnitsPerMm;

    // How often the water is read while the river fills and while the trench is watched.
    private const int StepsBetweenReadings = 30;

    // The river is taken as filled when its wet surface grows by less than one part in this between two readings.
    private const int FilledGrowth = 200;

    // Room on the map past the end of the trench, and from its edges, where the river comes in and goes out.
    private const int Margin = TrenchCells + 4;

    [Trait("Category", "Slow")]
    [Fact]
    public void ATrenchDugFromTheLastDryCellOfTheBank_HasVisibleWaterAtItsFarEndWithinADay()
    {
        var game = new RiverGame(output);
        game.FillTheRiver();
        var (bank, wet, outward) = game.Bank();
        var waterLevel = game.Bed(wet) + (game.DepthMm(wet) * ElevationUnitsPerMm);
        var depth = DepthFor(game.Bed(bank), waterLevel);
        var plan = new TerraformingPlan(
            TerraformingAction.Excavate,
            TerraformingForm.Line,
            [new([game.Centre(bank), game.Centre(game.Step(bank, outward, TrenchCells))], TrenchWidthMm, depth)]);

        var command = game.Confirm(plan);
        var far = command.Area.MaxBy(target => game.Distance(bank, target.Cell)).Cell;
        output.WriteLine(
            $"bank {bank.Value} bed {game.Bed(bank)}; river cell {wet.Value} bed {game.Bed(wet)} water level "
            + $"{waterLevel}; depth {depth}; bottom {command.Area[0].Target.Units}; far cell {far.Value}");
        var steps = game.StepsUntilWet(far);

        output.WriteLine(steps is { } taken ? $"water at the far end after {taken} steps" : "no water at the far end");
        game.Report(bank, wet, command);
        Assert.NotNull(steps);
    }

    // Rounded up to the step, so that the bottom is at least that far under the water.
    private static int DepthFor(int ground, int waterLevel)
    {
        var least = ground - (waterLevel - BottomUnderTheWater);
        return (least + DepthStep - 1) / DepthStep * DepthStep;
    }

    private sealed class RiverGame
    {
        private readonly ITestOutputHelper _output;
        private readonly GameSession _session;
        private readonly TerraformingPlanEvaluator _evaluator;
        private readonly int _visibleMm;
        private readonly GridShape _shape;

        // Read from the solver, not from a sheet: a game asks for its own while a pile is in the water, and another
        // request shifts their step until one is on its way when the day closes.
        private IWaterSolver? _solver;
        private WaterState _water;

        public RiverGame(ITestOutputHelper output)
        {
            _output = output;
            var content = SessionFixture.Content;
            var size = SessionBase.TableOf<MapGenerationData>(content).Get(0).River.MapSizeM;
            var core = SessionBase.TableOf<WaterCoreParameters>(content).Get(0);
            var request = new NewGameRequest(content, Seed, size, core.ReadDelaySteps)
            {
                WaterSolver = (shape, bed, parameters) =>
                    _solver = new SessionPorts().WaterSolver(shape, bed, parameters),
            };
            _session = SessionCreation.Create(request).Session!;
            _shape = _session.Terrain.Shape;
            _water = _solver!.ExportState();
            var hydrology = SessionBase.TableOf<HydrologyParameters>(content).Get(0);
            _visibleMm = (int)Math.Round(hydrology.Surface.VisibleMinDepthM * 1_000);
            var substrates = SessionBase.TableOf<Substrate>(content);
            var ids = _session.Terrain.SubstrateIds;
            _evaluator = new TerraformingPlanEvaluator(
                new SubstrateCatalogue([.. ids.Select(id => substrates.Get(substrates.IdOf(id)))], ids));
        }

        public int Bed(CellIndex cell) => _session.Terrain.Surface(cell).Units;

        public int DepthMm(CellIndex cell) => _water.WaterAt(cell) / WaterUnitsPerMm;

        public Mm2 Centre(CellIndex cell) => new(
            (cell.Value % _shape.WidthCells * CellMm) + (CellMm / 2),
            (cell.Value / _shape.WidthCells * CellMm) + (CellMm / 2));

        public CellIndex Step(CellIndex cell, (int X, int Z) direction, int cells) =>
            new(cell.Value + (direction.Z * cells * _shape.WidthCells) + (direction.X * cells));

        public int Distance(CellIndex from, CellIndex to) =>
            Math.Abs((from.Value % _shape.WidthCells) - (to.Value % _shape.WidthCells))
            + Math.Abs((from.Value / _shape.WidthCells) - (to.Value / _shape.WidthCells));

        // Until the wet surface of the river grows less than a part in FilledGrowth between two readings, at most a day.
        public void FillTheRiver()
        {
            var wet = -1;
            for (var reading = 0; reading < _session.Calendar.StepsPerDay / StepsBetweenReadings; reading++)
            {
                var now = WetCells();
                _output.WriteLine($"step {_session.World.StepCount}: {now} wet cells");
                if (now > 0 && (long)(now - wet) * FilledGrowth < now)
                {
                    return;
                }

                wet = now;
            }
        }

        // From the deepest water away from the edges on, the first dry cell of the nearest bank whose trench does not
        // meet the river again: the stretch under water would wait uncut and part the far end from the river.
        public (CellIndex Bank, CellIndex Wet, (int X, int Z) Outward) Bank()
        {
            var river = Enumerable.Range(0, _shape.CellCount).Select(cell => new CellIndex(cell))
                .Where(cell => IsAwayFromTheEdges(cell) && DepthMm(cell) >= _visibleMm)
                .OrderByDescending(DepthMm)
                .ToList();
            Assert.True(river.Count > 0, "the river has no visible water away from the edges");

            (int X, int Z)[] axes = [(1, 0), (-1, 0), (0, 1), (0, -1)];
            var found = river
                .Select(cell => axes.Select(axis => (Cell: FirstDry(cell, axis), Axis: axis))
                    .Where(candidate => candidate.Cell is { } bank && IsDryAlongTheTrench(bank, candidate.Axis))
                    .OrderBy(candidate => Distance(cell, candidate.Cell!.Value))
                    .FirstOrDefault())
                .FirstOrDefault(candidate => candidate.Cell is not null);
            Assert.True(found.Cell is not null, "every trench from the river meets it again or the edge of the map");
            var (bank, outward) = (found.Cell!.Value, found.Axis);

            return (bank, Step(bank, (-outward.X, -outward.Z), 1), outward);
        }

        private bool IsDryAlongTheTrench(CellIndex bank, (int X, int Z) outward) =>
            Enumerable.Range(0, TrenchCells + 1).All(cells => DepthMm(Step(bank, outward, cells)) < _visibleMm);

        public ConfirmWorkOrderCommand Confirm(TerraformingPlan plan)
        {
            // Armed without a preview, so only the state is checked, as for the command of a mod.
            var command = _evaluator.CommandOf(plan, new StateReaders(_session.Terrain), default);
            _session.Commands.SinkForSystem(SessionFixture.Creation).Emit(command);
            SessionFixture.Run(_session, 1);
            Assert.True(_session.Terraforming.Orders.TryGetState(new WorkOrderId(1), out _), "the order was rejected");
            return command;
        }

        public int? StepsUntilWet(CellIndex cell)
        {
            var start = _session.World.StepCount;
            while (_session.World.StepCount - start < _session.Calendar.StepsPerDay)
            {
                WetCells();
                if (DepthMm(cell) >= _visibleMm)
                {
                    return (int)(_session.World.StepCount - start);
                }
            }

            return null;
        }

        public void Report(CellIndex bank, CellIndex wet, ConfirmWorkOrderCommand command)
        {
            var asked = command.Area.Select(target => target.Cell).ToHashSet();
            var ring = asked.SelectMany(Neighbours).Where(cell => !asked.Contains(cell)).Distinct()
                .OrderBy(cell => cell.Value).ToList();
            _output.WriteLine($"now: bank bed {Bed(bank)} water {DepthMm(bank)} mm; river cell bed {Bed(wet)}");
            _output.WriteLine("first ring of batters: " + string.Join(", ", ring.Select(cell =>
                $"{cell.Value} bed {Bed(cell)} water {DepthMm(cell)} mm")));
            var orders = _session.Terraforming.Orders;
            var segments = orders.Segments.Of(new WorkOrderId(1)).ToArray();
            foreach (var id in segments)
            {
                orders.Segments.TryGet(id, out var segment);
                var cells = orders.Segments.CellsOf(id).ToArray().Select(target => target.Cell.Value);
                _output.WriteLine($"segment {id.Value} {segment.Task} {segment.State}: {string.Join(" ", cells)}");
            }

            var uncut = command.Area.Where(target => Bed(target.Cell) > target.Target.Units).Select(target => target.Cell.Value);
            _output.WriteLine($"cells of the trench left uncut: {string.Join(" ", uncut)}");
        }

        private IEnumerable<CellIndex> Neighbours(CellIndex cell)
        {
            var (x, z) = (cell.Value % _shape.WidthCells, cell.Value / _shape.WidthCells);
            return new[] { (x + 1, z), (x - 1, z), (x, z + 1), (x, z - 1) }
                .Where(at => at.Item1 >= 0 && at.Item2 >= 0 && at.Item1 < _shape.WidthCells && at.Item2 < _shape.HeightCells)
                .Select(at => new CellIndex((at.Item2 * _shape.WidthCells) + at.Item1));
        }

        // Null when the water runs to the edge of the map along this axis: there is no bank that way.
        private CellIndex? FirstDry(CellIndex from, (int X, int Z) axis)
        {
            var cell = from;
            while (DepthMm(cell) >= _visibleMm)
            {
                var (x, z) = (cell.Value % _shape.WidthCells + axis.X, cell.Value / _shape.WidthCells + axis.Z);
                if (x < 0 || z < 0 || x >= _shape.WidthCells || z >= _shape.HeightCells)
                {
                    return null;
                }

                cell = Step(cell, axis, 1);
            }

            return cell;
        }

        private bool IsAwayFromTheEdges(CellIndex cell)
        {
            var (x, z) = (cell.Value % _shape.WidthCells, cell.Value / _shape.WidthCells);
            return x >= Margin * 2 && z >= Margin * 2
                && x < _shape.WidthCells - (Margin * 2) && z < _shape.HeightCells - (Margin * 2);
        }

        // Runs to the next reading and counts the cells with visible water in it.
        private int WetCells()
        {
            SessionFixture.Run(_session, StepsBetweenReadings);
            _water = _solver!.ExportState();
            return Enumerable.Range(0, _shape.CellCount).Count(cell => DepthMm(new CellIndex(cell)) >= _visibleMm);
        }
    }

    // The trench is armed from the ground of the game: the command reads nothing else.
    private sealed class StateReaders(ITerrainReader terrain) : IWorldReaders
    {
        public IRoadNetworkReader Roads => throw new NotSupportedException("A trench reads no roads.");

        public ITerrainReader Terrain => terrain;
    }
}
