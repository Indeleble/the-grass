using System;
using System.Collections.Generic;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>
/// The rules of a terraforming plan, the same for the preview and for the confirmation (ADR-0016 D8). For now only
/// the trench: an excavation along a stroke with a width and a level bottom (interface rules 18 and 19).
/// </summary>
public sealed class TerraformingPlanEvaluator : IPlanEvaluator<TerraformingPlan>
{
    /// <summary>The work of the order, in milliseconds.</summary>
    public const string WorkCost = "terraforming_work";

    /// <summary>Followed by the id of a substrate that is not rock: the earth cut of it, in cm³.</summary>
    public const string CutCostPrefix = "terraforming_cut:";

    /// <summary>The rock cut, which comes out as stone, in cm³.</summary>
    public const string StoneCost = "terraforming_stone";

    /// <summary>A warning: part of the band is already at the bottom or below, and is left as it is. Its parameter
    /// is that surface in m².</summary>
    public const string SegmentNotExcavated = "segment_not_excavated";

    /// <summary>The plan changes no cell.</summary>
    public const string PlanChangesNothing = "plan_changes_nothing";

    /// <param name="substrates">The catalogue, in the order the substrate numbers of the terrain point into.</param>
    /// <param name="substrateIds">Their text ids, in the same order.</param>
    public TerraformingPlanEvaluator(IReadOnlyList<Substrate> substrates, IReadOnlyList<string> substrateIds)
    {
        ArgumentNullException.ThrowIfNull(substrates);
        ArgumentNullException.ThrowIfNull(substrateIds);
    }

    public void Evaluate(in TerraformingPlan plan, IWorldReaders world, PlanEvaluation result) =>
        throw new NotImplementedException();

    /// <summary>The command that orders the plan, with the cells and levels <see cref="Evaluate"/> read.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "CA1822:Mark members as static",
        Justification = "The view arms the command with the same evaluator it evaluated with (ADR-0016 D8).")]
    public ConfirmWorkOrderCommand CommandOf(in TerraformingPlan plan, IWorldReaders world)
    {
        // A stub for the failing test: the whole band of the first stroke, at the bottom, digging or not.
        var stroke = plan.Strokes[0];
        var bottom = world.Terrain.Surface(world.Terrain.Shape.CellContaining(stroke[0])).Units - plan.Level;
        var band = Geometry.StrokeBand.Cells(stroke.AsMemory(), plan.WidthMm, world.Terrain.Shape);
        return new([.. Array.ConvertAll(band, cell => new TargetCell(cell, new Elevation(bottom)))]);
    }
}
