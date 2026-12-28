using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;
using Xunit;
using static TheGrass.Presentation.Tests.View.ViewFakes;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>
/// Story tools 046a: the ghost of the plan up to the resolved point, with its joins to what is built (rule 11; ADR-0016
/// D6 and D8). Its pieces are those of the click: the same function over the same strokes and the published network.
/// </summary>
public sealed class PlanGhostTests
{
    private const int SpacingMm = 2_000;
    private const int WidthMm = 4_000;
    private const string PlanId = "plan";

    // CA-H046-4: the measure of story 038 (CA-83 of pruebas.md: seed 42, 1 km, 40 nodes, 200 moves of the cursor).
    private const int Seed = 42;
    private const int Moves = 200;
    private const int Warmups = 5;
    private const double Percentile = 0.95;
    private const int MeshEdgeMm = 2_000;

    // A built section from (10 m, 10 m) to (30 m, 10 m), as in CU-01 and CU-02.
    private static readonly Mm2 West = new(10_000, 10_000);
    private static readonly Mm2 East = new(30_000, 10_000);

    private readonly ToolPlan _plan = new(SpacingMm);
    private readonly RoadNetwork _network = new(4, 4, 32_000);
    private readonly long _section;
    private readonly PlanMarkModel _model;
    private readonly ITestOutputHelper _output;

    public PlanGhostTests(ITestOutputHelper output)
    {
        _output = output;
        var road = _network.AddRoad();
        var stroke = new Stroke([new StrokePoint(West), new StrokePoint(East)], [default]);
        _section = _network.AddSection(new RoadSectionDraft(
            road, _network.AddNode(West, 0), _network.AddNode(East, 0), 0, WidthMm, RoadPlanMode.Straight,
            RoadProfileMode.FollowTerrain, stroke)).Value;
        _model = new PlanMarkModel(_plan, new PieceRules(), InlinePreviewWorker.Instance);
    }

    // CA-H046-1
    [Fact]
    public void TheGhost_GoesFromTheLastPointToTheResolvedPoint()
    {
        _plan.PlacePoint(20, 30);

        _model.Follow(Free(40_000, 30_000), null);

        Assert.Equal([new Vector2(20, 30), new Vector2(40, 30)], _model.Ghost?.Mark.Metres);
        Assert.Equal(PlanMarkClass.Unknown, _model.Ghost?.Mark.Class);
    }

    // Story 110: the ghost of a footbridge is assembled as the click would send it.
    [Fact]
    public void TheGhostOfAFootbridge_IsAssembledWithItsType()
    {
        var rules = new FootbridgePieceRules();
        var model = new PlanMarkModel(_plan, rules, InlinePreviewWorker.Instance);
        _plan.LayFootbridges(new FootbridgeDrawing(() => true, 500, _ => 0));
        _plan.PlacePoint(20, 30);

        model.Follow(Free(40_000, 30_000), null);

        Assert.Equal(1, Assert.Single(model.Ghost!.WithTheClick.Sections).TypeId);
    }

    // CA-H046-1 and CA-H046-2 (ADR-0016 D8): the pieces of the plan with the click, over the published network, are
    // those the function gives over the network of the state.
    [Fact]
    public void TheGhostPieces_AreThoseOfThePlanWithTheClick_OverTheBuiltNetwork()
    {
        _plan.PlacePoint(20, 30);
        var resolved = OnTheSection(new Mm2(20_000, 10_000));

        _model.Follow(resolved, Publish());

        var expected = PiecesOf([WithTheClick(resolved)], _network);
        var ghost = _model.Ghost?.Pieces;
        Assert.NotNull(ghost);
        Assert.Equal(expected.Vertices.Select(vertex => new PlanPointMm(vertex.X, vertex.Z)), ghost.Vertices);
        Assert.Equal(expected.Pieces.Select(piece => piece.Contour), ghost.Pieces.Select(piece => piece.Contour));
        Assert.Equal(expected.Pieces.Select(piece => piece.ChangesExisting), ghost.Pieces.Select(piece => piece.ChangesExisting));
    }

    // CA-H046-2, CU-01: the platform of three branches, and the two halves of the split road as changed.
    [Fact]
    public void EndingOnABuiltSection_ShowsTheTJunction_AndTheSplitRoadAsChanged()
    {
        _plan.PlacePoint(20, 30);
        var resolved = OnTheSection(new Mm2(20_000, 10_000));

        _model.Follow(resolved, Publish());

        Assert.Single(PiecesOf([WithTheClick(resolved)], _network).Pieces, piece => piece.Kind == RoadPieceKind.Junction);
        var pieces = TheGhost().Pieces.Pieces;
        Assert.Equal(3, pieces.Count(piece => piece.ChangesExisting));
        Assert.Equal(1, pieces.Count(piece => !piece.ChangesExisting));
    }

    // CA-H046-2, CU-02: the platform of four branches where the ghost crosses the built road.
    [Fact]
    public void CrossingABuiltSection_ShowsTheCrossing_AndTheSplitRoadAsChanged()
    {
        _plan.PlacePoint(20, 0);
        var resolved = Free(20_000, 20_000);

        _model.Follow(resolved, Publish());

        Assert.Single(PiecesOf([WithTheClick(resolved)], _network).Pieces, piece => piece.Kind == RoadPieceKind.Junction);
        var pieces = TheGhost().Pieces.Pieces;
        Assert.Equal(3, pieces.Count(piece => piece.ChangesExisting));
        Assert.Equal(2, pieces.Count(piece => !piece.ChangesExisting));
    }

    // CA-H046-1: the pieces of the plan as it is placed are cut over the published network too, not an empty one.
    [Fact]
    public void ThePiecesOfThePlacedPlan_ReadTheBuiltNetwork()
    {
        _plan.PlacePoint(20, 0);
        _plan.PlacePoint(20, 20);
        _plan.FinishStroke();

        _model.Follow(null, Publish());

        Assert.Contains(_model.Pieces.Pieces, piece => piece.ChangesExisting);
    }

    // CA-H046-3
    [Fact]
    public void TheSameResolvedPoint_IsNotCutAgain()
    {
        _plan.PlacePoint(20, 30);
        var network = Publish();
        _model.Follow(Free(40_000, 30_000), network);
        var first = _model.Ghost;

        _model.Follow(Free(40_000, 30_000), network);

        Assert.NotNull(first);
        Assert.Same(first, _model.Ghost);
        Assert.Equal(1, _model.GhostCuts);
    }

    // CA-H046-3: with the cursor still, a frame asks the model again and reserves no memory (review r584, m3).
    [Fact]
    public void TheSameResolvedPoint_AllocatesNothing()
    {
        _plan.PlacePoint(20, 30);
        var network = Publish();
        var still = OnTheSection(new Mm2(20_000, 10_000));
        FollowAndRead(still, network);
        FollowAndRead(still, network);
        Assert.NotNull(_model.Ghost);

        var before = GC.GetAllocatedBytesForCurrentThread();
        FollowAndRead(still, network);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0, allocated);
    }

    // CA-H046-3
    [Fact]
    public void AnotherPoint_AnotherNetworkOrAnotherPlan_IsCutAgain()
    {
        _plan.PlacePoint(20, 30);
        var network = Publish();
        _model.Follow(Free(40_000, 30_000), network);

        _model.Follow(Free(40_000, 32_000), network);
        Assert.Equal(2, _model.GhostCuts);

        network = Publish();
        _model.Follow(Free(40_000, 32_000), network);
        Assert.Equal(3, _model.GhostCuts);

        _plan.PlacePoint(30, 30);
        _model.Follow(Free(40_000, 32_000), network);
        Assert.Equal(4, _model.GhostCuts);
    }

    // CA-H046-5: the new geometry is "calculating", with no reasons on it, while what it does not change keeps its class:
    // the other stroke and, where the click goes straight on, the section up to its node (story 079).
    [Theory]
    [InlineData(40_000, 1)]
    [InlineData(30_000, 2)]
    public void TheGhost_IsCalculating_AndWhatItDoesNotChangeKeepsItsClass(int cursorZMm, int unchanged)
    {
        _plan.PlacePoint(0, 60);
        _plan.PlacePoint(20, 60);
        _plan.FinishStroke();
        _plan.PlacePoint(20, 30);
        _plan.PlacePoint(40, 30);
        var evaluation = new PlanEvaluation();
        evaluation.AddPart(PlanPartClass.Buildable);
        evaluation.AddPart(PlanPartClass.Buildable);
        _model.Show(PreviewResult.Success(PlanId, _plan.Version, 0, evaluation));

        _model.Follow(Free(60_000, cursorZMm), null);

        var ghost = TheGhost();
        Assert.Equal(["tools.status.calculating"], ghost.Mark.Texts.Select(key => key.Value));
        Assert.Equal(unchanged, ghost.Pieces.Pieces.Count(piece => piece.Class == PlanMarkClass.Buildable));
        Assert.Equal(ghost.Pieces.Pieces.Length - unchanged, ghost.Pieces.Pieces.Count(piece => piece.Class == PlanMarkClass.Unknown));
    }

    // Rule 11: the ghost is the road the click would make, so a click that places nothing has none.
    [Fact]
    public void WhereTheClickPlacesNoRoad_ThereIsNoGhost()
    {
        _model.Follow(Free(40_000, 30_000), null);
        Assert.Null(_model.Ghost);

        _plan.PlacePoint(20, 30);
        _model.Follow(null, null);
        Assert.Null(_model.Ghost);

        _model.Follow(Free(40_000, 30_000) with { MustComeCloser = true }, null);
        Assert.Null(_model.Ghost);

        _model.Follow(Free(21_000, 30_000), null);
        Assert.Null(_model.Ghost);
    }

    // CA-H046-4: measured, not asserted (the budgets of ADR-0016 D6 and ADR-0017 D9 are read in the output). The
    // stroke in progress is the zigzag of the measure of story 038, and the cursor moves around its 40th point.
    [Fact]
    public void TheGhostOfThePlanOfCA83_IsMeasured()
    {
        for (var i = 0; i < 39; i++)
        {
            _plan.PlacePoint(100 + (i * 25.6), 100 + (i % 2 * 4.5));
        }

        var random = new Random(Seed);
        var cursor = Enumerable.Range(0, Moves + Warmups)
            .Select(_ => Free((int)((100 + (39 * 25.6)) * 1000) + random.Next(-3_000, 3_000), 104_500 + random.Next(-3_000, 3_000)))
            .ToArray();
        var meshes = new PlanMeshCache();
        var assembler = new RoadPlanAssembler(new PieceRules().Types[0].MinWidthMm, 0, TestStrokeLimits.Dirt);
        var (geometry, assembly, mesh) = (new List<double>(), new List<double>(), new List<double>());
        for (var move = 0; move < cursor.Length; move++)
        {
            var clock = Stopwatch.StartNew();
            _model.Follow(cursor[move], null);
            var pieces = TheGhost().Pieces;
            var cut = clock.Elapsed.TotalMilliseconds;
            clock.Restart();
            _ = meshes.Of(pieces, MeshEdgeMm);
            var meshed = clock.Elapsed.TotalMilliseconds;
            var click = WithTheClick(cursor[move]);
            clock.Restart();
            _ = assembler.Assemble([click]);
            if (move >= Warmups)
            {
                assembly.Add(clock.Elapsed.TotalMilliseconds);
                geometry.Add(cut);
                mesh.Add(meshed);
            }
        }

        var ghost = TheGhost().Pieces;
        _output.WriteLine(
            $"pieces: {ghost.Pieces.Length}, vertices: {ghost.Vertices.Length}; geometry {Summary(geometry)} " +
            $"(of it, assembling {Summary(assembly)}); mesh {Summary(mesh)}");
        Assert.Equal(Moves, geometry.Count);
    }

    private static string Summary(List<double> times)
    {
        times.Sort();
        return $"p50 {times[times.Count / 2]:F3} ms, p95 {times[(int)(times.Count * Percentile)]:F3} ms";
    }

    private void FollowAndRead(MagnetResult resolved, PublishedRoadNetwork network)
    {
        _model.Follow(resolved, network);
        _ = _model.Ghost;
        _ = _model.Pieces;
    }

    private PlanGhost TheGhost() => Assert.IsType<PlanGhost>(_model.Ghost);

    private PlanStroke WithTheClick(MagnetResult resolved)
    {
        var current = _plan.CurrentPlanStroke!;
        return new PlanStroke(
            [.. current.Points, resolved.Point], [.. current.Anchors, resolved.Anchor], [.. current.Spans, default(PlanSpan)]);
    }

    private static RoadPieces PiecesOf(IReadOnlyList<PlanStroke> strokes, IRoadNetworkReader roads)
    {
        var rules = new PieceRules();
        var assembled = new RoadPlanAssembler(rules.Types[0].MinWidthMm, 0, TestStrokeLimits.Dirt).Assemble(strokes);
        return RoadPlanPieces.Of(assembled.Plan, roads, rules);
    }

    private static MagnetResult Free(int xMm, int zMm) =>
        new(new Mm2(xMm, zMm), default, MagnetTarget.None) { PointIndex = -1 };

    private MagnetResult OnTheSection(Mm2 foot) =>
        new(foot, new Anchor(AnchorKind.Segment, _section), MagnetTarget.Section) { PointIndex = -1 };

    private PublishedRoadNetwork Publish()
    {
        var registry = new PublisherRegistry();
        registry.Register(new RoadNetworkPublisher(_network));
        registry.Publish(ContextOf(1));
        return Take(registry.View).Shared<PublishedRoadNetwork>()[0];
    }
}

/// <summary><see cref="PieceRules"/> with footbridges of a second road type.</summary>
internal sealed class FootbridgePieceRules : IRoadRulesReader
{
    private readonly PieceRules _rules = new();

    public int MinNodeSpacingMm => _rules.MinNodeSpacingMm;

    public int MaxRoadWidthMm => _rules.MaxRoadWidthMm;

    public JunctionShape JunctionShape => _rules.JunctionShape;

    public JunctionLimits JunctionLimits => _rules.JunctionLimits;

    public RoadElevationRules Elevation => _rules.Elevation;

    public System.Collections.Immutable.ImmutableArray<RoadTypeLimits> Types =>
        [_rules.Types[0], _rules.Types[0] with { IsFootbridge = true }];

    public System.Collections.Immutable.ImmutableArray<TheGrass.ModApi.Numerics.Duration> SurfaceWorkPerM2 => [];

    public RoadFootbridgeRules? Footbridge =>
        new(1, 8_000, 4_000, 2_000, new(default, default, default, default, default));
}
