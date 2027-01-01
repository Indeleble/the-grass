using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Numerics;
using TheGrass.Presentation.Text;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// The ditch tool between the publication and the terrain tool (story obras-hidraulicas 016a). To what every
/// <see cref="ToolPlanFeed"/> does it adds the state of the panel and the band of each stroke. It belongs to the view
/// thread.
/// </summary>
public sealed class DitchToolFeed : ToolPlanFeed
{
    private readonly DitchPlanController _controller;
    private readonly GridShape _shape;

    private bool _seen;
    private bool _pending;
    // Whether the plan has a stroke that is evaluated, kept for the version it was worked out for.
    private (int Version, bool Any) _evaluated = (-1, false);

    private PlanPieceSet _bands = PlanPieceSet.Empty;
    private (int Version, bool IsPending) _drawn = (-1, false);
    private bool _groundChanged;

    public DitchToolFeed(ISimulationView view, DitchPlanController controller, GridShape shape)
        : base(view)
    {
        ArgumentNullException.ThrowIfNull(controller);
        ArgumentNullException.ThrowIfNull(shape);
        (_controller, _shape) = (controller, shape);
    }

    public override PreviewResult? Result => _controller.View;

    public override long QueuedVersion => _controller.QueuedVersion;

    /// <summary>The key of what the status of the panel says of the last confirmation; null if nothing.</summary>
    public TextKey? Status => Outcome is { Result: ConfirmationResult.Returned } returned
        ? DitchRejectionTexts.Of(returned.Reason)
        : RoadRejectionTexts.StatusOf(Outcome);

    /// <summary>What the panel shows while the tool rules it; empty with the tool closed.</summary>
    public PanelPlanState State => !IsOpen
        ? PanelPlanState.Empty
        : new(Summary, IsCalculating, Plan.HasContent, Plan.CanUndo, Plan.CanRedo)
        {
            Queued = _controller.Queued.Count,
            Outcome = Status,
        };

    /// <summary>The line of each stroke of each order still queued, in metres of the map.</summary>
#pragma warning disable CA1822
    public IReadOnlyList<IReadOnlyList<IReadOnlyList<Vector2>>> QueuedAxes() => [];
#pragma warning restore CA1822

    protected override ToolPlan Plan => _controller.Plan;

    protected override bool HasEvaluatedPlan
    {
        get
        {
            if (_evaluated.Version != Plan.Version)
            {
                _evaluated = (Plan.Version, PlanConfirmation.StrokesSeen(Plan).Any(Plan.WouldKeep));
            }

            return _evaluated.Any;
        }
    }

    protected override ConfirmationOutcome? LastOutcome => _controller.Outcome;

    /// <summary>Called every frame, after the frames of the roads and the terrain tools.</summary>
    /// <param name="active">The open tool; null with none.</param>
    /// <returns>True if what the panel shows changed since the last frame.</returns>
    public bool Frame(ToolKind? active)
    {
        var open = active == ToolKind.Ditches;
        // With no tool open no unconfirmed plan is seen (layout tools, rule 7); the plan itself stays.
        _seen = active is not null;
        _pending = _seen && !open;
        return RunFrame(open);
    }

    /// <summary>The band of each stroke, as wide as its ditch and of no class, empty with no tool open; null while
    /// nothing changed. On new ground the same bands come as another set: the view lays only a new one on it.</summary>
    public DitchDrawing? TakeDrawing()
    {
        var wanted = (Version: _seen ? Plan.Version : -1, _pending);
        if (!_groundChanged && _drawn == wanted)
        {
            return null;
        }

        if (_groundChanged || _drawn.Version != wanted.Version)
        {
            _bands = _seen ? Bands() : PlanPieceSet.Empty;
        }

        (_drawn, _groundChanged) = (wanted, false);
        return new(_bands, _pending);
    }

    protected override void ReadPublication(StepPublication publication)
    {
        _controller.ReadOrders(publication);
        _controller.PublicationApplied(publication.ToolRegionChunks);
        // With no band drawn there is nothing to lay again.
        _groundChanged |= !_bands.Pieces.IsEmpty && HasRelief(publication.Chunks);
    }

    protected override void PollConfirmation() => _controller.PollConfirmation();

    protected override ImmutableArray<int> DeclareRegion() => _controller.DeclareRegion();

    protected override void EvaluatePlan() => _controller.Frame();

    protected override void ConfirmPlan() => _controller.Confirm();

    private static bool HasRelief(ChunkDeltaSet chunks)
    {
        foreach (var header in chunks.Headers)
        {
            if (header.Layer == TerrainViewLayers.Relief)
            {
                return true;
            }
        }

        return false;
    }

    private PlanPieceSet Bands()
    {
        var builder = new PieceSetBuilder();
        foreach (var stroke in PlanConfirmation.StrokesSeen(Plan))
        {
            if (stroke.Size is { } size)
            {
                var rings = StrokeBand.Outline(stroke.Points.ToArray(), size.WidthMm, _shape);
                builder.Add(rings, PlanMarkClass.Unknown);
            }
        }

        return builder.ToSet();
    }
}
