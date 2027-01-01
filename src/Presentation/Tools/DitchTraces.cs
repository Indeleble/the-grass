using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.Preview;

namespace TheGrass.Presentation.Tools;

/// <summary>The strokes of a plan of ditches as the traces the evaluator takes.</summary>
internal static class DitchTraces
{
    private const int MillimetresPerCentimetre = 10;

    /// <summary>One trace for each of those strokes that finishing them would keep.</summary>
    public static ImmutableArray<DitchTrace> Of(ToolPlan plan, int typeId, IEnumerable<PlanStroke> strokes)
    {
        PlanStroke[] kept = [.. strokes.Where(plan.WouldKeep)];

        return [.. kept.Select(stroke => TraceOf(stroke, typeId) with { CutFrom = CutFromIn(kept, stroke) })];
    }

    // None if the one that was cut is no longer in the plan.
    private static DitchCutPoint? CutFromIn(PlanStroke[] strokes, PlanStroke stroke)
    {
        if (stroke.CutFrom is not var (key, at))
        {
            return null;
        }

        var cut = Array.FindIndex(strokes, other => other.Key == key);

        return cut < 0 ? null : new(cut, at);
    }

    // A stroke that is evaluated has two points or more, and so the size and the bed of its sub-tool.
    private static DitchTrace TraceOf(PlanStroke stroke, int typeId)
    {
        var (size, bed) = (stroke.Size!.Value, stroke.Bed!.Value);
        var drawn = new Stroke(
            stroke.Points.Select(point => new StrokePoint(point)).ToArray(),
            stroke.Spans.Select(span => span.Primitive).ToArray());
        var profile = new DitchProfile(size.WidthMm / MillimetresPerCentimetre, size.Depth, false, false);

        return new(drawn, typeId, profile, bed.Slope, bed.IntakeDepth, bed.LevelChoice);
    }
}
