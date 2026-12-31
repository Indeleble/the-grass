using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>The ways one click goes on a stroke in progress.</summary>
public enum ClickShape
{
    Line,
    SnappedLine,
    Arc,
    TwoArcs,
}

/// <summary>Places arcs by hand, through the same path as the curve modes.</summary>
internal static class ToolPlanArcs
{
    private const int SagittaMm = 500;

    public static string? PlaceArc(
        this ToolPlan plan, double endXMetres, double endZMetres, PlanSpan span, Anchor anchor = default)
    {
        var end = ToolPlan.ToMillimetres(endXMetres, endZMetres);
        return plan.PlaceCurve(new FittedPart(end, span.Primitive, span.IsAdjusted), null, anchor);
    }

    /// <summary>One click at that point of the X axis; the first of a stroke has no part to bend.</summary>
    public static string? Click(this ToolPlan plan, ClickShape shape, int xMetres)
    {
        var end = ToolPlan.ToMillimetres(xMetres, 0);
        if (plan.CurrentStroke.Count == 0 || shape == ClickShape.Line)
        {
            return plan.PlacePoint(end, default);
        }

        var last = plan.CurrentStroke[^1];
        var join = new Mm2((last.X + end.X) / 2, (last.Z + end.Z) / 2);
        var arc = new Primitive(SagittaMm);
        return shape switch
        {
            ClickShape.SnappedLine => plan.PlacePoint(end, new Anchor(AnchorKind.Node, 7)),
            ClickShape.Arc => plan.PlaceCurve(new FittedPart(end, arc, false), null, default),
            _ => plan.PlaceCurve(new FittedPart(join, arc, false), new FittedPart(end, arc, false), default),
        };
    }
}
