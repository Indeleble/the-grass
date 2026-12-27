using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Places a single arc by hand, through the same path as the curve modes.</summary>
internal static class ToolPlanArcs
{
    public static string? PlaceArc(
        this ToolPlan plan, double endXMetres, double endZMetres, PlanSpan span, Anchor anchor = default)
    {
        var end = ToolPlan.ToMillimetres(endXMetres, endZMetres);
        return plan.PlaceCurve(new FittedPart(end, span.Primitive, span.IsAdjusted), null, anchor);
    }
}
