using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>
/// Story obras-hidraulicas 015d: the intake and slope through every short sequence of clicks, cuts, strokes opened
/// again, steps back, undos and redos. The rules are checked after each action, whatever came before it.
/// </summary>
public class DitchOptionsCombinationsTests
{
    private const int LongestSequence = 7;

    // Clicks this far apart leave their cell each time; those a metre apart, only every other time.
    private const int FarMetres = 10;
    private const int NearMetres = 1;

    private enum Act
    {
        Place,
        Finish,
        Deepen,
        ShallowIntake,
        Reopen,
        StepBack,
        Undo,
        Redo,
    }

    [Theory]
    [InlineData(ClickShape.Line, FarMetres)]
    [InlineData(ClickShape.SnappedLine, FarMetres)]
    [InlineData(ClickShape.Arc, FarMetres)]
    [InlineData(ClickShape.TwoArcs, FarMetres)]
    [InlineData(ClickShape.Line, NearMetres)]
    public void AfterAnySequence_EachStrokeHasItsOwnIntakeAndSlope(ClickShape shape, int metresApart)
    {
        var failures = new List<string>();

        var visited = Explore(new(shape, metresApart), [], failures);

        Assert.True(visited > 1_000, $"Only {visited} sequences were explored.");
        Assert.True(failures.Count == 0, $"{failures.Count}: {string.Join('\n', failures.Take(20))}");
    }

    private static int Explore(Clicks clicks, Act[] sequence, List<string> failures)
    {
        var visited = 1;
        foreach (var act in Enum.GetValues<Act>())
        {
            var table = Table.After(clicks, sequence);
            var before = table.Look();
            if (!table.Do(act))
            {
                continue;
            }

            Act[] longer = [.. sequence, act];
            if (Broken(act, before, table) is { } rule)
            {
                failures.Add($"{string.Join(' ', longer)}: {rule}");
            }
            else if (longer.Length < LongestSequence)
            {
                visited += Explore(clicks, longer, failures);
            }
        }

        return visited;
    }

    // The rule that the last action broke, or null.
    private static string? Broken(Act act, Seen before, Table table) =>
        (act == Act.Redo ? null : ChangedByOpening(before, table.Look()))
        ?? (act == Act.Place ? WrongAfterCut(before, table.Look()) ?? WrongWithoutCut(before, table.Look()) : null)
        ?? (table.HoldsWhatFinishingDrops ? "a finished stroke has no faces" : null)
        ?? NotTakenBack(act, before, table);

    // A click that ends a stroke leaves it as it was, and starts one whose intake is its depth.
    private static string? WrongAfterCut(Seen before, Seen after)
    {
        var isCut = after.Finished.Length > before.Finished.Length;
        return !isCut || (after.Finished[^1] == before.InProgress && after.InProgress is { IntakeDepth: null })
            ? null
            : $"the cut gave {after} from {before}";
    }

    // A click that ends nothing goes on with the same intake and slope, whatever size it gives the stroke.
    private static string? WrongWithoutCut(Seen before, Seen after) =>
        after.Finished.Length > before.Finished.Length || before.Points == 0 || after.InProgress == before.InProgress
            ? null
            : $"the click gave {after} from {before}";

    // A finished stroke that is the one in progress again is as it was. Doing an opening again also gives back what
    // was changed after it, which the other rule checks.
    private static string? ChangedByOpening(Seen before, Seen after)
    {
        var isOpened = after.Finished.Length < before.Finished.Length && after.InProgress is not null;
        return !isOpened || before.Finished.Contains(after.InProgress!.Value)
            ? null
            : $"the stroke opened again is {after.InProgress} and not one of {before}";
    }

    // Undoing the action, or doing again what it undid, gives the plan as it was. What is chosen with an empty plan is
    // no step, so there is nothing to give back.
    private static string? NotTakenBack(Act act, Seen before, Table table)
    {
        if (before.IsEmpty)
        {
            return null;
        }

        var opposite = act is Act.StepBack or Act.Undo ? Act.Redo : Act.Undo;
        table.Do(opposite);
        var back = table.Look();
        return back.ToString() == before.ToString() ? null : $"{opposite} gave {back} and not {before}";
    }

    /// <summary>What the player can tell of the intakes and slopes of a plan.</summary>
    private sealed record Seen(
        int Depth, int Intake, int Points, StrokeSize? Size, StrokeBed? InProgress, StrokeBed[] Finished)
    {
        public bool IsEmpty => Points == 0 && Finished.Length == 0;

        public override string ToString() =>
            $"depth {Depth}, intake {Intake}, {Points} points of {Size} [{InProgress}], finished [{string.Join(' ', Finished)}]";
    }

    private sealed record Clicks(ClickShape Shape, int MetresApart);

    private sealed class Table
    {
        private readonly ToolPlan _plan = new(minPointSpacingMm: 1_000);
        private readonly DitchOptions _ditch;
        private readonly Clicks _clicks;

        private int _nextX;

        private Table(Clicks clicks)
        {
            _clicks = clicks;
            _ditch = new DitchOptions(
                _plan,
                new DitchLimits(0.2, 1, 0.5, 0.2, 1, 0.5, 0.05, 1.5, new Ratio(0, 1)),
                new DitchSteps(0.1, 0.1, 0.05, 0.001, 0.05));
        }

        public bool HoldsWhatFinishingDrops => _plan.Strokes.Any(stroke => !_plan.WouldKeep(stroke));

        public static Table After(Clicks clicks, IEnumerable<Act> sequence)
        {
            var table = new Table(clicks);
            foreach (var act in sequence)
            {
                table.Do(act);
            }

            return table;
        }

        public Seen Look() => new(
            _ditch.Depth,
            _ditch.IntakeDepth,
            _plan.CurrentStroke.Count,
            _plan.CurrentPlanStroke?.Size,
            _plan.CurrentPlanStroke?.Bed,
            [.. _plan.Strokes.Select(stroke => stroke.Bed!.Value)]);

        // False when the plan ignores the action.
        public bool Do(Act act)
        {
            var version = _plan.Version;
            switch (act)
            {
                case Act.Place:
                    _nextX += _clicks.MetresApart;
                    _plan.Click(_clicks.Shape, _nextX);
                    break;
                case Act.Finish:
                    _plan.FinishStroke();
                    break;
                // With an empty plan the size is no step, in any tool: an undo from before it writes over it.
                case Act.Deepen when _plan.HasContent:
                    _ditch.Deepen();
                    break;
                case Act.ShallowIntake:
                    _ditch.ShallowIntake();
                    break;
                case Act.Reopen when _plan.State == PlanState.Planned:
                    _plan.Reopen(_plan.Strokes[0], StrokeEnd.End);
                    break;
                case Act.StepBack:
                    _plan.TryStepBack();
                    break;
                case Act.Undo:
                    _plan.Undo();
                    break;
                case Act.Redo:
                    _plan.Redo();
                    break;
            }

            return _plan.Version != version;
        }
    }
}
