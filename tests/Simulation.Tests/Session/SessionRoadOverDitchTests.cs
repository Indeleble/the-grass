using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>Story caminos 041: no dirt road is traced over a ditch that is already there (hydraulic works, rule 10).
/// </summary>
public sealed class SessionRoadOverDitchTests
{
    private const int Ground = 100_000;
    private const int Deck = Ground + (2 * Elevation.UnitsPerMetre);
    private const int RoadWidthMm = 2_000;
    private const int WideRoadWidthMm = 4_000;

    // The centre of the row 16 of cells, and of the column 15, which the ditch runs along.
    private const int RoadZ = 33_000;
    private const int DitchX = 31_000;

    // Flat and at the height of the ground, so it asks for no work order and nothing else looks at what it covers.
    [Theory]
    [InlineData(20_000, 44_000)]
    [InlineData(20_000, 30_500)]
    public void Build_ADirtRoadOntoACellWithACanal_IsRefusedWholeAndChangesNothing(int fromX, int toX)
    {
        var (session, twin) = (WithADitch(), WithADitch());
        var plan = Road(session, new(fromX, RoadZ), new(toX, RoadZ));
        var seen = Evaluate(session, plan, StateReaders(session));

        var outcome = Send(session, CommandOf(plan, seen));
        SessionFixture.Run(twin, 1);

        var part = Assert.Single(seen.Parts);
        Assert.Equal(PlanPartClass.NotBuildable, part.Class);
        Assert.Equal(RoadPlanReasons.OnDitch, Assert.Single(part.Reasons).Code);
        Assert.Equal(BuildRoadRejections.NotBuildable, outcome);
        Assert.Empty(session.Roads.Network.SectionIds);
        Assert.Equal(StateBesidesTheCommands(twin), StateBesidesTheCommands(session));
    }

    // The columns on each side of that of the ditch.
    [Theory]
    [InlineData(29_000)]
    [InlineData(33_000)]
    public void Build_ADirtRoadBesideTheCellsOfACanal_IsAccepted(int x)
    {
        var session = WithADitch();
        var plan = Road(session, new(x, 24_000), new(x, 40_000));

        var outcome = Send(session, CommandOf(plan, Evaluate(session, plan, StateReaders(session))));

        Assert.Equal(ReasonCode.None, outcome);
        Assert.Single(session.Roads.Network.SectionIds);
    }

    [Fact]
    public void Build_AFootbridgeAcrossADitch_IsAccepted()
    {
        var session = WithADitch();
        var type = Enumerable.Range(0, session.Roads.Rules.Types.Length)
            .Single(id => session.Roads.Rules.Types[id].IsFootbridge);
        var plan = new RoadPlan([new RoadPlanSection(
            new Stroke(
                [new StrokePoint(new(24_000, RoadZ), HeightTenthMm: Deck),
                    new StrokePoint(new(40_000, RoadZ), HeightTenthMm: Deck)],
                [default(Primitive)]),
            session.Roads.Rules.Types[type].MinWidthMm,
            type,
            RoadProfileMode.FixedGrade)]);

        var outcome = Send(session, CommandOf(plan, Evaluate(session, plan, StateReaders(session))));

        Assert.Equal(ReasonCode.None, outcome);
        Assert.Single(session.Roads.Network.SectionIds);
    }

    // A handler that saw something else would answer ResultChanged, not NotBuildable.
    [Fact]
    public void Preview_OverACapture_GivesTheReasonAndTheFingerprintOfTheHandler()
    {
        var session = WithADitch();
        var plan = Road(session, new(20_000, RoadZ), new(44_000, RoadZ));
        var capture = SessionTerrainPlanningTests.CaptureAround(session, 1, 1);

        var seen = Evaluate(session, plan, session.RoadPlanning.ReadersOf(capture));
        var outcome = Send(session, CommandOf(plan, seen));

        Assert.Contains(Assert.Single(seen.Parts).Reasons, reason => reason.Code == RoadPlanReasons.OnDitch);
        Assert.Equal(BuildRoadRejections.NotBuildable, outcome);
    }

    // The platform of a junction reaches past the strips of its roads, and it is road all the same.
    [Fact]
    public void Evaluate_AJunctionWhosePlatformReachesACellWithACanal_IsNotBuildable()
    {
        var session = GameSession.Build(SessionFixture.Request());
        var network = session.Roads.Network;
        var (west, east) = (network.AddNode(new(20_000, RoadZ), Ground), network.AddNode(new(44_000, RoadZ), Ground));
        var built = network.AddSection(new(
            network.AddRoad(), west, east, 0, RoadWidthMm, RoadPlanMode.Straight, RoadProfileMode.FollowTerrain,
            SessionDitchesTests.Line(new(20_000, RoadZ), new(44_000, RoadZ))));
        network.Transition(built, RoadSectionState.UnderConstruction);
        network.Transition(built, RoadSectionState.Built);
        var plan = Road(session, new(32_000, RoadZ), new(44_000, 45_000));
        var surface = Assert.Single(
            new RoadPlanEvaluator(session.Roads.Rules).SurfacesOf(plan, StateReaders(session)));
        var shape = session.Terrain.Shape;
        var strip = surface.Strip.Select(target => target.Cell).ToHashSet();
        var beyond = surface.Platforms.SelectMany(platform => platform.Cells).First(cell => !strip.Contains(cell));
        new TerrainEditor(session.Terrain).Apply(TerrainEdit.ChannelPlacement(
            new[] { new FaceChannelRow(shape.EastFace(beyond), 50, 90_000, 2_000, 1_000, false) }));
        Assert.DoesNotContain(strip, session.Terrain.IsColumnLocked);

        var seen = Evaluate(session, plan, StateReaders(session));

        Assert.Contains(Assert.Single(seen.Parts).Reasons, reason => reason.Code == RoadPlanReasons.OnDitch);
    }

    // A footbridge goes over a ditch, but the platform of the junction it makes with two roads is ground.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Evaluate_AFootbridgeWhoseJunctionReachesACellWithACanal_IsNotBuildable(bool hasCanal)
    {
        var session = GameSession.Build(SessionFixture.Request());
        var node = session.Roads.Network.AddNode(new(32_000, RoadZ), Ground);
        AddWideRoad(session, node, new(20_000, RoadZ));
        AddWideRoad(session, node, new(44_000, RoadZ));
        var plan = FootbridgeFromTheGround(session, new(32_000, RoadZ), new(44_000, 45_000));
        if (hasCanal)
        {
            PlaceACanalUnderThePlatformOnly(session, plan);
        }

        var seen = Evaluate(session, plan, StateReaders(session));

        Assert.Equal(
            hasCanal, Assert.Single(seen.Parts).Reasons.Any(reason => reason.Code == RoadPlanReasons.OnDitch));
    }

    private static void AddWideRoad(GameSession session, RoadNodeId node, Mm2 end)
    {
        var network = session.Roads.Network;
        var section = network.AddSection(new(
            network.AddRoad(), node, network.AddNode(end, Ground), 0, WideRoadWidthMm, RoadPlanMode.Straight,
            RoadProfileMode.FollowTerrain, SessionDitchesTests.Line(network.Node(node).Position, end)));
        network.Transition(section, RoadSectionState.UnderConstruction);
        network.Transition(section, RoadSectionState.Built);
    }

    private static RoadPlan FootbridgeFromTheGround(GameSession session, Mm2 from, Mm2 to)
    {
        var type = Enumerable.Range(0, session.Roads.Rules.Types.Length)
            .Single(id => session.Roads.Rules.Types[id].IsFootbridge);

        return new([new RoadPlanSection(
            new Stroke(
                [new StrokePoint(from, HeightTenthMm: Ground), new StrokePoint(to, HeightTenthMm: Ground)],
                [default(Primitive)]),
            session.Roads.Rules.Types[type].MinWidthMm,
            type,
            RoadProfileMode.FixedGrade)]);
    }

    // On a face with no cell of the strips, of the roads or of the footbridge.
    private static void PlaceACanalUnderThePlatformOnly(GameSession session, RoadPlan plan)
    {
        var network = session.Roads.Network;
        var shape = session.Terrain.Shape;
        var deck = plan.Sections[0];
        var strips = network.SectionIds
            .SelectMany(id => RoadPlanSurface.StripCells(shape, network.Axis(id), WideRoadWidthMm))
            .Concat(RoadPlanSurface.StripCells(
                shape, new[] { deck.Stroke.Points[0].Position, deck.Stroke.Points[1].Position }, deck.WidthMm))
            .ToHashSet();
        var face = RoadFootprints.JunctionCells(shape, RoadPlanPieces.Of(plan, network, session.Roads.Rules))
            .SelectMany(cell => new[] { shape.EastFace(cell), shape.SouthFace(cell) })
            .First(face => new FaceChannels(shape).CellsOf(face) is var cells
                && !strips.Contains(cells.Owner) && !strips.Contains(cells.Neighbour));
        new TerrainEditor(session.Terrain).Apply(TerrainEdit.ChannelPlacement(
            new[] { new FaceChannelRow(face, 50, 90_000, 2_000, 1_000, false) }));
        Assert.DoesNotContain(strips, session.Terrain.IsColumnLocked);
    }

    // The queue keeps what it was sent, rejected or not.
    private static SystemHash[] StateBesidesTheCommands(GameSession session) =>
        [.. session.World.ComputeHash().Systems.Where(system => system.SystemId != "commands")];

    private static GameSession WithADitch()
    {
        var session = GameSession.Build(SessionFixture.Request());
        SessionDitchesTests.Send(session, SessionDitchesTests.Command(
            session, SessionDitchesTests.Line(new(DitchX, 20_000), new(DitchX, 44_000))));
        Assert.Single(SessionDitchesTests.DitchesOf(session).Ids.ToArray());

        return session;
    }

    private static RoadPlan Road(GameSession session, Mm2 from, Mm2 to) => new([new RoadPlanSection(
        new Stroke(
            [new StrokePoint(from, HeightTenthMm: Ground), new StrokePoint(to, HeightTenthMm: Ground)],
            [default(Primitive)]),
        session.Roads.Rules.Types[0].MinWidthMm,
        ProfileMode: RoadProfileMode.FixedGrade)]);

    private static RoadStateReaders StateReaders(GameSession session) => new(
        session.Roads.Network, session.Terrain, session.Terraforming.RoadWorkOrders);

    private static PlanEvaluation Evaluate(GameSession session, RoadPlan plan, IWorldReaders world)
    {
        var evaluation = new PlanEvaluation();
        new RoadPlanEvaluator(session.Roads.Rules).Evaluate(plan, world, evaluation);

        return evaluation;
    }

    private static BuildRoadCommand CommandOf(RoadPlan plan, PlanEvaluation seen) =>
        BuildRoads.CommandOf(plan, [RoadPlanMode.Straight], seen.Fingerprint());

    private static ReasonCode Send(GameSession session, BuildRoadCommand command)
    {
        var ticket = new CommandTicket(CommandOrigin.Player, new EmitterId(0), (int)session.World.StepCount + 1);
        session.Commands.Enqueue(ticket, command);
        SessionFixture.Run(session, 1);
        Assert.True(session.Commands.Outcomes.TryGet(ticket, out var outcome));

        return outcome.Reason;
    }
}
