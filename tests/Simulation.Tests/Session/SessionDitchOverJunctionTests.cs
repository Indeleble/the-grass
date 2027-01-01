using System.Collections.Generic;
using System.Linq;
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

    // A flat T, west to east with a third road to the south east, whose corner the platform rounds off the strips.
    private static (GameSession Session, RoadSectionId South) WithATee(bool isBuilt)
    {
        var session = GameSession.Build(SessionFixture.Request());
        var network = session.Roads.Network;
        var road = network.AddRoad();
        var node = network.AddNode(new(NodeX, RoadZ), Ground);

        RoadSectionId Arm(Mm2 end)
        {
            var section = network.AddSection(new(
                road, node, network.AddNode(end, Ground), 0, RoadWidthMm, RoadPlanMode.Straight,
                RoadProfileMode.FollowTerrain, SessionDitchesTests.Line(new(NodeX, RoadZ), end)));
            if (isBuilt)
            {
                network.Transition(section, RoadSectionState.UnderConstruction);
                network.Transition(section, RoadSectionState.Built);
            }

            return section;
        }

        Arm(new(20_000, RoadZ));
        Arm(new(44_000, RoadZ));

        return (session, Arm(new(44_000, 45_000)));
    }

    // A straight ditch that starts on a cell the platform has and no strip does, and touches no strip.
    private static Stroke OverThePlatformOnly(GameSession session, RoadSectionId south)
    {
        var network = session.Roads.Network;
        var shape = session.Terrain.Shape;
        var strips = network.SectionIds
            .SelectMany(id => RoadPlanSurface.StripCells(shape, network.Axis(id), RoadWidthMm))
            .ToHashSet();
        Assert.Contains(south, network.SectionIds.ToArray());

        Mm2[] ways = [new(DitchLengthMm, 0), new(-DitchLengthMm, 0), new(0, -DitchLengthMm), new(0, DitchLengthMm)];

        return PlatformCells(network, shape)
            .Select(cell => RoadPlanSurface.CentreOf(shape, cell))
            .SelectMany(from => ways.Select(way => SessionDitchesTests.Line(from, new(from.X + way.X, from.Z + way.Z))))
            .First(line => SessionDitchesTests.ChainOf(session, line).Faces
                .Select(face => new FaceChannels(shape).CellsOf(face.Face))
                .All(cells => !strips.Contains(cells.Owner) && !strips.Contains(cells.Neighbour)));
    }

    private static IEnumerable<CellIndex> PlatformCells(RoadNetwork network, GridShape shape)
    {
        var pieces = network.Pieces();
        var platform = Assert.Single(pieces.Pieces, piece => piece.Kind == RoadPieceKind.Junction);
        var contour = platform.Contour.Select(index => pieces.Vertices[index]).ToArray();

        return RoadPlanSurface
            .CellsOf(GridResolve.ShapeCells(contour, shape.WidthCells, shape.HeightCells), shape)
            .Select(cell => cell.Index);
    }

    private static DitchTracePreview Preview(GameSession session, Stroke ditch)
    {
        var order = SessionDitchesTests.Command(session, ditch);
        var evaluator = new DitchPlanEvaluator(
            SessionBase.TableOf<DitchType>(SessionFixture.Content), session.Roads.Rules);
        var capture = SessionTerrainPlanningTests.CaptureAround(session, 1, 1);

        return Assert.Single(evaluator.Evaluate(
            new DitchPlan([new DitchTrace(ditch, 0, order.Profile, SessionDitchesTests.Slope)]),
            capture).Traces);
    }
}
