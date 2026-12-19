using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Preview;

namespace TheGrass.Presentation.Tools;

/// <summary>One cost of a plan: the id of the item (work included) and how much, in its base unit.</summary>
public readonly record struct CostLine(string ItemId, long Amount);

/// <summary>
/// What the panel reads of one answer of the preview. 'Game' cannot name the working state of the simulation, so the
/// owner of the plan boils the <see cref="PreviewResult"/> down to this (parts not buildable, parts with a warning, costs).
/// </summary>
/// <param name="QueryFailed">The query failed: there is no evaluation, and no counts or costs.</param>
public sealed record PlanSummary(int Problems, int Warnings, IReadOnlyList<CostLine> Costs, bool QueryFailed)
{
    /// <summary>The panel's view of an answer of the preview.</summary>
    public static PlanSummary Of(PreviewResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        if (result.Evaluation is not { } evaluation)
        {
            return new PlanSummary(0, 0, [], QueryFailed: true);
        }

        return new PlanSummary(
            evaluation.Parts.Count(part => part.Class == PlanPartClass.NotBuildable),
            evaluation.Parts.Count(IsWarning),
            [.. evaluation.Costs.Select(cost => new CostLine(cost.ItemId, cost.Amount))],
            QueryFailed: false);
    }

    // A part that is adjusted, or that is buildable but carries a reason, warns without blocking.
    private static bool IsWarning(PlanPart part) =>
        part.Class == PlanPartClass.Adjusted || (part.Class == PlanPartClass.Buildable && !part.Reasons.IsEmpty);
}
