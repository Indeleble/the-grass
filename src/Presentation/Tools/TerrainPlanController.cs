#pragma warning disable CA1822 // Empty signatures until the implementation.
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

/// <summary>What the game gives the terrain tool to evaluate a plan as the owner does (ADR-0016 D7 and D8).</summary>
public sealed record TerrainToolWorld(
    TerraformingPlanEvaluator Evaluator, Func<WorldCapture, IWorldReaders> ReadersOf, GridShape Shape)
{
    /// <summary>Where a query runs; each of the two queries of the tool asks for its own.</summary>
    public Func<IPreviewExecutor> NewExecutor { get; init; } = () => new ThreadPreviewExecutor();
}

/// <summary>What the terrain tool holds of the player: the plan, the trench options and the sub-tool.</summary>
public sealed record TerrainTool(ToolPlan Plan, TrenchOptions Trench, ToolOptions Options);

/// <summary>Evaluates and confirms the terrain plan.</summary>
public sealed class TerrainPlanController
{
    public const string ToolId = "terrain";

    private readonly TerrainTool _tool;

    public TerrainPlanController(TerrainTool tool, CaptureBuilder capture, OrderTracker orders, TerrainToolWorld world)
    {
        _tool = tool;
    }

    public ToolPlan Plan => _tool.Plan;

    public PreviewResult? View => null;

    public ConfirmationOutcome? Outcome => null;

    public IReadOnlyList<IReadOnlyList<PlanStroke>> Queued => [];

    public long QueuedVersion => 0;

    public bool HasEvaluatedPlan => false;

    public ImmutableArray<int> Region => [];

    public void Frame()
    {
    }

    public void PollConfirmation()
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
}
