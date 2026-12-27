using System;
using System.Collections.Generic;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Presentation.Tools;

/// <summary>One step of rule 6, which can be done again and taken back.</summary>
internal interface IPlanStep
{
    void Apply(PlanContent content);

    void Revert(PlanContent content);
}

/// <summary>One click: a point, with the line or the whole arc that reaches it (rule 6).</summary>
/// <param name="size">The size this point gives the stroke: only the point that makes its first part has one. The
/// step keeps it, so that doing it again does not take the size chosen by then.</param>
internal sealed class PointPlaced(Mm2 point, Anchor anchor, PlanSpan span, StrokeSize? size = null) : IPlanStep
{
    /// <summary>The sub-tool it was clicked with.</summary>
    public SubTool? SubTool { get; init; }

    /// <summary>What it does to an option of the tool, if anything.</summary>
    public PlanOption? Option { get; init; }

    public void Apply(PlanContent content)
    {
        Option?.Apply();
        content.Add(point, anchor, span);
        content.CurrentSubTool ??= SubTool;
        content.CurrentSize = size ?? content.CurrentSize;
    }

    public void Revert(PlanContent content)
    {
        content.RemoveLast();
        if (size is not null)
        {
            content.CurrentSize = null;
        }

        if (content.Current.Count == 0)
        {
            content.CurrentSubTool = null;
        }

        Option?.Revert();
    }
}

/// <summary>A click after the size changed: it ends the stroke in progress at its last point and starts another
/// there, which the click goes on. One step (rule 6).</summary>
/// <param name="ended">The stroke in progress as it was, with its size.</param>
/// <param name="next">The click, with the size of the new stroke.</param>
internal sealed class StrokeCut(PlanStroke ended, PointPlaced next) : IPlanStep
{
    public void Apply(PlanContent content)
    {
        content.ClearCurrent();
        content.Strokes.Add(ended);
        content.Add(ended.Points[^1], ended.Anchors[^1], default);
        next.Apply(content);
    }

    public void Revert(PlanContent content)
    {
        content.ClearCurrent();
        content.Strokes.Remove(ended);
        content.Load(ended);
    }
}

/// <summary>A finished stroke opened again as the stroke in progress, maybe reversed; it goes back to its place.</summary>
internal sealed class StrokeReopened(PlanStroke stroke, PlanStroke reopened, int index) : IPlanStep
{
    /// <summary>What it does to an option of the tool, if anything.</summary>
    public PlanOption? Option { get; init; }

    public void Apply(PlanContent content)
    {
        Option?.Apply();
        content.Strokes.RemoveAt(index);
        content.Load(reopened);
    }

    public void Revert(PlanContent content)
    {
        content.ClearCurrent();
        content.Strokes.Insert(index, stroke);
        Option?.Revert();
    }
}

/// <summary>A stroke too small to keep is dropped, but ending it is a step all the same.</summary>
internal sealed class StrokeFinished(PlanStroke stroke, bool isKept) : IPlanStep
{
    public void Apply(PlanContent content)
    {
        content.ClearCurrent();
        if (isKept)
        {
            content.Strokes.Add(stroke);
        }
    }

    public void Revert(PlanContent content)
    {
        content.Strokes.Remove(stroke);
        content.Load(stroke);
    }
}

/// <summary>A withdrawn or rejected plan coming back: it never touches the stroke in progress (rule 8).</summary>
internal sealed class PlanReturned(IReadOnlyList<PlanStroke> strokes) : IPlanStep
{
    /// <summary>What it does to an option of the tool, if anything.</summary>
    public PlanOption? Option { get; init; }

    public void Apply(PlanContent content)
    {
        Option?.Apply();
        content.Strokes.AddRange(strokes);
    }

    public void Revert(PlanContent content)
    {
        foreach (var stroke in strokes)
        {
            content.Strokes.Remove(stroke);
        }

        Option?.Revert();
    }
}

/// <summary>A change of option of the tool: it leaves the content of the plan alone.</summary>
internal sealed class OptionAdjusted(Action apply, Action revert) : IPlanStep
{
    public void Apply(PlanContent content) => apply();

    public void Revert(PlanContent content) => revert();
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

    // A plan that came back after the point does not depend on it, so the point can be taken from under it. A
    // reopened stroke was the last click of the stroke in progress: no point placed before it can go first.
    public bool UndoLastPoint() =>
        content.Current.Count > 0 && TakeBack(_done.FindLastIndex(step => step is PointPlaced or StrokeCut or StrokeReopened));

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
