using System.Collections.Generic;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Presentation.Tools;

/// <summary>A finished stroke of a plan, in whole millimetres (ADR-0016 D2).</summary>
/// <remarks>Compared by reference: two equal strokes of a plan are still two.</remarks>
public sealed class PlanStroke(IEnumerable<Mm2> points)
{
    public IReadOnlyList<Mm2> Points { get; } = [.. points];
}

/// <summary>What the steps of a plan change.</summary>
internal sealed class PlanContent
{
    public List<PlanStroke> Strokes { get; } = [];

    public List<Mm2> Current { get; } = [];
}
