using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terrain;

#pragma warning disable CA1822 // Signatures only.
namespace TheGrass.Presentation.Tools;

/// <summary>What the game gives the ditch tool to evaluate a plan.</summary>
public sealed record DitchToolWorld(DitchPlanEvaluator Evaluator, GridShape Shape)
{
    /// <summary>Where a query runs; each of the two queries of the tool asks for its own.</summary>
    public Func<IPreviewExecutor>? NewExecutor { get; init; }
}

/// <summary>What the ditch tool holds of the player: its own plan, the options and the type it traces.</summary>
public sealed record DitchTool(ToolPlan Plan, DitchOptions Options, int TypeId);

public sealed class DitchPlanController(
    DitchTool tool, CaptureBuilder capture, OrderTracker orders, DitchToolWorld world)
{
    public const string ToolId = "ditches";

    private readonly CaptureBuilder _capture = capture;
    private readonly OrderTracker _orders = orders;
    private readonly DitchToolWorld _world = world;

    public ToolPlan Plan => tool.Plan;

    public PreviewResult? View => null;

    public DitchPlanPreview? Detail => null;

    public ConfirmationOutcome? Outcome => null;

    public IReadOnlyList<IReadOnlyList<PlanStroke>> Queued => [];

    public long QueuedVersion => 0;

    public static DitchLimits LimitsOf(DitchType type) => new(0, 0, 0, 0, 0, 0, 0, 0, type.DefaultSlope);

    public void PollConfirmation()
    {
    }

    public void Frame()
    {
    }

    public void PublicationApplied(ImmutableArray<int> builtFor)
    {
    }

    public void ReadOrders(StepPublication publication)
    {
    }

    public void Confirm()
    {
    }

    public ImmutableArray<int> DeclareRegion() => [];
}
