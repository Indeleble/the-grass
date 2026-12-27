using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

/// <summary>A line or an arc of a section, walked one way.</summary>
internal readonly record struct RowStep(int Section, int Primitive, bool IsForward, Mm2 Start, Mm2 End, int SagittaMm)
{
    public int StartPoint => IsForward ? Primitive : Primitive + 1;

    public int EndPoint => IsForward ? Primitive + 1 : Primitive;

    /// <summary>How it arrives at its end.</summary>
    public JointWay AtItsEnd => new(Start, End, SagittaMm);

    /// <summary>How it arrives at its start, walked back.</summary>
    public JointWay AtItsStart => new(End, Start, -SagittaMm);
}

/// <summary>The lines and arcs of a row. In a closed one, a ring, the first goes on from the last.</summary>
internal readonly record struct PlanRow(List<RowStep> Steps, bool IsClosed);

/// <summary>The sections of a plan put back in the strokes they were cut from at their nodes (story 079).</summary>
internal sealed class PlanRows
{
    private readonly RoadPlan _plan;
    private readonly IRoadRulesReader _rules;

    // Only looked up, never walked.
    private readonly Dictionary<Mm2, List<(int Section, bool IsStart)>> _ends = [];

    public PlanRows(RoadPlan plan, IRoadRulesReader rules)
    {
        (_plan, _rules) = (plan, rules);
        for (var i = 0; i < plan.Sections.Length; i++)
        {
            AddEnd(plan.Sections[i].Stroke.Points[0].Position, (i, true));
            AddEnd(plan.Sections[i].Stroke.Points[^1].Position, (i, false));
        }
    }

    /// <summary>Every section in one row, which has one at least. A ring starts at the first of its sections.</summary>
    public IEnumerable<PlanRow> All()
    {
        var known = new HashSet<int>();
        for (var i = 0; i < _plan.Sections.Length; i++)
        {
            if (!known.Add(i))
            {
                continue;
            }

            var first = new Way(i, true);
            List<Way> row = [first, .. Walk(first, known)];
            var isClosed = After(row[^1]) == first;
            if (!isClosed)
            {
                var before = Walk(new(i, false), known);
                before.Reverse();
                row.InsertRange(0, before.ConvertAll(way => way with { IsForward = !way.IsForward }));
            }

            yield return new([.. row.SelectMany(StepsOf)], isClosed);
        }
    }

    private void AddEnd(Mm2 position, (int Section, bool IsStart) end)
    {
        if (!_ends.TryGetValue(position, out var ends))
        {
            _ends[position] = ends = [];
        }

        ends.Add(end);
    }

    // The sections that go on from the end of that one, in order.
    private List<Way> Walk(Way from, HashSet<int> known)
    {
        var row = new List<Way>();
        for (var next = After(from); next is { } way && known.Add(way.Section); next = After(way))
        {
            row.Add(way);
        }

        return row;
    }

    // The only other section that ends there or, where more roads meet, the only one that goes on along the tangent.
    private Way? After(Way way)
    {
        var last = StepsOf(way).Last();
        var others = _ends[last.End].Where(end => end != (way.Section, !way.IsForward))
            .Select(end => new Way(end.Section, end.IsStart))
            .ToList();
        if (others.Count > 1)
        {
            var curve = _rules.StrokeLimitsOf(_plan.Sections[way.Section].TypeId).Curve;
            others = others.FindAll(other => StraightStroke.AreTangent(last.AtItsEnd, StepsOf(other).First().AtItsStart, curve));
        }

        return others.Count == 1 ? others[0] : null;
    }

    private IEnumerable<RowStep> StepsOf(Way way)
    {
        var stroke = _plan.Sections[way.Section].Stroke;
        var count = stroke.Primitives.Length;
        for (var k = 0; k < count; k++)
        {
            var i = way.IsForward ? k : count - 1 - k;
            var (start, end, sagitta) = (stroke.Points[i].Position, stroke.Points[i + 1].Position, stroke.Primitives[i].SagittaMm);

            yield return way.IsForward
                ? new(way.Section, i, true, start, end, sagitta)
                : new(way.Section, i, false, end, start, -sagitta);
        }
    }

    private readonly record struct Way(int Section, bool IsForward);
}
