using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>A ditch tool over the published ground of <see cref="TerrainHarness"/>, whose own tool is not used.
/// </summary>
internal sealed class DitchHarness
{
    private readonly TerrainHarness _ground;

    public DitchHarness(bool holdTheView = false, bool holdTheGhost = false)
    {
        _ground = new TerrainHarness { Occupancy = (byte)CellOccupancy.None };
        _ground.Register(new BuiltDitches(this));
        Plan = new ToolPlan(1_000);
        Options = new DitchOptions(
            Plan,
            DitchPlanController.LimitsOf(Types.Get(0)),
            new DitchSteps(0.1, 0.1, 0.05, 0.001, 0.05));
        // The controller asks first for the executor of the view, then for that of the revalidation and then for that
        // of the ghost.
        var asked = 0;
        var world = new DitchToolWorld(new DitchPlanEvaluator(Types, new PieceRules()), TerrainHarness.Shape)
        {
            NewExecutor = () =>
            {
                var executor = new HeldExecutor((holdTheView && asked == 0) || (holdTheGhost && asked == GhostExecutor));
                Held ??= executor;
                if (asked++ == GhostExecutor)
                {
                    Ghost = executor;
                }

                return executor;
            },
        };
        Controller = new DitchPlanController(
            new DitchTool(Plan, Options, TypeId: 0), _ground.Capture, _ground.Orders, world);
    }

    private const int GhostExecutor = 2;

    public static IContentTable<DitchType> Types { get; } = new EarthDitches();

    public ToolPlan Plan { get; }

    /// <summary>The ditches already built, as published.</summary>
    public PublishedDitches Built { get; private set; } = new([]);

    public DitchOptions Options { get; }

    public DitchPlanController Controller { get; }

    public TerrainHarness Ground => _ground;

    public HeldExecutor? Held { get; private set; }

    public HeldExecutor? Ghost { get; private set; }

    public System.Collections.Generic.List<BuildDitchCommand> Sent =>
        [.. _ground.Inbox.Submitted.Cast<BuildDitchCommand>()];

    public void Publish()
    {
        _ground.Publish();
        Controller.PublicationApplied(TerrainHarness.AllChunksRegion);
    }

    /// <summary>Declares, publishes and takes the answer, as some frames of the game do.</summary>
    public void See()
    {
        Controller.DeclareRegion();
        Publish();
        Controller.Frame();
    }

    public void ConfirmAndWait()
    {
        Controller.Confirm();
        Controller.Frame();
    }

    public void Draw(params (double X, double Z)[] points)
    {
        foreach (var (x, z) in points)
        {
            Assert.Null(Plan.PlacePoint(x, z));
        }
    }

    public void DrawStroke(params (double X, double Z)[] points)
    {
        Draw(points);
        Plan.FinishStroke();
    }

    /// <summary>A level ditch already built along a row, between the centres of two cells.</summary>
    public void Build(int row, int fromColumn, int toColumn, int depth)
    {
        var columns = Enumerable.Range(fromColumn, toColumn - fromColumn + 1).ToArray();
        var z = CentreOf(row);
        Built = new([
            new PublishedDitch(
                Id: 1, TypeId: 0, WidthMm: 500, [new(CentreOf(fromColumn), z), new(CentreOf(toColumn), z)],
                [.. columns.Skip(1).Select(_ => new PublishedDitchFace(
                    GridResolve.CellSizeMm, TerrainHarness.Ground - depth))],
                [.. columns.Select(column => new CellIndex((row * TerrainHarness.Shape.WidthCells) + column))]),
        ]);
    }

    private static int CentreOf(int cell) => (cell * GridResolve.CellSizeMm) + (GridResolve.CellSizeMm / 2);

    /// <summary>A finished trench over the cells of a column, which a ditch stops at.</summary>
    public void DigTrench(int column, int fromRow = 18, int toRow = 22)
    {
        CellIndex[] cells =
        [
            .. Enumerable.Range(fromRow, toRow - fromRow + 1)
                .Select(row => new CellIndex((row * TerrainHarness.Shape.WidthCells) + column)),
        ];
        foreach (var row in Enumerable.Range(fromRow, toRow - fromRow + 1))
        {
            _ground.Hollow.Add((column, row));
        }

        var works = _ground.Works;
        var floor = new Elevation(TerrainHarness.Ground - (2 * TerrainHarness.Metre));
        // An order is published as dug only with the shape it was drawn with.
        var x = (column * GridResolve.CellSizeMm) + (GridResolve.CellSizeMm / 2);
        var shape = new ExcavationShape(
            [new(x, fromRow * GridResolve.CellSizeMm), new(x, (toRow + 1) * GridResolve.CellSizeMm)],
            GridResolve.CellSizeMm, floor);
        var order = works.Create(
            [new(SegmentTask.Cut, new Duration(1_000), [.. cells.Select(cell => new TargetCell(cell, floor))])],
            cells, shapes: [shape]);
        var segment = works.Segments.Of(order)[0];
        Assert.True(works.TryMove(order, WorkOrderState.Started));
        Assert.True(works.TryMove(segment, SegmentState.InProgress));
        Assert.True(works.TryMove(segment, SegmentState.Finished));
        Assert.True(works.TryMove(order, WorkOrderState.Finished));
    }

    /// <summary>The order given comes back turned down with that reason. The publication of the ground hands it to
    /// the shared tracker.</summary>
    public void Reject(ReasonCode reason, int order = 1)
    {
        _ground.Outcomes.Add(new CommandOutcome(
            new CommandTicket(CommandOrigin.Player, default, order), Applied: false, reason, ResultValue: 0));
        Publish();
        Controller.PollConfirmation();
    }

    // The game publishes the ditches even with none, and the evaluator asks for them.
    private sealed class BuiltDitches(DitchHarness harness) : IStatePublisher
    {
        public string PublisherId => "ditches.traces";

        public void Publish(in PublishContext context, PublicationWriter writer) => writer.Share(harness.Built);
    }

    private sealed class EarthDitches : IContentTable<DitchType>
    {
        public int Count => 1;

        public bool Contains(int id) => id == 0;

        public int IdOf(string textId) => 0;

        public DitchType Get(int id) => new()
        {
            MinWidthCm = 20,
            MaxWidthCm = 100,
            WidthCm = 50,
            MinDepthUnits = 2_000,
            MaxChosenDepthUnits = 10_000,
            DepthUnits = 5_000,
            MinIntakeDepthUnits = 500,
            MaxDepthUnits = 15_000,
            DefaultSlope = new Ratio(0, 1),
            MinCurveRadiusMm = 5_000,
        };

        public string TextIdOf(int id) => "earth";

        public string OriginOf(int id) => "base";
    }
}

/// <summary>Inline, or held until the test finishes it, to see a plan that is still being calculated.</summary>
internal sealed class HeldExecutor(bool held) : IPreviewExecutor
{
    private readonly InlinePreviewExecutor _inline = new();
    private System.Func<PreviewResult>? _waiting;

    /// <summary>How many queries it has been given.</summary>
    public int Started { get; private set; }

    public void Start(System.Func<PreviewResult> job)
    {
        Started++;
        if (held)
        {
            _waiting = job;
        }
        else
        {
            _inline.Start(job);
        }
    }

    public void Finish() => _inline.Start(_waiting!);

    public bool TryTake([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out PreviewResult? result) =>
        _inline.TryTake(out result);
}
