using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Content;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Tests.Content;
using TheGrass.Simulation.Tests.Session;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story caminos 043, finding PJ-11: a footbridge on a hillside as the player gets it. The plans of the tool, whose ends
// start over the ground as the data of the drawing tools say, go through the commands of the session, and the deck is
// measured where it is drawn.
public sealed class FootbridgeAsDrawnTests
{
    private const int DeckMm = 8_000;
    private const int AccessMm = 16_000;
    private const int StepsToShape = 30;

    // The tolerance of story 042b, in metres, and the millimetre that lengths along a deck are rounded to.
    private const double Tolerance = 0.05;
    private const double Rounding = 0.001;

    // Just under the steepest deck. The bank of the earth that bears it falls less than the deck over its first cell, so
    // that the earth is lowered to fit under it.
    private const int SteepestFall = 2_600;
    private const double SteepestTolerance = 0.08;

    // Any: it is only the top of the mesh that is read.
    private static readonly FootbridgeShape Shape = new(150, 300);

    private static readonly double EndHeightM =
        BaseGameContent.DrawingTool(BaseGameContent.LoadWithPresentation(DataFolderTests.Find())).DefaultFootbridgeEndHeightM;

    // At a cell centre, on a side, on a corner and off the grid.
    private static readonly Mm2[] Ends = [new(25_000, 33_000), new(24_000, 33_000), new(24_000, 32_000), new(24_300, 33_900)];

    // Thousandths of the length each way: east, south, at 30 and at 45 degrees.
    private static readonly Mm2[] Ways = [new(1_000, 0), new(0, 1_000), new(866, 500), new(707, 707)];

    // Tenths of a millimetre in a metre.
    public static TheoryData<int> Falls => [1_000, 2_000, SteepestFall];

    private static readonly bool[] Either = [false, true];

    // The road of the higher end straight up the slope, which goes on behind it, and that of the lower end.
    [Theory]
    [MemberData(nameof(Falls))]
    public void OnAHillside_TheGroundReachesTheDrawnDeck(int fall) => AssertNone(
        from end in Ends
        from way in Ways
        from isLowerFirst in Either
        from isFirstDone in Either
        from fault in FaultsOf(new(end, way, new(fall, fall)), isLowerFirst, isFirstDone)
        select $"{end} to {way}, lower first {isLowerFirst}, done {isFirstDone}: {fault}");

    // The edge of a bank: behind the higher end the ground rises half as much as the deck does.
    [Theory]
    [InlineData(1_000)]
    [InlineData(2_000)]
    public void OverTheEdgeOfABank_TheGroundReachesTheDrawnDeck(int fall) => AssertNone(
        from end in Ends
        from way in Ways
        from fault in FaultsOf(new(end, way, new(fall, fall / 2)), isLowerFirst: false, isFirstDone: true)
        select $"{end} to {way}: {fault}");

    private static IEnumerable<string> FaultsOf(DrawnFootbridge drawn, bool isLowerFirst, bool isFirstDone)
    {
        // On the steepest slope a road down it never comes to the ground, and the order says so.
        var hasLower = drawn.Slope.FallPerM < SteepestFall;
        if (hasLower && isLowerFirst)
        {
            drawn.BuildAccess(isLower: true);
            drawn.Run(isFirstDone ? StepsToShape : 0);
        }

        drawn.BuildAccess(isLower: false);
        drawn.Run(isFirstDone ? StepsToShape : 0);
        if (hasLower && !isLowerFirst)
        {
            drawn.BuildAccess(isLower: true);
        }

        drawn.Run(StepsToShape);

        return drawn.Faults(hasLower);
    }

    private static void AssertNone(IEnumerable<string> faults)
    {
        var found = faults.ToList();

        Assert.True(found.Count == 0, $"{found.Count} faults:\n{string.Join('\n', found.Take(5))}");
    }

    // In tenths of a millimetre in a metre: under the deck and on, and behind its higher end.
    private readonly record struct Slope(int FallPerM, int BehindPerM)
    {
        public int LiftAt(long along) => (int)(-along * (along < 0 ? BehindPerM : FallPerM) / 1_000);
    }

    // A slope that falls the way its footbridge goes, and the footbridge the tool lays on it.
    private sealed class DrawnFootbridge
    {
        private readonly GameSession _session;
        private readonly RoadPlanAssembler _assembler;
        private readonly GroundSurface _ground;
        private readonly Mm2 _end;
        private readonly Mm2 _far;
        private readonly Mm2 _way;
        private readonly RoadSection _deck;

        public DrawnFootbridge(Mm2 end, Mm2 way, Slope slope)
        {
            (_end, _way, _far, Slope) = (end, way, At(end, way, DeckMm), slope);
            _session = GameSession.Build(SessionFixture.RequestOverRelief((x, z) =>
                slope.LiftAt((((x - end.X) * (long)way.X) + ((z - end.Z) * (long)way.Z)) / 1_000)));
            _ground = new(_session.Terrain);
            var rules = _session.Roads.Rules;
            var deckType = Enumerable.Range(0, rules.Types.Length).Single(type => rules.Types[type].IsFootbridge);
            var dirt = Enumerable.Range(0, rules.Types.Length).First(type => type != deckType);
            _assembler = new(rules.Types[dirt].MinWidthMm, dirt, ((IRoadRulesReader)rules).StrokeLimitsOf(dirt))
            {
                Footbridge = new(deckType, rules.Types[deckType].MinWidthMm),
            };
            var drawing = FootbridgeDrawing.Over(() => true, EndHeightM, point => (float)GroundAt(point));
            Send(new PlanStroke([end, _far])
            {
                Footbridge = new(drawing.EndHeightMm, drawing.EndHeightMm, drawing.GroundTenthMm),
            });
            _deck = _session.Roads.Network.Section(_session.Roads.Network.SectionIds.ToArray().Max());
        }

        public Slope Slope { get; }

        public void Run(int steps) => SessionFixture.Run(_session, steps);

        public void BuildAccess(bool isLower)
        {
            var (node, from, lengthMm) = isLower ? (_deck.End, _far, AccessMm) : (_deck.Start, _end, -AccessMm);

            Send(new PlanStroke([from, At(from, _way, lengthMm)], [new(AnchorKind.Node, node.Value), default], [default]));
        }

        public IEnumerable<string> Faults(bool hasLower)
        {
            var (near, far) = DrawnEnds();
            var (atHigher, atLower) = (near - GroundAt(_end), far - GroundAt(_far));
            if (atHigher > (Slope.FallPerM < SteepestFall ? Tolerance : SteepestTolerance))
            {
                yield return $"a step of {atHigher:F3} m at the higher end";
            }

            if (hasLower && atLower > Tolerance)
            {
                yield return $"a step of {atLower:F3} m at the lower end";
            }

            var over = Enumerable.Range(0, (DeckMm / 100) + 1).Max(step =>
                GroundAt(At(_end, _way, step * 100)) - (near + ((far - near) * step * 100 / DeckMm)));
            if (over > Rounding)
            {
                yield return $"the ground is {over:F3} m over the deck";
            }
        }

        // The top of the mesh at each end, from the network the view was given last.
        private (double Near, double Far) DrawnEnds()
        {
            PublishedRoadNetwork? network = null;
            while (_session.View.TryTakeNext(out var publication))
            {
                network = publication.Shared<PublishedRoadNetwork>().ToArray().LastOrDefault() ?? network;
                _session.View.Release(publication);
            }

            Assert.NotNull(network);
            var vertices = Assert.Single(FootbridgeMesh.Of(network, _deck.TypeId, Shape, _ => float.MaxValue)).Vertices;
            double TopAt(Mm2 end) => vertices
                .Where(vertex => Math.Pow(vertex.X - (end.X / 1_000.0), 2) + Math.Pow(vertex.Z - (end.Z / 1_000.0), 2) < 4)
                .Max(vertex => vertex.Y);

            return (TopAt(_end), TopAt(_far));
        }

        private double GroundAt(Mm2 point) =>
            _ground.FineAt(point) / (double)(GroundSurface.FinePerTenthMm * Elevation.UnitsPerMetre);

        private void Send(PlanStroke stroke)
        {
            var assembled = _assembler.Assemble([stroke]);
            var readers = new RoadStateReaders(
                _session.Roads.Network, _session.Terrain, _session.Terraforming.RoadWorkOrders);
            var evaluation = new PlanEvaluation();
            new RoadPlanEvaluator(_session.Roads.Rules).Evaluate(assembled.Plan, readers, evaluation);
            var ticket = new CommandTicket(CommandOrigin.Player, new EmitterId(0), (int)_session.World.StepCount + 1);
            _session.Commands.Enqueue(
                ticket, BuildRoads.CommandOf(assembled.Plan, assembled.PlanModes, evaluation.Fingerprint()));
            Run(1);

            Assert.True(_session.Commands.Outcomes.TryGet(ticket, out var outcome));
            Assert.True(outcome.Applied, $"{this}: {outcome.Reason.Id} {string.Join(", ", evaluation.Parts
                .SelectMany(part => part.Reasons).Select(reason => $"{reason.Code} {string.Join(' ', reason.Parameters)}"))}");
        }

        public override string ToString() => $"{_end} to {_way}, {Slope}";

        private static Mm2 At(Mm2 from, Mm2 way, int lengthMm) =>
            new(from.X + (int)((long)lengthMm * way.X / 1_000), from.Z + (int)((long)lengthMm * way.Z / 1_000));
    }
}
