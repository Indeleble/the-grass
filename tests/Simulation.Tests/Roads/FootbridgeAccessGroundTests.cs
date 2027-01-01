using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story caminos 042b: the earth of the access ramp reaches the end of the deck. A deck going east from a node at the
// centre of a cell, on a side of it or on a corner, and its access from 12 m west. Flat ground.
public sealed partial class FootbridgeAccessTests
{
    private const int Half = Metre / 2;
    private const int Tolerance = 500;
    // Half the fall of the deck over one cell, for the mean of the cell at the end and the one under the deck, and what
    // both are lowered so that their bank fits under it.
    private const int SteepTolerance = 2_100;
    private const int LevelDeckMm = 16_000;
    private const int FallingDeckMm = 8_000;
    private const int StepsToShape = 30;
    private const int CellMm = 2_000;

    private static readonly Mm2 AtCentre = new(25_000, 33_000);
    private static readonly Mm2 OnASide = new(24_000, 33_000);
    private static readonly Mm2 OnACorner = new(24_000, 32_000);

    public static TheoryData<Mm2, int> Ends => new()
    {
        { AtCentre, Half }, { OnASide, Half }, { OnACorner, Half },
        { AtCentre, Metre }, { OnASide, Metre }, { OnACorner, Metre },
    };

    // CA-H042b-1.
    [Theory]
    [MemberData(nameof(Ends))]
    public void Access_BringsTheGroundUpToTheEndOfTheDeck(Mm2 end, int rise)
    {
        var built = Built(end, rise);

        AssertGroundAt(built.Game, end, rise, Tolerance);
    }

    // CA-H042b-2: a deck level, and one 8 m long coming down from that end at just under 15 degrees, over ground that
    // falls away faster. Where CA-H042b-1 cannot hold too, this one prevails.
    [Theory]
    [MemberData(nameof(Ends))]
    public void Ground_IsNeverOverTheDeck(Mm2 end, int rise)
    {
        var far = rise - 21_435;

        var level = Built(end, rise);
        var falling = Built(end, rise, FallingDeckMm, far, x => -Math.Max(0, x - end.X) * 3);

        AssertUnderTheDeck(level.Game, end, LevelDeckMm, rise, rise, LevelDeckMm);
        AssertUnderTheDeck(falling.Game, end, FallingDeckMm, rise, far, FallingDeckMm);
        AssertGroundAt(falling.Game, end, rise, SteepTolerance);
    }

    // CA-H042b-3: the earth laid under the deck is next to the node, as far to each side as its width reads the ground
    // from (story 046). Past it there is only the bank of that earth, as of any fill, which falls away from it.
    [Theory]
    [MemberData(nameof(Ends))]
    public void Ground_UnderTheDeckIsLaidOnlyNextToTheNode(Mm2 end, int rise)
    {
        var game = new Game();
        var node = game.Network.Section(game.Build(game.Footbridge(end, LevelDeckMm, Ground + rise, Ground + rise))).Start;
        var shape = game.Terrain.Shape;
        bool IsNextToTheNode(Mm2 centre) => Math.Abs(centre.X - end.X) < CellMm && Math.Abs(centre.Z - end.Z) < CellMm + (Width / 2);
        var laid = game.PreviewSurface(Game.Access(node, end, Ground + rise)).Strip
            .Where(target => target.Target.Units != Ground)
            .Select(target => CentreOf(shape, target.Cell));

        game.Build(Game.Access(node, end, Ground + rise));
        game.Run(StepsToShape);

        Assert.All(
            laid.Where(centre => centre.X > end.X),
            centre => Assert.True(IsNextToTheNode(centre), $"Laid at {centre}."));
        Assert.All(
            Enumerable.Range(0, shape.CellCount).Select(i => new CellIndex(i))
                .Where(cell => CentreOf(shape, cell) is var centre && centre.X > end.X && !IsNextToTheNode(centre)),
            cell => Assert.InRange(game.Terrain.Surface(cell).Units, Ground, Math.Max(Ground, Ground + rise - 4_000)));
    }

    // CA-H042b-4.
    [Theory]
    [MemberData(nameof(Ends))]
    public void Ramp_HasNoStepOverTheWalkableSlope(Mm2 end, int rise)
    {
        var game = Built(end, rise).Game;

        var steps = new StepPassability(new TerrainSurface(game), MaxWalkable);
        var (first, last) = ((end.X - 12_000) / CellMm, (end.X - 1) / CellMm);

        Assert.All(
            Enumerable.Range(first, last - first),
            column => Assert.True(steps.CanStep(column, end.Z / CellMm, StepDirection.East)));
    }

    // CA-H042b-5: the command checks the footprint and the cost of the preview; the order takes the same levels.
    [Theory]
    [MemberData(nameof(Ends))]
    public void Order_TakesTheLevelsOfThePreview(Mm2 end, int rise)
    {
        var game = new Game();
        var node = game.Network.Section(game.Build(game.Footbridge(end, LevelDeckMm, Ground + rise, Ground + rise))).Start;
        var plan = Game.Access(node, end, Ground + rise);
        var preview = game.PreviewSurface(plan).Strip;

        var order = game.OrderOf(game.Build(plan));

        Assert.All(
            CellsBearing(game.Terrain.Shape, end),
            cell => Assert.Contains(preview, target => target.Cell == cell && target.Target.Units == Ground + rise));
        Assert.Equal(
            preview.Where(target => target.Target.Units != Ground),
            order.TargetLevels.Where(target => preview.Any(asked => asked.Cell == target.Cell)));
    }

    // CA-H042b-6.
    [Theory]
    [MemberData(nameof(Ends))]
    public void Ground_StaysOnceTheFootbridgeIsGone(Mm2 end, int rise)
    {
        var (game, deck) = Built(end, rise);
        var before = Heights(game);

        game.Delete(deck);
        game.Run(StepsToShape);

        Assert.Equal(before, Heights(game));
        AssertGroundAt(game, end, rise, Tolerance);
    }

    // A cell the strip cannot lower, as that of a platform, which prevails over it.
    [Fact]
    public void Plan_WithEarthOverTheDeckThatCannotBeLowered_IsStillPriced()
    {
        var network = new RoadNetwork(4, 4, 64_000);
        var (from, to) = (new Mm2(End - 20_000, Z), new Mm2(End, Z));
        var deck = network.AddSection(new(
            network.AddRoad(), network.AddNode(from, 0), network.AddNode(to, Metre), Deck, Width,
            RoadPlanMode.Straight, RoadProfileMode.FixedGrade,
            new Stroke([new StrokePoint(from), new StrokePoint(to)], [default(Primitive)])));
        network.Transition(deck, RoadSectionState.UnderConstruction);
        network.Transition(deck, RoadSectionState.Built);
        var under = TestTerrain.Flat.Shape.IndexOf(new((End - 1) / CellMm, Z / CellMm));

        var part = Assert.Single(Evaluate(
            Plan(Road(End, End + 20_000)),
            new RoadTestWorld(network, TestTerrain.Flat, new StubbornEarthworks(under))).Parts);

        AssertBuildable(part);
    }

    private sealed class StubbornEarthworks(CellIndex cell) : IRoadEarthworksReader
    {
        public WorkOrderEvaluation Evaluate(
            RoadGroupId group,
            ReadOnlySpan<TargetCell> surface,
            ImmutableArray<JunctionPlatform> platforms = default,
            ImmutableArray<RoadNodeCells> nodes = default) =>
            new(
                ReasonCode.None, [],
                [new(SegmentTask.Fill, new Duration(1), [new TargetCell(cell, new Elevation(10 * Metre))])], []);
    }

    private static (Game Game, RoadSectionId Deck) Built(Mm2 end, int rise) => Built(end, rise, LevelDeckMm, rise);

    private static (Game Game, RoadSectionId Deck) Built(
        Mm2 end, int rise, int deckMm, int farRise, Func<int, int>? lift = null)
    {
        var game = lift is null ? new Game() : new Game((x, _) => lift(x));
        var deck = game.Build(game.Footbridge(end, deckMm, Ground + rise, Ground + farRise));
        game.Build(Game.Access(game.Network.Section(deck).Start, end, Ground + rise));
        game.Run(StepsToShape);

        return (game, deck);
    }

    private static int[] Heights(Game game) =>
        [.. Enumerable.Range(0, game.Terrain.Shape.CellCount).Select(i => game.Terrain.Surface(new(i)).Units)];

    // At most that far under the deck, never over it.
    private static void AssertGroundAt(Game game, Mm2 end, int rise, int under)
    {
        var deck = (long)(Ground + rise) * GroundSurface.FinePerTenthMm;

        Assert.InRange(
            new GroundSurface(game.Terrain).FineAt(end), deck - ((long)under * GroundSurface.FinePerTenthMm), deck);
    }

    private static void AssertUnderTheDeck(Game game, Mm2 end, int lengthMm, int rise, int farRise, int upToMm)
    {
        var ground = new GroundSurface(game.Terrain);
        for (var along = 0; along <= upToMm; along += 100)
        {
            var deck = ((Ground + rise) * (long)GroundSurface.FinePerTenthMm)
                + ((farRise - rise) * (long)GroundSurface.FinePerTenthMm * along / lengthMm);
            for (var across = -Width / 2; across <= Width / 2; across += 50)
            {
                var at = new Mm2(end.X + along, end.Z + across);
                var over = ground.FineAt(at) - deck;
                Assert.True(over <= 0, $"{over} over the deck at {at}.");
            }
        }
    }

    // The cells the height of the ground at the node is read from: those less than a cell from it each way.
    private static IEnumerable<CellIndex> CellsBearing(GridShape shape, Mm2 end) =>
        Enumerable.Range(0, shape.CellCount).Select(i => new CellIndex(i)).Where(cell =>
        {
            var centre = CentreOf(shape, cell);

            return Math.Abs(centre.X - end.X) < CellMm && Math.Abs(centre.Z - end.Z) < CellMm;
        });

    private static Mm2 CentreOf(GridShape shape, CellIndex cell)
    {
        var at = shape.CellAt(cell);

        return new((at.X * CellMm) + (CellMm / 2), (at.Z * CellMm) + (CellMm / 2));
    }
}
