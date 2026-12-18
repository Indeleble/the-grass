using System;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terrain;

#pragma warning disable CA1822 // Stub of the red phase; removed with the implementation.
namespace TheGrass.Presentation.Tools;

/// <summary>What the game gives the roads tool to evaluate a plan as the owner does (ADR-0016 D7 and D8).</summary>
/// <param name="Rules">The rules the owner evaluates with; null if the game has none, and then nothing is evaluated.</param>
/// <param name="ReadersOf">The readers of a capture.</param>
/// <param name="Shape">The map, to know which chunks a plan touches.</param>
public sealed record RoadToolWorld(
    IRoadRulesReader? Rules, Func<WorldCapture, IWorldReaders> ReadersOf, GridShape Shape)
{
    /// <summary>Where a query runs; each of the two queries of the tool asks for its own.</summary>
    public Func<IPreviewExecutor> NewExecutor { get; init; } = () => new ThreadPreviewExecutor();

    public Func<IRoadRulesReader, IPlanEvaluator<RoadPlan>> EvaluatorFor { get; init; } =
        rules => new RoadPlanEvaluator(rules);
}

/// <summary>Stub: the red tests of herramientas 025 come first.</summary>
public sealed class RoadPlanController
{
    public RoadPlanController(ToolPlan plan, CaptureBuilder capture, OrderTracker orders, RoadToolWorld world)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(capture);
        ArgumentNullException.ThrowIfNull(orders);
        ArgumentNullException.ThrowIfNull(world);
        Plan = plan;
    }

    public ToolPlan Plan { get; }

    public PreviewResult? View => null;

    public ConfirmationOutcome? Outcome => null;

    public void Frame()
    {
    }

    public void PublicationApplied()
    {
    }

    public void Confirm()
    {
    }

    public Mm2? NextProblem() => null;

    public ViewInterest Declare(ViewInterest current) => current;
}
