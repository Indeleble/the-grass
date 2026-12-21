using System;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using TheGrass.ModApi.Numerics;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>
/// Story 062: the cut and the triangles of the plan are worked out in the worker of the preview, not in the frame;
/// the same result as in line, the last result drawn while the new one comes, and never one of a superseded version.
/// </summary>
public class PlanMarkModelWorkerTests(ITestOutputHelper output)
{
    private const int NodeSpacingMm = 100;
    private const int CellMm = 1_000;
    private const double MillimetresPerMetre = 1000;

    // Only a limit so a broken worker fails instead of hanging; no test waits for it to pass.
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);

    // CA-H062-1: over the strokes of the property test of story 040 (fixed seed), the pieces, their classes and the
    // triangles worked out in the worker are those worked out in line, in the same order.
    [Fact]
    public void GridStrokes_AreCutAndTriangulatedTheSame_InLineAndOnTheWorker()
    {
        using var worker = new PreviewWorker();
        var random = new Random(39);
        var compared = 0;
        for (var trial = 0; trial < 400; trial++)
        {
            var plan = PlanOf(PlanPieceMeshTests.GridStroke(random));
            var inline = Settled(ModelOf(plan, InlinePreviewWorker.Instance));
            var threaded = Settled(ModelOf(plan, worker));

            AssertSamePieces(inline, threaded, trial);
            AssertSameMesh(MeshOf(inline, InlinePreviewWorker.Instance), MeshOf(threaded, worker), trial);
            compared += inline.Pieces.Length;
        }

        // The 400 strokes give some 870 pieces: the bound only catches a cut that gives none.
        Assert.True(compared > 800, $"Only {compared} pieces compared");
    }

    // CA-H062-2: a click does not cut the plan in the frame; the cut waits in the worker.
    [Fact]
    public void AClick_DoesNotCutThePlanInTheFrame()
    {
        var worker = new ManualWorker();
        var rules = new CountingPieceRules();
        var plan = PlanOfMetres((80, 100), (120, 100));
        var model = new PlanMarkModel(plan, rules, worker);

        _ = model.Pieces;

        Assert.Equal(0, rules.Calls);
        Assert.Equal(1, worker.Waiting);
        Assert.True(model.IsCutting);
        worker.RunNext();
        Assert.NotEmpty(model.Pieces.Pieces);
        Assert.False(model.IsCutting);
    }

    // CA-H063-4: closing the model closes its lane: the cut asked is no longer awaited and never arrives.
    [Fact]
    public void Closing_TheModel_DropsTheCutItAskedFor()
    {
        var worker = new ManualWorker();
        var plan = PlanOfMetres((80, 100), (120, 100));
        var model = new PlanMarkModel(plan, new CountingPieceRules(), worker);
        _ = model.Pieces;

        model.Close();
        worker.RunAll();

        Assert.False(model.IsCutting);
        Assert.Empty(model.Pieces.Pieces);
    }

    // Revisión previa r558, m1: closing the tool while a version is cut does not leave that version uncut; when the
    // tool is opened again without touching the plan, its cut is asked again and arrives.
    [Fact]
    public void AfterClosing_TheCutOfTheSameVersion_IsAskedAgain()
    {
        var worker = new ManualWorker();
        var plan = PlanOfMetres((80, 100), (120, 100));
        var model = new PlanMarkModel(plan, new CountingPieceRules(), worker);
        _ = model.Pieces;
        model.Close();
        worker.RunAll();

        _ = model.Pieces;

        Assert.True(model.IsCutting);
        worker.RunNext();
        Assert.NotEmpty(model.Pieces.Pieces);
    }

    // CA-H062-2: while the new cut comes the last one is drawn; a cut that a newer click superseded is cancelled
    // before it reads anything and is never drawn.
    [Fact]
    public void WhileTheNewCutComes_TheLastIsDrawn_AndASupersededOneNever()
    {
        var worker = new ManualWorker();
        var rules = new CountingPieceRules();
        var plan = PlanOfMetres((80, 100), (120, 100));
        var model = new PlanMarkModel(plan, rules, worker);
        _ = model.Pieces;
        worker.RunNext();
        var first = model.Pieces;
        var calls = rules.Calls;

        plan.PlacePoint(80, 130);
        plan.PlacePoint(120, 130);
        Assert.Same(first, model.Pieces);
        plan.FinishStroke();
        plan.PlacePoint(100, 80);
        plan.PlacePoint(100, 120);
        Assert.Same(first, model.Pieces);

        worker.RunNext();
        Assert.Same(first, model.Pieces);
        Assert.Equal(calls, rules.Calls);

        worker.RunNext();
        Assert.Equal(Expected(plan).Pieces.Length, model.Pieces.Pieces.Length);
        Assert.Equal(0, worker.Waiting);
    }

    // CA-H062-3 (as CA-H040-M1): a cut that fails in the worker is told once for its version, is not asked again
    // every frame, and the marks are still drawn; the next version is cut again.
    [Fact]
    public void ACutThatFailsInTheWorker_IsToldOncePerVersion_AndTheMarksStay()
    {
        var worker = new ManualWorker();
        var rules = new FailingPieceRules();
        var plan = PlanOfMetres((80, 100), (120, 100));
        var model = new PlanMarkModel(plan, rules, worker);
        _ = model.Pieces;
        worker.RunNext();

        var failure = model.PiecesFailure;
        for (var frame = 0; frame < 10; frame++)
        {
            model.Show(null);
            Assert.Empty(model.Pieces.Pieces);
            Assert.Single(model.Marks);
        }

        Assert.NotNull(failure);
        Assert.Same(failure, model.PiecesFailure);
        Assert.Equal(1, rules.Calls);
        Assert.Equal(0, worker.Waiting);

        plan.PlacePoint(80, 130);
        plan.PlacePoint(120, 130);
        _ = model.Pieces;
        worker.RunNext();
        Assert.Equal(2, rules.Calls);
    }

    // CA-H062-4: the triangulation is cancelled between its pieces, and what it kept does not spoil the next mesh.
    [Fact]
    public void ACancelledTriangulation_Stops_AndTheNextMeshIsWhole()
    {
        var pieces = PlanPieceMeshTests.PiecesOf(4_000, [[new(80_000, 100_000), new(120_000, 100_000)], [new(100_000, 80_000), new(100_000, 120_000)]]);
        var cache = new PlanMeshCache();
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();

        Assert.Throws<OperationCanceledException>(() => cache.OfCancellable(pieces, CellMm, cancelled.Token));

        AssertSameMesh(PlanPieceMesh.Of(pieces, CellMm), cache.Of(pieces, CellMm), 0);
    }

    // CA-H062-2: on the plan of 600 m of story 059, what a click costs the frame (asking for the cut, and taking it
    // with its classes when it arrives) is within the budget of ADR-0016 D6; the cut itself runs in the worker. The
    // minimum of several clicks: the load of the machine only adds time.
    [Fact]
    [Trait("Category", "Slow")]
    public void AClickOnThePlanOf600M_CostsTheFrameLessThanTheBudget()
    {
        var worker = new ManualWorker();
        var plan = PlanOfMetres((175, 80), (175, 120));
        foreach (var (x, z) in new[] { (100.0, 100.0), (250, 100), (379.904, 175), (509.808, 100), (659.808, 100) })
        {
            plan.PlacePoint(x, z);
        }

        var model = new PlanMarkModel(plan, new PieceRules(), worker);
        _ = model.Pieces;
        worker.RunAll();
        var (asking, taking) = (double.MaxValue, double.MaxValue);
        for (var click = 1; click <= 7; click++)
        {
            plan.PlacePoint(659.808 + (20 * click), 100);
            asking = Math.Min(asking, FrameMs(model));
            worker.RunAll();
            model.Show(PreviewResult.Success("plan", plan.Version, 0, TwoParts()));
            taking = Math.Min(taking, FrameMs(model));
        }

        output.WriteLine($"A click on the plan of 600 m costs the frame {asking:F3} ms to ask and {taking:F3} ms to take");
        Assert.NotEmpty(model.Pieces.Pieces);
        Assert.True(asking < PlanTriangulationSpeedTests.BudgetMs, $"{asking:F3} ms to ask for the cut");
        Assert.True(taking < PlanTriangulationSpeedTests.BudgetMs, $"{taking:F3} ms to take the cut");
    }

    private static double FrameMs(PlanMarkModel model)
    {
        var start = System.Diagnostics.Stopwatch.GetTimestamp();
        _ = model.Pieces;
        return System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds;
    }

    private static PlanEvaluation TwoParts()
    {
        var evaluation = new PlanEvaluation();
        evaluation.AddPart(PlanPartClass.Buildable);
        evaluation.AddPart(PlanPartClass.Adjusted);
        return evaluation;
    }

    private static PlanMarkModel ModelOf(ToolPlan plan, IPreviewWorker worker)
    {
        var model = new PlanMarkModel(plan, new PieceRules(), worker);
        var evaluation = new PlanEvaluation();
        evaluation.AddPart(PlanPartClass.Adjusted);
        model.Show(PreviewResult.Success("plan", plan.Version, 0, evaluation));
        return model;
    }

    private static PlanPieceSet Settled(PlanMarkModel model)
    {
        Assert.True(SpinWait.SpinUntil(
            () =>
            {
                _ = model.Pieces;
                return !model.IsCutting;
            },
            Deadline));
        return model.Pieces;
    }

    private static PlanMesh MeshOf(PlanPieceSet pieces, IPreviewWorker worker)
    {
        var (lane, cache) = (new PreviewLane<PlanMesh>(worker), new PlanMeshCache());
        lane.Request(1, cancel => cache.OfCancellable(pieces, CellMm, cancel));
        PlanMesh? mesh = null;
        Assert.True(SpinWait.SpinUntil(() => lane.TryCollect(out mesh), Deadline));
        return mesh!;
    }

    private static void AssertSamePieces(PlanPieceSet expected, PlanPieceSet actual, int trial)
    {
        Assert.True(expected.Vertices.SequenceEqual(actual.Vertices), $"Other vertices in trial {trial}");
        Assert.True(expected.Border.SequenceEqual(actual.Border), $"Other border in trial {trial}");
        Assert.Equal(expected.Pieces.Select(piece => piece.Class), actual.Pieces.Select(piece => piece.Class));
        Assert.Equal(Contours(expected), Contours(actual));
    }

    private static void AssertSameMesh(PlanMesh expected, PlanMesh actual, int trial)
    {
        Assert.Equal(expected.Origin, actual.Origin);
        Assert.True(expected.VerticesMm.SequenceEqual(actual.VerticesMm), $"Other mesh vertices in trial {trial}");
        Assert.Equal(expected.Parts.Select(part => part.Class), actual.Parts.Select(part => part.Class));
        Assert.Equal(expected.Parts.Select(part => part.Triangles.ToArray()), actual.Parts.Select(part => part.Triangles.ToArray()));
        Assert.Equal(expected.Parts.Select(part => part.BorderLines.ToArray()), actual.Parts.Select(part => part.BorderLines.ToArray()));
    }

    private static int[][] Contours(PlanPieceSet pieces) => [.. pieces.Pieces.Select(piece => piece.Contour.ToArray())];

    private static RoadPieces Expected(ToolPlan plan)
    {
        var assembled = new RoadPlanAssembler(new PieceRules().Types[0].MinWidthMm, 0, TestStrokeLimits.Dirt)
            .Assemble(PlanConfirmation.StrokesSeen(plan));
        return RoadPlanPieces.Of(assembled.Plan, new NoNetwork(), new PieceRules());
    }

    private static ToolPlan PlanOf(Mm2[] points)
    {
        var plan = new ToolPlan(NodeSpacingMm);
        foreach (var point in points)
        {
            plan.PlacePoint(point.X / MillimetresPerMetre, point.Z / MillimetresPerMetre);
        }

        plan.FinishStroke();
        return plan;
    }

    private static ToolPlan PlanOfMetres(params (double X, double Z)[] stroke)
    {
        var plan = new ToolPlan(NodeSpacingMm);
        foreach (var (x, z) in stroke)
        {
            plan.PlacePoint(x, z);
        }

        plan.FinishStroke();
        return plan;
    }

    /// <summary>The rules of <see cref="PieceRules"/>, counting how many times the cut read the spacing of the nodes.</summary>
    private sealed class CountingPieceRules : IRoadRulesReader
    {
        private readonly PieceRules _rules = new();

        public int Calls { get; private set; }

        public int MinNodeSpacingMm
        {
            get
            {
                Calls++;
                return _rules.MinNodeSpacingMm;
            }
        }

        public int MaxRoadWidthMm => _rules.MaxRoadWidthMm;

        public JunctionShape JunctionShape => _rules.JunctionShape;

        public JunctionLimits JunctionLimits => _rules.JunctionLimits;

        public RoadElevationRules Elevation => _rules.Elevation;

        public ImmutableArray<RoadTypeLimits> Types => _rules.Types;

        public ImmutableArray<Duration> SurfaceWorkPerM2 => _rules.SurfaceWorkPerM2;
    }
}
