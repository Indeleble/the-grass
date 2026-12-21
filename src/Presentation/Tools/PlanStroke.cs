using System;
using System.Collections.Generic;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Presentation.Tools;

/// <summary>The line or arc from one point of a plan stroke to the next, as the tool resolved it (ADR-0016 D3).</summary>
/// <param name="IsAdjusted">The part leaves what the player asked for to keep the minimum radius.</param>
public readonly record struct PlanSpan(Primitive Primitive, bool IsAdjusted = false)
{
    public bool IsArc => Primitive.SagittaMm != 0;
}

/// <summary>Which end of a stroke a click is on.</summary>
public enum StrokeEnd
{
    Start,
    End,
}

/// <summary>A finished stroke of a plan, in whole millimetres (ADR-0016 D2).</summary>
/// <remarks>Compared by reference: two equal strokes of a plan are still two.</remarks>
public sealed class PlanStroke
{
    /// <summary>A stroke of points alone: no anchors, and a line between each two.</summary>
    public PlanStroke(IEnumerable<Mm2> points)
    {
        Points = [.. points];
        Anchors = [];
        Spans = [];
    }

    /// <param name="anchors">One per point.</param>
    /// <param name="spans">One fewer than the points: the i-th joins the points i and i + 1.</param>
    /// <exception cref="ArgumentException">The anchors or the spans do not match the points.</exception>
    public PlanStroke(IEnumerable<Mm2> points, IEnumerable<Anchor> anchors, IEnumerable<PlanSpan> spans)
    {
        Points = [.. points];
        Anchors = [.. anchors];
        Spans = [.. spans];
    }

    public IReadOnlyList<Mm2> Points { get; }

    /// <summary>What each point is attached to; <c>default</c> when nothing.</summary>
    public IReadOnlyList<Anchor> Anchors { get; }

    /// <summary>One fewer than <see cref="Points"/> (none for a single point).</summary>
    public IReadOnlyList<PlanSpan> Spans { get; }

    public bool HasArcs => throw new NotImplementedException();

    /// <summary>The same stroke walked the other way: points and anchors reversed, and each arc bending the other way.</summary>
    public PlanStroke Reversed() => throw new NotImplementedException();
}

/// <summary>What the steps of a plan change.</summary>
internal sealed class PlanContent
{
    public List<PlanStroke> Strokes { get; } = [];

    public List<Mm2> Current { get; } = [];
}
