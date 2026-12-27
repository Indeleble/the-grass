using System;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Commands;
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

// Story herramientas-de-trazado 088e, the crossing test (epic practice 5): a trench with a cut under water stays
// unfinished for ever; cancelling it frees its cells. It characterises what the owner already does.
public sealed class CancelTrenchFromTheRiverTests(ITestOutputHelper output)
{
    private const string Seed = "1";
    private const int CellMm = GridResolve.CellSizeMm;
    private const int TrenchWidthMm = 2_000;
    private const int Depth = Elevation.UnitsPerMetre / 2;
    private const int StepsBetweenSheets = 30;

    // The river is taken as filled when its wet surface grows by less than one part in this between two sheets.
    private const int FilledGrowth = 200;

    // How often the segments of the order are looked at, and how many times at most.
    private const int StepsBetweenLooks = 10;
    private const int Looks = 60;
    private const int Margin = 48;

    [Trait("Category", "Slow")]
    [Fact]
    public void Cancel_ATrenchOfTwoStrokesWithOneUnderWater_FreesItsCells()
    {
        var game = new WetGame(output);
        var (river, inland) = game.RiverAndBank();
        var plan = new TerraformingPlan(
            TerraformingAction.Excavate,
            TerraformingForm.Line,
            [
                [game.Centre(river, 0, inland), game.Centre(river, 4, inland)],
                [game.Centre(river, 24, inland), game.Centre(river, 36, inland)],
            ],
            TrenchWidthMm,
            Depth);
        var command = game.Arm(plan);
        Assert.True(game.Submit(command).Applied);
        var order = new WorkOrderId(1);
        game.RunUntilTheWorksStop(order);

        // One stroke is finished and the other is not.
        var segments = game.Session.Terraforming.Orders.Segments.Of(order).ToArray();
        var ashore = segments.Where(id => game.IsBeyond(id, river, inland, cells: 20)).ToArray();
        Assert.NotEmpty(ashore);
        Assert.All(ashore, id => Assert.Equal(SegmentState.Finished, game.StateOf(id)));
        Assert.Contains(segments.Except(ashore), id => game.StateOf(id) != SegmentState.Finished);
        Assert.Equal(WorkOrderRejections.OverlapsWorkOrder, game.Submit(game.Arm(plan)).Reason);

        Assert.True(game.Submit(new CancelWorkOrderCommand(order)).Applied);
        game.RunUntilTheWorksStop(order);

        Assert.True(game.Session.Terraforming.Orders.TryGetState(order, out var state));
        Assert.Equal(WorkOrderState.Cancelled, state);
        Assert.All(command.Area, target =>
            Assert.False(game.Session.Terraforming.Orders.TryGetUnfinishedAt(target.Cell, out _)));
        Assert.True(game.Submit(game.Arm(plan)).Applied);
    }

    private sealed class WetGame
    {
        private readonly PublishedStockpileWater _depths;
        private readonly TerraformingPlanEvaluator _evaluator;
        private readonly int _visibleMm;
        private readonly GridShape _shape;

        private readonly ITestOutputHelper _output;

        public WetGame(ITestOutputHelper output)
        {
            _output = output;
            var content = SessionFixture.Content;
            var size = SessionBase.TableOf<MapGenerationData>(content).Get(0).River.MapSizeM;
            var core = SessionBase.TableOf<WaterCoreParameters>(content).Get(0);
            Session = SessionCreation.Create(new NewGameRequest(content, Seed, size, core.ReadDelaySteps)).Session!;
            _shape = Session.Terrain.Shape;
            _depths = new PublishedStockpileWater(Session.Water.Publication);
            var hydrology = SessionBase.TableOf<HydrologyParameters>(content).Get(0);
            _visibleMm = (int)Math.Round(hydrology.Surface.VisibleMinDepthM * 1_000);
            var substrates = SessionBase.TableOf<Substrate>(content);
            var ids = Session.Terrain.SubstrateIds;
            _evaluator = new TerraformingPlanEvaluator(
                new SubstrateCatalogue([.. ids.Select(id => substrates.Get(substrates.IdOf(id)))], ids));
            FillTheRiver();
        }

        public GameSession Session { get; }

        // The deepest water away from the edges and the direction along x that leaves it soonest.
        public (CellIndex River, int Inland) RiverAndBank()
        {
            var river = Enumerable.Range(0, _shape.CellCount).Select(cell => new CellIndex(cell))
                .Where(IsAwayFromTheEdges)
                .MaxBy(_depths.DepthMm);
            Assert.True(_depths.DepthMm(river) >= _visibleMm, "the river has no visible water away from the edges");
            return (river, DryAfter(river, 1) <= DryAfter(river, -1) ? 1 : -1);
        }

        // The first stroke starts in the water; the second is that many cells inland.
        public Mm2 Centre(CellIndex from, int cells, int inland) => new(
            (((from.Value % _shape.WidthCells) + (cells * inland)) * CellMm) + (CellMm / 2),
            (from.Value / _shape.WidthCells * CellMm) + (CellMm / 2));

        public ConfirmWorkOrderCommand Arm(TerraformingPlan plan) =>
            _evaluator.CommandOf(plan, new StateReaders(Session.Terrain), default);

        public CommandOutcome Submit<TCommand>(in TCommand command)
            where TCommand : struct
        {
            var ticket = Session.PlayerInbox.Submit(in command);
            SessionFixture.Run(Session, 1);
            Assert.True(Session.Commands.Outcomes.TryGet(ticket, out var outcome));
            return outcome;
        }

        public SegmentState StateOf(SegmentId id)
        {
            Assert.True(Session.Terraforming.Orders.Segments.TryGet(id, out var segment));
            return segment.State;
        }

        /// <summary>Whether all the segment lies more than that many cells inland of the river cell.</summary>
        public bool IsBeyond(SegmentId segment, CellIndex river, int inland, int cells) =>
            Session.Terraforming.Orders.Segments.CellsOf(segment).ToArray().All(target =>
                ((target.Cell.Value % _shape.WidthCells) - (river.Value % _shape.WidthCells)) * inland > cells);

        /// <summary>Runs until two looks in a row find the segments of the order the same.</summary>
        public void RunUntilTheWorksStop(WorkOrderId order)
        {
            SegmentState[] last = [];
            for (var look = 0; look < Looks; look++)
            {
                SessionFixture.Run(Session, StepsBetweenLooks);
                var now = Session.Terraforming.Orders.Segments.Of(order).ToArray().Select(StateOf).ToArray();
                if (now.SequenceEqual(last))
                {
                    break;
                }

                last = now;
            }

            _output.WriteLine($"step {Session.World.StepCount}: {string.Join(" ", last)}");
        }

        private void FillTheRiver()
        {
            var wet = -1;
            for (var sheet = 0; sheet < Session.Calendar.StepsPerDay / StepsBetweenSheets; sheet++)
            {
                Session.Water.Publication.RequestSheet();
                SessionFixture.Run(Session, StepsBetweenSheets);
                var now = Enumerable.Range(0, _shape.CellCount)
                    .Count(cell => _depths.DepthMm(new CellIndex(cell)) >= _visibleMm);
                _output.WriteLine($"step {Session.World.StepCount}: {now} wet cells");
                if (now > 0 && (long)(now - wet) * FilledGrowth < now)
                {
                    return;
                }

                wet = now;
            }
        }

        private int DryAfter(CellIndex from, int step)
        {
            var cells = 0;
            var x = from.Value % _shape.WidthCells;
            while (x + (cells * step) is var at && at >= 0 && at < _shape.WidthCells
                && _depths.DepthMm(new CellIndex(from.Value + (cells * step))) >= _visibleMm)
            {
                cells++;
            }

            return x + (cells * step) is >= 0 && x + (cells * step) < _shape.WidthCells ? cells : int.MaxValue;
        }

        private bool IsAwayFromTheEdges(CellIndex cell)
        {
            var (x, z) = (cell.Value % _shape.WidthCells, cell.Value / _shape.WidthCells);
            return x >= Margin && z >= Margin && x < _shape.WidthCells - Margin && z < _shape.HeightCells - Margin;
        }
    }

    private sealed class StateReaders(ITerrainReader terrain) : IWorldReaders
    {
        public IRoadNetworkReader Roads => throw new NotSupportedException("A trench reads no roads.");

        public ITerrainReader Terrain => terrain;
    }
}
