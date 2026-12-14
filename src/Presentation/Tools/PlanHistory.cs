using System.Collections.Generic;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Presentation.Tools;

/// <summary>One step of rule 6, which can be done again and taken back.</summary>
internal interface IPlanStep
{
    void Apply(PlanContent content);

    void Revert(PlanContent content);
}

internal sealed class PointPlaced(Mm2 point) : IPlanStep
{
    public void Apply(PlanContent content) => content.Current.Add(point);

    public void Revert(PlanContent content) => content.Current.RemoveAt(content.Current.Count - 1);
}

/// <summary>A stroke of a single point is not kept, but ending it is a step all the same.</summary>
internal sealed class StrokeFinished(PlanStroke stroke) : IPlanStep
{
    private const int FewestPoints = 2;

    public void Apply(PlanContent content)
    {
        content.Current.Clear();
        if (stroke.Points.Count >= FewestPoints)
        {
            content.Strokes.Add(stroke);
        }
    }

    public void Revert(PlanContent content)
    {
        content.Strokes.Remove(stroke);
        content.Current.AddRange(stroke.Points);
    }
}

/// <summary>A withdrawn or rejected plan coming back: it never touches the stroke in progress (rule 8).</summary>
internal sealed class PlanReturned(IReadOnlyList<PlanStroke> strokes) : IPlanStep
{
    public void Apply(PlanContent content) => content.Strokes.AddRange(strokes);

    public void Revert(PlanContent content)
    {
        foreach (var stroke in strokes)
        {
            content.Strokes.Remove(stroke);
        }
    }
}

/// <summary>The steps done and undone on the content of a plan.</summary>
internal sealed class PlanHistory(PlanContent content)
{
    private readonly List<IPlanStep> _done = [];
    private readonly Stack<IPlanStep> _undone = new();

    public bool CanUndo => _done.Count > 0;

    public bool CanRedo => _undone.Count > 0;

    public void Do(IPlanStep step)
    {
        step.Apply(content);
        _done.Add(step);
        _undone.Clear();
    }

    public bool Undo() => CanUndo && TakeBack(_done.Count - 1);

    // A plan that came back after the point does not depend on it, so the point can be taken from under it.
    public bool UndoLastPoint() =>
        content.Current.Count > 0 && TakeBack(_done.FindLastIndex(step => step is PointPlaced));

    public bool Redo()
    {
        if (!_undone.TryPop(out var step))
        {
            return false;
        }

        step.Apply(content);
        _done.Add(step);
        return true;
    }

    public void Clear()
    {
        _done.Clear();
        _undone.Clear();
    }

    private bool TakeBack(int index)
    {
        var step = _done[index];
        _done.RemoveAt(index);
        step.Revert(content);
        _undone.Push(step);
        return true;
    }
}
