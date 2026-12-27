using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>
/// Story tools 089b1: the level through every short sequence of clicks, areas that come back, steps back, undos and
/// redos. The rules are checked after each action, whatever came before it.
/// </summary>
public class FillOptionsCombinationsTests
{
    private const int LongestSequence = 6;

    private enum Act
    {
        Place,
        DrawArea,
        Finish,
        Return,
        Raise,
        Reopen,
        StepBack,
        Undo,
        Redo,
    }

    // CA-H089b1-5, CA-H089b1-6 and CA-H089b1-7
    [Fact]
    public void AfterAnySequence_TheLevelIsThatOfThePlan()
    {
        var failures = new List<string>();

        var visited = Explore([], failures);

        Assert.True(visited > 1_000, $"Only {visited} sequences were explored.");
        Assert.True(failures.Count == 0, $"{failures.Count}: {string.Join('\n', failures.Take(20))}");
    }

    private static int Explore(Act[] sequence, List<string> failures)
    {
        var visited = 1;
        foreach (var act in Enum.GetValues<Act>())
        {
            var table = Table.After(sequence);
            var before = table.Look();
            if (!table.Do(act))
            {
                continue;
            }

            Act[] longer = [.. sequence, act];
            if (Broken(act, before, table, isLevelRaised: longer.Contains(Act.Raise)) is { } rule)
            {
                failures.Add($"{string.Join(' ', longer)}: {rule}");
            }
            else if (longer.Length < LongestSequence)
            {
                visited += Explore(longer, failures);
            }
        }

        return visited;
    }

    // The rule that the last action broke, or null.
    private static string? Broken(Act act, Seen before, Table table, bool isLevelRaised)
    {
        var after = table.Look();
        return LevelOutOfThePlan(after, isLevelRaised)
            ?? LevelMovedBy(act, before, after)
            ?? (act == Act.DrawArea ? null : NotTakenBack(act, before, table));
    }

    private static string? LevelOutOfThePlan(Seen plan, bool isLevelRaised)
    {
        if (plan.HasContent != plan.Level.HasValue)
        {
            return $"a plan has a level while it has content, and it is {plan}";
        }

        var isOfAnArea = plan.IsDrawing || !plan.HasContent || plan.Areas.Split(' ').Contains($"{plan.Level}");
        return isLevelRaised || isOfAnArea ? null : $"the level is of no area of the plan: {plan}";
    }

    private static string? LevelMovedBy(Act act, Seen before, Seen after)
    {
        var expected = act switch
        {
            Act.Place or Act.Return when before.HasContent => before.Level,
            Act.Raise => before.Level + Table.Step,
            _ => after.Level,
        };
        return after.Level == expected ? null : $"{act} moved the level from {before} to {after}";
    }

    // Undoing the action, or doing again what it undid, gives the plan as it was.
    private static string? NotTakenBack(Act act, Seen before, Table table)
    {
        var opposite = act is Act.StepBack or Act.Undo ? Act.Redo : Act.Undo;
        table.Do(opposite);
        var back = table.Look();
        return back == before ? null : $"{opposite} gave {back} and not {before}";
    }

    /// <summary>What the player can tell of the levels of a plan.</summary>
    private sealed record Seen(int? Level, bool IsDrawing, int Points, string Areas)
    {
        public bool HasContent => IsDrawing || Areas.Length > 0;
    }

    private sealed class Table
    {
        public const int Step = 2_500;

        private const int Metre = 10_000;

        private static readonly (double X, double Z)[] Spots = [(0, 0), (40, 0), (40, 40), (0, 40)];

        private readonly ToolPlan _plan = new(minPointSpacingMm: 1000);
        private readonly FillOptions _fill;

        // Each area comes from another height, so that a level says whose it is.
        private int _groundM = 100;
        private int _returnedM = 200;

        private Table() => _fill = new FillOptions(
            _plan, new FillLimits(HeightStepM: 0.25, MinAreaM2: 4, MinWidthM: 2), _ => _groundM, () => SubTool.Fill);

        public static Table After(IEnumerable<Act> sequence)
        {
            var table = new Table();
            foreach (var act in sequence)
            {
                table.Do(act);
            }

            return table;
        }

        public Seen Look() => new(
            _fill.Level,
            _plan.CurrentStroke.Count > 0,
            _plan.CurrentStroke.Count,
            string.Join(' ', _plan.Strokes.Select(stroke => stroke.Level)));

        // False when the plan ignores the action.
        public bool Do(Act act)
        {
            var version = _plan.Version;
            switch (act)
            {
                case Act.Place:
                    Place();
                    break;
                case Act.DrawArea when _plan.State != PlanState.Drawing:
                    Place();
                    Place();
                    Place();
                    _plan.FinishStroke();
                    break;
                case Act.Finish:
                    _plan.FinishStroke();
                    break;
                case Act.Return:
                    _returnedM++;
                    _plan.Return([Returned()]);
                    break;
                case Act.Raise:
                    _fill.Raise();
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

        private void Place()
        {
            _groundM++;
            var (x, z) = Spots[_plan.CurrentStroke.Count % Spots.Length];
            _plan.PlacePoint(x, z);
        }

        private PlanStroke Returned() =>
            new([new(0, 0), new(40_000, 0), new(40_000, 40_000)]) { SubTool = SubTool.Fill, Level = _returnedM * Metre };
    }
}
