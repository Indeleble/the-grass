using System;
using System.IO;
using System.Linq;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Tests.Content;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>The footbridge mounted by the root (story montaje 031a).</summary>
public sealed class SessionFootbridgeTests
{
    private const int Side = 32;
    private const int Ground = 100_000;
    private const int Deck = Ground + (2 * Elevation.UnitsPerMetre);

    // The centre of the row 16 of cells.
    private const int Z = 33_000;

    // 06:00 to the close of the first day.
    private const int FirstClose = 1_080;

    private static readonly CellIndex UnderTheDeck = new((16 * Side) + 16);
    private static readonly CellIndex FarFromTheDeck = new((4 * Side) + 16);

    [Fact]
    public void TheGame_MountsTheFootbridgeOfData()
    {
        var session = GameSession.Build(SessionFixture.Request());

        var footbridge = Assert.IsType<RoadFootbridgeRules>(session.Roads.Rules.Footbridge);

        Assert.True(session.Roads.Rules.Types[footbridge.TypeId].IsFootbridge);
        Assert.Equal(
            (8_000, 3_000, 2_000),
            (footbridge.MaxPierHeightMm, footbridge.MaxPierSpacingMm, footbridge.MinClearanceMm));
        Assert.Equal((new Duration(14_400_000), new Duration(3_600_000)), (
            footbridge.Rates.DeckWorkPerM, footbridge.Rates.PierWorkPerM2));
        Assert.Equal((new Volume(150_000), new Volume(50_000)), (
            footbridge.Rates.DeckWoodPerM, footbridge.Rates.PierWoodPerM2));
    }

    // A mod or a change of data may leave no type marked: the game then has no rules of footbridges to build by.
    [Fact]
    public void DataWithoutAFootbridgeType_MountsNoFootbridge()
    {
        var content = ContentWith("\"footbridge\": true,", string.Empty, "types.jsonc");

        var session = GameSession.Build(SessionFixture.Request() with { Content = content });

        Assert.Null(session.Roads.Rules.Footbridge);
    }

    // One case for each value of data/ the rules are made from.
    [Theory]
    [InlineData("\"max_pier_height_m\": 8", "\"max_pier_height_m\": 9", "height", 9_000)]
    [InlineData("\"max_pier_spacing_m\": 3", "\"max_pier_spacing_m\": 4", "spacing", 4_000)]
    [InlineData("\"min_clearance_height_m\": 2", "\"min_clearance_height_m\": 2.5", "clearance", 2_500)]
    [InlineData("\"deck_build_hours_per_m\": 4", "\"deck_build_hours_per_m\": 5", "deck_work", 18_000_000)]
    [InlineData("\"pier_build_hours_per_m2\": 1", "\"pier_build_hours_per_m2\": 2", "pier_work", 7_200_000)]
    [InlineData("\"deck_wood_m3_per_m\": 0.15", "\"deck_wood_m3_per_m\": 0.2", "deck_wood", 200_000)]
    [InlineData("\"pier_wood_m3_per_m2\": 0.05", "\"pier_wood_m3_per_m2\": 0.1", "pier_wood", 100_000)]
    public void AChangedValueOfData_ChangesItsFieldOfTheMountedRules(
        string written, string changed, string field, long expected)
    {
        var session = GameSession.Build(SessionFixture.Request() with { Content = ContentWith(written, changed) });

        var rules = session.Roads.Rules.Footbridge;

        Assert.NotNull(rules);
        Assert.Equal(expected, field switch
        {
            "height" => rules.MaxPierHeightMm,
            "spacing" => rules.MaxPierSpacingMm,
            "clearance" => rules.MinClearanceMm,
            "deck_work" => rules.Rates.DeckWorkPerM.Milliseconds,
            "pier_work" => rules.Rates.PierWorkPerM2.Milliseconds,
            "deck_wood" => rules.Rates.DeckWoodPerM.CubicCentimetres,
            _ => rules.Rates.PierWoodPerM2.CubicCentimetres,
        });
    }

    // The preview reads a capture and the command the game: both refuse the deck for the same stockpile.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ADeckAtTwoMetresOverAStockpile_IsRefusedByThePreviewAndTheCommandAlike(bool hasStockpile)
    {
        var session = GameSession.Build(SessionFixture.Request());
        PlaceStockpile(session, hasStockpile ? UnderTheDeck : FarFromTheDeck);
        var plan = DeckPlan(session);
        var capture = SessionTerrainPlanningTests.CaptureAround(session, 1, 1);
        var seen = new PlanEvaluation();
        new RoadPlanEvaluator(session.RoadPlanning.Rules).Evaluate(plan, session.RoadPlanning.ReadersOf(capture), seen);

        var outcome = Send(session, BuildRoads.CommandOf(plan, [RoadPlanMode.Straight], seen.Fingerprint()));

        var part = Assert.Single(seen.Parts);
        Assert.Equal(hasStockpile, part.Reasons.Any(reason => reason.Code == FootbridgePlan.DeckOverStockpile));
        Assert.Equal(hasStockpile ? BuildRoadRejections.NotBuildable : ReasonCode.None, outcome);
        Assert.Equal(hasStockpile ? 0 : 1, session.Roads.Network.SectionIds.Count);
    }

    [Fact]
    public void Grass_GrowsUnderTheDeckOfABuiltFootbridge()
    {
        var request = SessionFixture.Request();
        var session = GameSession.Build(
            request with { Ports = request.Ports with { CellMoisture = new EvenMoisture() } });
        BuildDeck(session);

        SessionFixture.Run(session, FirstClose);

        var section = Assert.Single(session.Roads.Network.SectionIds);
        Assert.Equal(RoadSectionState.Built, session.Roads.Network.Section(section).Condition.State);
        Assert.True(session.Vegetation.FreeCells.IsFree(UnderTheDeck));
        Assert.True(session.Vegetation.Grass.CoverAt(UnderTheDeck) > 0);
    }

    [Fact]
    public void ABuiltFootbridge_SavedLoadedAndContinued_GivesTheSameHash()
    {
        var played = GameSession.Build(SessionFixture.Request());
        BuildDeck(played);
        var built = Assert.Single(played.Roads.Network.SectionIds);
        Assert.Equal(RoadSectionState.Built, played.Roads.Network.Section(built).Condition.State);
        var saved = SessionContinuityTests.SaveFile(played);

        var result = SessionLoad.Load(new MemoryStream(saved), _ => SessionFixture.Request(), new ContentAliasTable([]));
        Assert.True(result.Result.Status == LoadStatus.Loaded, $"{result.Result}");
        var loaded = result.Session!;
        SessionFixture.Run(played, 5);
        SessionFixture.Run(loaded, 5);

        var section = Assert.Single(loaded.Roads.Network.SectionIds);
        Assert.NotEmpty(loaded.Roads.Network.PiersOf(section).ToArray());
        Assert.Equal(played.World.ComputeHash().Total, loaded.World.ComputeHash().Total);
    }

    // The footbridge is laid on the network as confirmed and not begun: a confirmed one is built at once.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void MoveNode_OfAFootbridgeNotBegun_OverAStockpile_IsRejected(bool hasStockpile)
    {
        var session = GameSession.Build(SessionFixture.Request());
        PlaceStockpile(session, hasStockpile ? UnderTheDeck : FarFromTheDeck);
        var network = session.Roads.Network;
        var rules = session.Roads.Rules;
        var type = DeckType(session);
        var (from, to) = (new Mm2(24_000, Z), new Mm2(28_000, Z));
        var end = network.AddNode(to, Deck);
        network.AddSection(new(
            network.AddRoad(), network.AddNode(from, Deck), end, type, rules.Types[type].MinWidthMm,
            RoadPlanMode.Straight, RoadProfileMode.FixedGrade,
            new Stroke(
                [new StrokePoint(from, HeightTenthMm: Deck), new StrokePoint(to, HeightTenthMm: Deck)],
                [default(Primitive)])));
        var moved = new Mm2(36_000, Z);

        // What the player is shown: the same move with the stockpiles of the game in the way.
        var preview = new MoveNodeHandler(
            network, session.Terraforming.RoadWorkOrders, session.Terrain, rules,
            RoadObstacles.Over(session.Terraforming.Stockpiles)).Preview(end, moved);
        var outcome = Send(session, new MoveNodeCommand(end, moved, preview.Fingerprint()));

        Assert.Equal(hasStockpile ? EditRoadRejections.NotBuildable : ReasonCode.None, outcome);
    }

    private static ContentSet ContentWith(string written, string changed, string table = "movement.jsonc")
    {
        var folder = Directory.CreateTempSubdirectory("thegrass-footbridge-");
        try
        {
            DataCopy.Of(DataFolderTests.Find(), folder.FullName);
            var file = Path.Combine(folder.FullName, "logistics", "roads", table);
            var text = File.ReadAllText(file);
            Assert.Contains(written, text, StringComparison.Ordinal);
            File.WriteAllText(file, text.Replace(written, changed, StringComparison.Ordinal));

            return BaseGameContent.Load(folder.FullName);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    private static int DeckType(GameSession session) => Enumerable
        .Range(0, session.Roads.Rules.Types.Length)
        .Single(type => session.Roads.Rules.Types[type].IsFootbridge);

    // 16 m along x, level, 2 m over the flat ground.
    private static RoadPlan DeckPlan(GameSession session)
    {
        var type = DeckType(session);

        return new(
        [
            new RoadPlanSection(
                new Stroke(
                    [new StrokePoint(new(24_000, Z), HeightTenthMm: Deck),
                        new StrokePoint(new(40_000, Z), HeightTenthMm: Deck)],
                    [default(Primitive)]),
                session.Roads.Rules.Types[type].MinWidthMm,
                type,
                RoadProfileMode.FixedGrade),
        ]);
    }

    private static void BuildDeck(GameSession session)
    {
        var plan = DeckPlan(session);
        var evaluation = new PlanEvaluation();
        var readers = new RoadStateReaders(session.Roads.Network, session.Terrain, session.Terraforming.RoadWorkOrders);
        new RoadPlanEvaluator(session.Roads.Rules).Evaluate(plan, readers, evaluation);

        Assert.Equal(
            ReasonCode.None,
            Send(session, BuildRoads.CommandOf(plan, [RoadPlanMode.Straight], evaluation.Fingerprint())));
    }

    private static void PlaceStockpile(GameSession session, CellIndex cell)
    {
        session.Commands.SinkForSystem(SessionFixture.Creation).Emit(new PlaceStockpileCommand([cell]));
        SessionFixture.Run(session, 1);
        Assert.True(session.Terraforming.Stockpiles.Covers(cell));
    }

    private static ReasonCode Send<TCommand>(GameSession session, TCommand command)
        where TCommand : struct
    {
        var ticket = new CommandTicket(CommandOrigin.Player, new EmitterId(0), 1);
        session.Commands.Enqueue(ticket, command);
        SessionFixture.Run(session, 1);
        Assert.True(session.Commands.Outcomes.TryGet(ticket, out var outcome));

        return outcome.Reason;
    }

    private sealed class EvenMoisture : ICellMoisture
    {
        public double PercentAt(CellIndex cell) => 50;
    }
}
