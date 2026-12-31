using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Presentation.Tools;

/// <summary>One step of rule 6, which can be done again and taken back.</summary>
internal interface IPlanStep
{
    void Apply(PlanContent content);

    void Revert(PlanContent content);

    /// <summary>What the step does to the level of the areas; most do nothing.</summary>
    PlanLevels Level(PlanLevels levels) => levels;
}

/// <summary>A step that puts a level of its own, which the player can change while it is in the plan.</summary>
internal interface ILevelStep : IPlanStep
{
    int? OwnLevel { get; set; }

    PlanLevels IPlanStep.Level(PlanLevels levels) =>
        OwnLevel is { } level ? levels with { InForce = new(level, this) } : levels;
}

/// <summary>A level and the step that put it.</summary>
internal readonly record struct PlanLevel(int Value, IPlanStep Source);

/// <summary>The level of the areas after some steps, null where none put any.</summary>
/// <param name="InForce">That of the area in progress, if there is one, and of the next.</param>
/// <param name="Settled">What it would be without the area in progress.</param>
internal readonly record struct PlanLevels(PlanLevel? InForce, PlanLevel? Settled)
{
    /// <summary>Whether a plan that comes back says the level once the area in progress is gone.</summary>
    public bool NeedsReturned => Settled is null || (InForce != Settled && InForce?.Source is PointPlaced);
}

/// <summary>One click: a point, with the line or the whole arc that reaches it (rule 6).</summary>
/// <param name="size">The size this point gives the stroke: only the point that makes its first part has one. The
/// step keeps it, so that doing it again does not take the size chosen by then.</param>
internal sealed class PointPlaced(Mm2 point, Anchor anchor, PlanSpan span, StrokeSize? size = null) : ILevelStep
{
    /// <summary>The sub-tool it was clicked with.</summary>
    public SubTool? SubTool { get; init; }

    /// <summary>The level it puts, if it is the first of an area in an empty plan.</summary>
    public int? OwnLevel { get; set; }

    public void Apply(PlanContent content)
    {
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
    }
}

/// <summary>A click after the size changed: it ends the stroke in progress at its last point and starts another
/// there, which the click goes on. One step (rule 6).</summary>
/// <param name="ended">The stroke in progress as it was, with its size.</param>
/// <param name="next">The click, with the size of the new stroke.</param>
/// <param name="alongside">What the tool changes of its options with the cut; null when nothing.</param>
internal sealed class StrokeCut(PlanStroke ended, PointPlaced next, IPlanStep? alongside) : IPlanStep
{
    public void Apply(PlanContent content)
    {
        content.ClearCurrent();
        content.Strokes.Add(ended);
        content.Add(ended.Points[^1], ended.Anchors[^1], default);
        next.Apply(content);
        alongside?.Apply(content);
    }

    public void Revert(PlanContent content)
    {
        content.ClearCurrent();
        content.Strokes.Remove(ended);
        content.Load(ended);
        alongside?.Revert(content);
    }
}

/// <summary>A curve of two arcs, which one click placed: a single step (rule 6).</summary>
internal sealed class TwoArcsPlaced(IPlanStep first, PointPlaced second) : IPlanStep
{
    public void Apply(PlanContent content)
    {
        first.Apply(content);
        second.Apply(content);
    }

    public void Revert(PlanContent content)
    {
        second.Revert(content);
        first.Revert(content);
    }
}

/// <summary>A finished stroke opened again as the stroke in progress, maybe reversed; it goes back to its place.</summary>
internal sealed class StrokeReopened(PlanStroke stroke, PlanStroke reopened, int index) : ILevelStep
{
    /// <summary>The level of the area, if it is one.</summary>
    public int? OwnLevel { get; set; }

    public void Apply(PlanContent content)
    {
        content.Strokes.RemoveAt(index);
        content.Load(reopened);
    }

    public void Revert(PlanContent content)
    {
        content.ClearCurrent();
        content.Strokes.Insert(index, stroke);
    }
}

/// <summary>A stroke too small to keep is dropped, but ending it is a step all the same.</summary>
internal sealed class StrokeFinished(PlanStroke stroke, bool isKept) : IPlanStep
{
    private bool _emptiesPlan;

    public void Apply(PlanContent content)
    {
        content.ClearCurrent();
        if (isKept)
        {
            content.Strokes.Add(stroke);
        }

        _emptiesPlan = content.Strokes.Count == 0;
    }

    // A dropped area leaves the same as if it had never been drawn.
    public PlanLevels Level(PlanLevels levels)
    {
        if (_emptiesPlan)
        {
            return default;
        }

        var left = isKept ? levels.InForce : levels.Settled;
        return new(left, left);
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
    /// <summary>The level of its last area, if it is the one that says it without the area in progress.</summary>
    public int? OwnLevel { get; init; }

    // Of several that came back over the same area in progress, the last one says it.
    public PlanLevels Level(PlanLevels levels)
    {
        if (OwnLevel is not { } level)
        {
            return levels;
        }

        var own = new PlanLevel(level, this);
        return new(Over(levels.InForce, own), Over(levels.Settled, own));
    }

    private static PlanLevel Over(PlanLevel? present, PlanLevel own) =>
        present is { Source: not PlanReturned } kept ? kept : own;

    public void Apply(PlanContent content)
    {
        content.Strokes.AddRange(strokes);
    }

    public void Revert(PlanContent content)
    {
        foreach (var stroke in strokes)
        {
            content.Strokes.Remove(stroke);
        }
    }
}

/// <summary>A change of option of the tool: it leaves the content of the plan alone.</summary>
internal sealed class OptionAdjusted(Action apply, Action revert) : IPlanStep
{
    public void Apply(PlanContent content) => apply();

    public void Revert(PlanContent content) => revert();
}

/// <summary>A change of the level that a step put: without that step under it, it does nothing.</summary>
internal sealed class LevelChanged(IPlanStep source, int level) : IPlanStep
{
    public void Apply(PlanContent content)
    {
    }

    public void Revert(PlanContent content)
    {
    }

    public PlanLevels Level(PlanLevels levels) => new(Changed(levels.InForce), Changed(levels.Settled));

    private PlanLevel? Changed(PlanLevel? present) =>
        present is { } own && own.Source == source ? own with { Value = level } : present;
}

/// <summary>The steps done and undone on the content of a plan.</summary>
internal sealed class PlanHistory(PlanContent content)
{
    private readonly List<IPlanStep> _done = [];
    private readonly Stack<IPlanStep> _undone = new();
    private readonly Dictionary<SubTool, Func<Action>> _options = [];
    private readonly Dictionary<IPlanStep, Action> _held = [];

    public bool CanUndo => _done.Count > 0;

    public bool CanRedo => _undone.Count > 0;

    /// <summary>Always worked out from the steps that are done, whatever the order in which others left.</summary>
    public PlanLevels Levels { get; private set; }

    /// <summary>The sub-tool of what the plan holds; null while it is empty.</summary>
    public SubTool? Drawn => content.Current.Count > 0 ? content.CurrentSubTool
        : content.Strokes.Count > 0 ? content.Strokes[0].SubTool
        : null;

    /// <summary>An option of a sub-tool that goes with its plan.</summary>
    /// <param name="hold">Holds the value as it is, and returns what puts it back.</param>
    public void Keep(SubTool subTool, Func<Action> hold) => _options[subTool] = hold;

    public void Do(IPlanStep step)
    {
        Move(step, step.Apply);
        _done.Add(step);
        _undone.Clear();
        WorkOutLevels();
    }

    public bool Undo() => CanUndo && TakeBack(_done.Count - 1);

    // A plan that came back after the point does not depend on it, so the point can be taken from under it. A
    // reopened stroke was the last click of the stroke in progress: no point placed before it can go first.
    public bool UndoLastPoint() =>
        content.Current.Count > 0 && TakeBack(_done.FindLastIndex(
            step => step is PointPlaced or TwoArcsPlaced or StrokeCut or StrokeReopened));

    public bool Redo()
    {
        if (!_undone.TryPop(out var step))
        {
            return false;
        }

        Move(step, step.Apply);
        _done.Add(step);
        WorkOutLevels();
        return true;
    }

    public void Clear()
    {
        _done.Clear();
        _undone.Clear();
        _held.Clear();
        WorkOutLevels();
    }

    // The step that empties the plan holds the option of its sub-tool, and gives it back when it fills the plan again:
    // meanwhile the player may have chosen another, which is not a step with an empty plan (rule 9).
    private void Move(IPlanStep step, Action<PlanContent> move)
    {
        var before = Drawn;
        var held = before is { } drawn && _options.TryGetValue(drawn, out var hold) ? hold() : null;
        move(content);
        if (before is null)
        {
            if (Drawn is not null && _held.TryGetValue(step, out var restore))
            {
                restore();
            }
        }
        else if (Drawn is null && held is not null)
        {
            _held[step] = held;
        }
    }

    private bool TakeBack(int index)
    {
        var step = _done[index];
        if (step is ILevelStep { OwnLevel: not null } own)
        {
            // Its later changes may stay under it, where they do nothing: doing it again has to give them back.
            own.OwnLevel = Levels.InForce?.Value;
        }

        _done.RemoveAt(index);
        Move(step, step.Revert);
        _undone.Push(step);
        WorkOutLevels();
        return true;
    }

    private void WorkOutLevels() =>
        Levels = _done.Aggregate(default(PlanLevels), (levels, step) => step.Level(levels));
}
