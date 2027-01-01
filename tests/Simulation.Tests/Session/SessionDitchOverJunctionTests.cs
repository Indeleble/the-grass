using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>Story obras 059: no ditch is dug over the platform of a junction, which reaches past the strips of its
/// roads (hydraulic works, rule 10). The other order is held by <see cref="SessionRoadOverDitchTests"/>.</summary>
public sealed class SessionDitchOverJunctionTests
{
    private const int Ground = 100_000;
    private const int RoadWidthMm = 4_000;
    private const int RoadZ = 33_000;
    private const int NodeX = 32_000;
    private const int DitchLengthMm = 6_000;

    [Fact]
    public void Build_ADitchOverThePlatformOfAJunction_DigsNothing()
    {
        var (session, south) = WithATee(isBuilt: false);
        var ditch = OverThePlatformOnly(session, south);

        SessionDitchesTests.Send(session, SessionDitchesTests.Command(session, ditch));

        Assert.Empty(SessionDitchesTests.DitchesOf(session).Ids.ToArray());
    }

    [Fact]
    public void Preview_ADitchOverThePlatformOfAJunction_SaysTheRoadIsThere()
    {
        var (session, south) = WithATee(isBuilt: true);
        SessionFixture.Run(session, 1);

        var trace = Preview(session, OverThePlatformOnly(session, south));

        Assert.Contains(trace.Findings, finding => finding.Reason == DitchReasons.FaceOccupied);
    }

    // Only a live junction has a platform: without its third road the node is no junction.
    [Fact]
    public void Build_ADitchWhereAJunctionWas_IsDug()
    {
        var (session, south) = WithATee(isBuilt: true);
        var ditch = OverThePlatformOnly(session, south);
        session.Roads.Network.Transition(south, RoadSectionState.Dismantling);
        session.Roads.Network.Transition(south, RoadSectionState.Dismantled);
        SessionFixture.Run(session, 1);

        var trace = Preview(session, ditch);
        SessionDitchesTests.Send(session, SessionDitchesTests.Command(session, ditch));

        Assert.Empty(trace.Findings);
        Assert.Single(SessionDitchesTests.DitchesOf(session).Ids.ToArray());
    }

    // The platform of a junction is there all the same when one of its roads is a footbridge.
    [Fact]
    public void Build_ADitchOverThePlatformOfAJunctionWithAFootbridge_DigsNothing()
    {
        var (session, south) = WithATee(isBuilt: true, isSouthAFootbridge: true);
        SessionFixture.Run(session, 1);
        var ditch = OverThePlatformOnly(session, south);

        var trace = Preview(session, ditch);
        SessionDitchesTests.Send(session, SessionDitchesTests.Command(session, ditch));

        Assert.Contains(trace.Findings, finding => finding.Reason == DitchReasons.FaceOccupied);
        Assert.Empty(SessionDitchesTests.DitchesOf(session).Ids.ToArray());
    }

    // A node of two roads has no platform, as for the road that comes after the ditch.
    [Fact]
    public void Build_ADitchOverTheCornerOfABend_IsDug()
    {
        var session = GameSession.Build(SessionFixture.Request());
        var (road, node) = NodeOf(session);
        AddArm(session, road, node, new(20_000, RoadZ), isBuilt: true);
        AddArm(session, road, node, new(NodeX, 45_000), isBuilt: true);
        SessionFixture.Run(session, 1);
        var ditch = OverOnly(session, RoadPieceKind.Bend);

        var trace = Preview(session, ditch);
        SessionDitchesTests.Send(session, SessionDitchesTests.Command(session, ditch));

        Assert.Empty(trace.Findings);
        Assert.Single(SessionDitchesTests.DitchesOf(session).Ids.ToArray());
    }

    // The preview is asked again with each move of the cursor: the pieces of a whole network are too dear for that.
    [Fact]
    public void Preview_AskedAgainOverTheSameNetwork_WorksItsPiecesOutOnce()
    {
        var (session, south) = WithATee(isBuilt: true);
        SessionFixture.Run(session, 1);
        var ditch = OverThePlatformOnly(session, south);
        var rules = new CountingRules(session.Roads.Rules);
        var evaluator = EvaluatorWith(rules);
        var capture = SessionTerrainPlanningTests.CaptureAround(session, 1, 1);

        Preview(session, ditch, evaluator, capture);
        var once = rules.ShapeReads;
        var again = Preview(session, ditch, evaluator, capture);

        Assert.True(once > 0);
        Assert.Equal(once, rules.ShapeReads);
        Assert.Contains(again.Findings, finding => finding.Reason == DitchReasons.FaceOccupied);
    }

    [Fact]
    public void Preview_AfterTheNetworkChanges_WorksItsPiecesOutAgain()
    {
        var (session, south) = WithATee(isBuilt: true);
        SessionFixture.Run(session, 1);
        var ditch = OverThePlatformOnly(session, south);
        var rules = new CountingRules(session.Roads.Rules);
        var evaluator = EvaluatorWith(rules);
        Preview(session, ditch, evaluator, SessionTerrainPlanningTests.CaptureAround(session, 1, 1));
        var once = rules.ShapeReads;
        session.Roads.Network.Transition(south, RoadSectionState.Dismantling);
        session.Roads.Network.Transition(south, RoadSectionState.Dismantled);
        SessionFixture.Run(session, 1);

        var after = Preview(session, ditch, evaluator, SessionTerrainPlanningTests.CaptureAround(session, 1, 1));

        Assert.True(rules.ShapeReads > once);
        Assert.Empty(after.Findings);
    }

    // A flat T, west to east with a third road to the south east, whose corner the platform rounds off the strips.
    private static (GameSession Session, RoadSectionId South) WithATee(bool isBuilt, bool isSouthAFootbridge = false)
    {
        var session = GameSession.Build(SessionFixture.Request());
        var (road, node) = NodeOf(session);
        AddArm(session, road, node, new(20_000, RoadZ), isBuilt);
        AddArm(session, road, node, new(44_000, RoadZ), isBuilt);

        return (session, AddArm(session, road, node, new(44_000, 45_000), isBuilt, isSouthAFootbridge));
    }

    private static (RoadId Road, RoadNodeId Node) NodeOf(GameSession session) =>
        (session.Roads.Network.AddRoad(), session.Roads.Network.AddNode(new(NodeX, RoadZ), Ground));

    private static RoadSectionId AddArm(
        GameSession session, RoadId road, RoadNodeId node, Mm2 end, bool isBuilt, bool isFootbridge = false)
    {
        var network = session.Roads.Network;
        var types = session.Roads.Rules.Types;
        var type = Enumerable.Range(0, types.Length).First(id => types[id].IsFootbridge == isFootbridge);
        var section = network.AddSection(new(
            road, node, network.AddNode(end, Ground), type, isFootbridge ? types[type].MinWidthMm : RoadWidthMm,
            RoadPlanMode.Straight, isFootbridge ? RoadProfileMode.FixedGrade : RoadProfileMode.FollowTerrain,
            SessionDitchesTests.Line(new(NodeX, RoadZ), end)));
        if (isBuilt)
        {
            network.Transition(section, RoadSectionState.UnderConstruction);
            network.Transition(section, RoadSectionState.Built);
        }

        return section;
    }

    private static Stroke OverThePlatformOnly(GameSession session, RoadSectionId south)
    {
        Assert.Contains(south, session.Roads.Network.SectionIds.ToArray());

        return OverOnly(session, RoadPieceKind.Junction);
    }

    // A straight ditch that starts on a cell that piece has and no strip does, and touches no strip.
    private static Stroke OverOnly(GameSession session, RoadPieceKind kind)
    {
        var network = session.Roads.Network;
        var shape = session.Terrain.Shape;
        var strips = network.SectionIds
            .SelectMany(id => RoadPlanSurface.StripCells(shape, network.Axis(id), RoadWidthMm))
            .ToHashSet();
        Mm2[] ways = [new(DitchLengthMm, 0), new(-DitchLengthMm, 0), new(0, -DitchLengthMm), new(0, DitchLengthMm)];

        return CellsOfThe(kind, network, shape)
            .Select(cell => RoadPlanSurface.CentreOf(shape, cell))
            .SelectMany(from => ways.Select(way => SessionDitchesTests.Line(from, new(from.X + way.X, from.Z + way.Z))))
            .First(line => SessionDitchesTests.ChainOf(session, line).Faces
                .Select(face => new FaceChannels(shape).CellsOf(face.Face))
                .All(cells => !strips.Contains(cells.Owner) && !strips.Contains(cells.Neighbour)));
    }

    private static IEnumerable<CellIndex> CellsOfThe(RoadPieceKind kind, RoadNetwork network, GridShape shape)
    {
        var pieces = network.Pieces();
        var only = Assert.Single(pieces.Pieces, piece => piece.Kind == kind);
        var contour = only.Contour.Select(index => pieces.Vertices[index]).ToArray();

        return RoadPlanSurface
            .CellsOf(GridResolve.ShapeCells(contour, shape.WidthCells, shape.HeightCells), shape)
            .Select(cell => cell.Index);
    }

    private static DitchPlanEvaluator EvaluatorWith(IRoadRulesReader rules) =>
        new(SessionBase.TableOf<DitchType>(SessionFixture.Content), rules);

    private static DitchTracePreview Preview(GameSession session, Stroke ditch) => Preview(
        session, ditch, EvaluatorWith(session.Roads.Rules), SessionTerrainPlanningTests.CaptureAround(session, 1, 1));

    private static DitchTracePreview Preview(
        GameSession session, Stroke ditch, DitchPlanEvaluator evaluator, WorldCapture capture)
    {
        var order = SessionDitchesTests.Command(session, ditch);

        return Assert.Single(evaluator.Evaluate(
            new DitchPlan([new DitchTrace(ditch, 0, order.Profile, SessionDitchesTests.Slope)]),
            capture).Traces);
    }

    // The shape of the junctions is only read to work the pieces out.
    private sealed class CountingRules(IRoadRulesReader rules) : IRoadRulesReader
    {
        public int ShapeReads { get; private set; }

        public JunctionShape JunctionShape
        {
            get
            {
                ShapeReads++;

                return rules.JunctionShape;
            }
        }

        public int MinNodeSpacingMm => rules.MinNodeSpacingMm;

        public int MaxRoadWidthMm => rules.MaxRoadWidthMm;

        public JunctionLimits JunctionLimits => rules.JunctionLimits;

        public RoadElevationRules Elevation => rules.Elevation;

        public ImmutableArray<RoadTypeLimits> Types => rules.Types;

        public ImmutableArray<Duration> SurfaceWorkPerM2 => rules.SurfaceWorkPerM2;

        public RoadFootbridgeRules? Footbridge => rules.Footbridge;

        public StraightStrokeLimits StrokeLimitsOf(int typeId) => rules.StrokeLimitsOf(typeId);
    }
}
