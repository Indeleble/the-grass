using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Numerics;
using TheGrass.Presentation.Tests.Text;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story obras-hidraulicas 016c: the ghost of a ditch, already cut at the shore.</summary>
public class DitchGhostTests
{
    // Along the middle of the row of cells 20, which the harness publishes flat. The trench of column 25 is
    // between the metres 50 and 52.
    private const double Z = 41;
    private const int WestShoreMm = 50_000;
    private const int EastShoreMm = 52_000;

    // The cut at a mouth is rounded to the grid of the plan.
    private const int MouthRoundingMm = 1;

    private readonly DitchHarness _ditch = new();

    // The harness the game is built on: some tests take one of their own.
    private DitchHarness _game = null!;
    private RecordingView _view = null!;
    private DitchToolFeed _feed = null!;
    private TerrainToolFeed _terrain = null!;
    private RoadToolFeed _roads = null!;
    private DitchSight _sight = null!;
    private PlanPieceSet _ghost = PlanPieceSet.Empty;

    public DitchGhostTests() => Build(_ditch);

    [Fact]
    public void WithTheCursorInATrench_TheGhostStopsAtTheShore()
    {
        _ditch.DigTrench(column: 25);
        _ditch.Draw((40, Z));

        PointAt(51, Z);

        Assert.Single(_ghost.Pieces);
        Assert.InRange(
            _ghost.Vertices.Max(vertex => vertex.X), WestShoreMm - MouthRoundingMm, WestShoreMm + MouthRoundingMm);
    }

    [Fact]
    public void WithTheCursorBeyondATrench_TheGhostIsTwoBands()
    {
        _ditch.DigTrench(column: 25);
        _ditch.Draw((40, Z));

        PointAt(60, Z);

        Assert.Equal(2, _ghost.Pieces.Length);
        Assert.DoesNotContain(
            _ghost.Vertices,
            vertex => vertex.X is > WestShoreMm + MouthRoundingMm and < EastShoreMm - MouthRoundingMm);
    }

    [Theory]
    [InlineData(51, false)]
    [InlineData(60, false)]
    [InlineData(60, true)]
    public void TheGhost_AndTheClickThere_GiveTheSameDitchesWithTheirClasses(double x, bool withAPartThatCannotBeBuilt)
    {
        _ditch.DigTrench(column: 25);
        if (withAPartThatCannotBeBuilt)
        {
            _ditch.DrawStroke((54, Z), (58, Z));
        }

        _ditch.Draw((40, Z));
        PointAt(x, Z);
        var ghost = _ghost;

        _ditch.Draw((x, Z));
        Frames();
        var clicked = _sight.TakeDrawing()!.Pieces;

        // The finished stroke, if any, comes first in the drawing of the plan.
        var ofTheStroke = clicked.Pieces.Skip(withAPartThatCannotBeBuilt ? 1 : 0).ToArray();
        Assert.Equal(ofTheStroke.Select(piece => piece.Class), ghost.Pieces.Select(piece => piece.Class));
        Assert.Equal(Outlines(clicked, ofTheStroke), Outlines(ghost, ghost.Pieces));
    }

    [Fact]
    public void AfterTheSizeChanged_TheGhostIsCutAsTheClickWouldCutIt()
    {
        _ditch.Draw((40, Z), (46, Z));
        _ditch.Options.Widen();

        PointAt(52, Z);
        var ghost = _ghost;
        _ditch.Draw((52, Z));
        Frames();
        var clicked = _sight.TakeDrawing()!.Pieces;

        Assert.Equal(2, ghost.Pieces.Length);
        Assert.Equal(Outlines(clicked, clicked.Pieces), Outlines(ghost, ghost.Pieces));
    }

    // Arcs and more than one part, which story 016f will give.
    [Fact]
    public void TheGhost_TakesAListOfParts_LinesOrArcs()
    {
        _ditch.Draw((40, Z));
        FittedPart[] parts =
        [
            new(new Mm2(50_000, 41_000), new Primitive(500), false),
            new(new Mm2(60_000, 41_000), default, false),
        ];
        var ghost = _ditch.Controller.Ghost;

        ghost.Frame(parts);
        _ditch.Publish();
        ghost.Frame(parts);

        var trace = Assert.Single(ghost.View!.Answer!.Traces);
        Assert.Equal(
            [40_000, 50_000, 60_000], trace.Stroke.Points.ToArray().Select(point => point.Position.X));
        Assert.Equal([new Primitive(500), default], trace.Stroke.Primitives.ToArray());
    }

    [Fact]
    public void WhileTheAnswerIsNotHere_TheBandIsNotCutAndHasNoClass()
    {
        var ditch = new DitchHarness(holdTheGhost: true);
        Build(ditch);
        ditch.DigTrench(column: 25);
        ditch.Draw((40, Z));

        PointAt(60, Z);

        var piece = Assert.Single(_ghost.Pieces);
        Assert.Equal(PlanMarkClass.Unknown, piece.Class);
        Assert.Equal(60_000, _ghost.Vertices.Max(vertex => vertex.X));
    }

    [Fact]
    public void OnlyOneQueryIsInFlight_AndTheLastPlaceOfTheCursorIsAskedAfterIt()
    {
        var ditch = new DitchHarness(holdTheGhost: true);
        Build(ditch);
        ditch.Draw((40, Z));
        PointAt(46, Z);

        PointAt(48, Z);
        PointAt(54, Z);
        Assert.Equal(1, ditch.Ghost!.Started);

        ditch.Ghost.Finish();
        Frames();
        Assert.Equal(2, ditch.Ghost.Started);
        ditch.Ghost.Finish();
        Frames();

        Assert.Equal(PlanMarkClass.Buildable, Assert.Single(_ghost.Pieces).Class);
        Assert.Equal(54_000, _ghost.Vertices.Max(vertex => vertex.X));
    }

    [Fact]
    public void GroundDugWhileAQueryRuns_IsAskedAboutAfterIt()
    {
        var ditch = new DitchHarness(holdTheGhost: true);
        Build(ditch);
        ditch.Draw((40, Z));
        PointAt(60, Z);

        ditch.DigTrench(column: 25);
        Frames();
        // With no publication after the answer, as when no other step comes.
        ditch.Ghost!.Finish();
        _feed.Frame(ToolKind.Ditches);
        Assert.Equal(2, ditch.Ghost.Started);
        ditch.Ghost.Finish();
        Frames();

        Assert.Equal(2, _ghost.Pieces.Length);
    }

    [Fact]
    public void TheRegionOfTheCursor_IsDeclaredBeforeAsking()
    {
        var ditch = new DitchHarness(holdTheGhost: true);
        Build(ditch);
        ditch.Draw((10, 10));
        Frames();
        Assert.DoesNotContain(15, _view.Declared!.ToolRegionChunks);

        _feed.PointAt(new Vector3(120, 0, 120));
        _feed.Frame(ToolKind.Ditches);

        Assert.Contains(15, _view.Declared.ToolRegionChunks);
        Assert.Equal(0, ditch.Ghost!.Started);
        Frames();
        Assert.Equal(1, ditch.Ghost.Started);
    }

    [Fact]
    public void MovingTheCursor_ChangesNeitherThePlanNorItsSteps()
    {
        _ditch.Draw((40, Z));
        var before = (_ditch.Plan.Version, _ditch.Plan.CanUndo, _ditch.Plan.CanRedo, _ditch.Plan.CurrentStroke.Count);

        PointAt(50, Z);
        PointAt(60, Z);

        Assert.Equal(
            before,
            (_ditch.Plan.Version, _ditch.Plan.CanUndo, _ditch.Plan.CanRedo, _ditch.Plan.CurrentStroke.Count));
    }

    [Theory]
    [InlineData(false, true, ToolKind.Ditches)]
    [InlineData(true, false, ToolKind.Ditches)]
    [InlineData(true, true, ToolKind.Terrain)]
    public void WithoutAStrokeOrACursorOrTheTool_ThereIsNoGhostNorQuery(
        bool hasAStroke, bool hasACursor, ToolKind open)
    {
        var ditch = new DitchHarness(holdTheGhost: true);
        Build(ditch);
        if (hasAStroke)
        {
            ditch.Draw((40, Z));
        }

        _feed.PointAt(hasACursor ? new Vector3(60, 0, (float)Z) : null);
        for (var frame = 0; frame < 3; frame++)
        {
            _feed.Frame(open);
            TakeAll();
        }

        Assert.Null(_sight.TakeGhost());
        Assert.Equal(0, ditch.Ghost!.Started);
    }

    [Fact]
    public void WhenTheCursorLeaves_TheGhostGoes()
    {
        _ditch.Draw((40, Z));
        PointAt(60, Z);

        PointAt(null);

        Assert.Empty(_ghost.Pieces);
    }

    // The click there places nothing.
    [Fact]
    public void CloserToTheLastPointThanThePointSpacing_ThereIsNoGhost()
    {
        _ditch.Draw((40, Z));

        PointAt(40.5, Z);

        Assert.Empty(_ghost.Pieces);
    }

    [Fact]
    public void WhileTheGhostIsSeen_TheStrokeInProgressIsNotDrawnTwice()
    {
        _ditch.DrawStroke((40, 45), (60, 45));
        _ditch.Draw((40, Z), (46, Z));
        Frames();
        Assert.Equal(2, _sight.TakeDrawing()!.Pieces.Pieces.Length);

        PointAt(52, Z);
        Assert.Single(_sight.TakeDrawing()!.Pieces.Pieces);

        PointAt(null);
        Assert.Equal(2, _sight.TakeDrawing()!.Pieces.Pieces.Length);
    }

    private sealed class RecordingView(ISimulationView inner) : ISimulationView
    {
        public ViewInterest? Declared { get; private set; }

        public GameStatePublication GameState => inner.GameState;

        public bool TryTakeNext([NotNullWhen(true)] out StepPublication? publication) => inner.TryTakeNext(out publication);

        public void Release(StepPublication publication) => inner.Release(publication);

        public void SetInterest(ViewInterest interest)
        {
            Declared = interest;
            inner.SetInterest(interest);
        }
    }

    private static int[][] Outlines(PlanPieceSet set, IReadOnlyList<PlanPiece> pieces) =>
        [.. pieces.Select(piece => piece.Contour
            .SelectMany(vertex => new[] { set.Vertices[vertex].X, set.Vertices[vertex].Z })
            .ToArray())];

    private void Build(DitchHarness ditch)
    {
        _game = ditch;
        var catalogue = DitchSightTests.Catalogue();
        _view = new RecordingView(ditch.Ground.View);
        _feed = new DitchToolFeed(_view, ditch.Controller);
        _terrain = new TerrainToolFeed(_feed, ditch.Ground.Controller);
        var world = new RoadToolWorld(null, _ => throw new NotSupportedException(), TerrainHarness.Shape, 0);
        var roads = new RoadPlanController(new ToolPlan(1_000), ditch.Ground.Capture, ditch.Ground.Orders, world);
        _roads = new RoadToolFeed(_terrain, ditch.Ground.Capture, roads);
        var quantities = new QuantityFormatter(
            catalogue, DitchSightTests.Languages(), new HashSet<string> { "m", "%" });
        _sight = new DitchSight(_feed, ditch.Options, TerrainHarness.Shape, catalogue, quantities);

        _roads.SetInterest(new ViewInterest([], NeedsFullSnapshot: true));
        ditch.Ground.PublishFull();
        TakeAll();
    }

    private void PointAt(double x, double z) => PointAt(new Vector3((float)x, 0, (float)z));

    private void PointAt(Vector3? ground)
    {
        _feed.PointAt(ground);
        Frames();
    }

    // Some frames of the game: the region goes out, the publication brings it back and the queries are answered.
    private void Frames()
    {
        for (var frame = 0; frame < 3; frame++)
        {
            _feed.Frame(ToolKind.Ditches);
            _game.Ground.PublishStep();
            TakeAll();
        }

        _feed.Frame(ToolKind.Ditches);
        _ghost = _sight.TakeGhost() ?? _ghost;
    }

    private void TakeAll()
    {
        while (_roads.TryTakeNext(out var publication))
        {
            _roads.Release(publication);
        }
    }
}
