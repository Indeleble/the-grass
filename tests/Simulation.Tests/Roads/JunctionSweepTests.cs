using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using static TheGrass.Simulation.Tests.Roads.CutUnfinishedRoadGame;

namespace TheGrass.Simulation.Tests.Roads;

/// <summary>
/// Story herramientas-de-trazado 127: every edit of a road at one or two junctions, close to each other or not, whatever the
/// works of each road are at; over the mounted game of 114. What is left is what drawing it afresh would leave.
/// </summary>
public sealed class JunctionSweepTests
{
    private const int StepsToBuild = 10;
    private const int StepsToEnd = 40;
    private const int BendReachMm = 5_500;
    private const int Ground = 100_000;

    private static readonly Func<int, int, int> Hillside = (x, z) => x + (z / 2);

    private static readonly Mm2 West = new(12_000, 32_000);
    private static readonly Mm2 Bend = new(36_000, 32_000);

    // The roads there are, and last the one that is added. Close junctions are seven metres apart.
    private static readonly Dictionary<string, Line[]> Layouts = new()
    {
        ["T and a fourth road"] = [Through, South(29_000), North(29_000)],
        ["T and a close T"] = [Through, South(29_000), North(36_000)],
        ["X with a close T"] = [Through, South(29_000), North(29_000), South(36_000)],
        ["two close with a third"] = [Through, South(29_000), North(36_000), South(43_000)],
        ["two apart with one between"] = [Through, South(29_000), North(43_000), South(36_000)],
        ["bend and a third road"] = [ToTheBend, South(36_000), North(36_000)],
        ["bend and a close T"] = [ToTheBend, South(36_000), North(29_000)],
        ["T with a close T on its branch"] = [ToTheBend, South(36_000), North(36_000), South(29_000)],
        ["bend beside a T with a third road"] = [ToTheBend, South(36_000), South(29_000), North(36_000)],
    };

    private static Line Through => new(West, new(54_000, 32_000), new(54_000, 28_000));

    private static Line ToTheBend => new(Bend, West, new(12_000, 28_000));

    public static TheoryData<string> LayoutNames => [.. Layouts.Keys];

    // CA-H127-3
    [Theory]
    [MemberData(nameof(LayoutNames))]
    [Trait("Category", "Slow")]
    public void EditAnyRoadOfAnyJunction_LeavesWhatDrawingItAfreshWould(string layout)
    {
        var lines = Layouts[layout];
        var cases = Choices(lines.Length - 1).SelectMany(works => EditsOf(works).Select(edit => (Works: works, Edit: edit)));
        var results = new ConcurrentBag<(string Case, string Fault)>();
        Parallel.ForEach(cases, new() { MaxDegreeOfParallelism = 4 }, tried =>
            results.Add(($"{string.Join(" ", tried.Works)}: {tried.Edit}", FaultOf(lines, tried.Works, tried.Edit))));

        var faults = results.Where(result => result.Fault.Length > 0 && result.Fault[0] != '(')
            .Select(result => $"{result.Case}: {result.Fault}").Order().ToList();
        var skipped = results.Count(result => result.Fault.StartsWith('('));
        Assert.True(faults.Count == 0, $"{faults.Count} of {results.Count}, {skipped} skipped\n{string.Join("\n", faults)}");
        Assert.InRange(skipped, 0, results.Count / 2);
    }

    private static string FaultOf(Line[] lines, Works[] works, Edit edit)
    {
        if (Begun(lines, works) is not { } game || !LayAll(game, Unbegun(lines, works)))
        {
            return "(cannot be drawn)";
        }

        var afresh = Afresh(lines, works, edit);
        var before = game.Hash();
        var (accepted, outcome) = Apply(game, lines, edit);
        if (accepted != outcome.Applied)
        {
            return $"preview {accepted}, {outcome.Reason.Id}";
        }

        if (!outcome.Applied)
        {
            return before != game.Hash() ? "changed by a rejection" : afresh is null ? "(cannot be edited)" : "rejected in excess";
        }

        return OrphanOf(game) ?? FaultOnceBuilt(game, afresh);
    }

    private static string FaultOnceBuilt(CutUnfinishedRoadGame game, CutUnfinishedRoadGame? afresh)
    {
        var ground = GroundOf(game);
        game.Run(StepsToEnd);
        if (game.Live.Any(section => section.Condition.State != RoadSectionState.Built))
        {
            return "never built";
        }

        if (afresh is null)
        {
            return "";
        }

        afresh.Run(StepsToEnd);
        var differ = Enumerable.Range(0, Side * Side)
            .Where(cell => game.LevelOf(new(cell)) != afresh.LevelOf(new(cell)) && !IsAtABend(game, new(cell)))
            .Where(cell => IsUnderARoad(game, new(cell)) || game.LevelOf(new(cell)) == ground[cell])
            .Select(cell => $"({cell % Side},{cell / Side}) {game.LevelOf(new(cell)) - afresh.LevelOf(new(cell))}")
            .ToList();

        return differ.Count == 0 ? "" : $"{differ.Count} cells differ: {string.Join(" ", differ.Take(12))}";
    }

    private static int[] GroundOf(CutUnfinishedRoadGame game) =>
        [.. Enumerable.Range(0, Side * Side).Select(cell => game.LevelOf(new(cell)))];

    // Past the roads there are only banks, which the first order makes: they may differ, but somebody makes them.
    private static bool IsUnderARoad(CutUnfinishedRoadGame game, CellIndex cell) => game.Live.Any(section =>
        4 * RoadPlanTopology.ClosestOn(game.Network.Axis(section.Id), CentreOf(cell)).SquaredDistanceMm2
            < (long)section.WidthMm * section.WidthMm);

    // Under both roads of a corner the later order prevails, whichever that is; and a ramp close to it ends at its node, which
    // a road that was cut keeps when what cut it goes.
    private static bool IsAtABend(CutUnfinishedRoadGame game, CellIndex cell) => game.Live
        .SelectMany(section => new[] { section.Start, section.End })
        .GroupBy(node => node)
        .Where(node => node.Count() == 2)
        .Any(node => RoadPlanTopology.SquaredDistance(game.Network.Node(node.Key).Position, CentreOf(cell)) <= (long)BendReachMm * BendReachMm);

    // The order of a road that is not there, or one that still goes with a node where no road ends.
    private static string? OrphanOf(CutUnfinishedRoadGame game)
    {
        var live = game.Live.ToList();
        var nodes = live.SelectMany(section => new[] { section.Start.Value, section.End.Value }).ToHashSet();
        var ofTheRoads = live.Select(section => game.Network.WorkOrderOf(section.Id)).OfType<WorkOrderId>().ToHashSet();
        foreach (var id in Enumerable.Range(1, 200).Select(value => new WorkOrderId(value)))
        {
            if (!game.Orders.TryGetState(id, out var state) || state != WorkOrderState.ConfirmedNotStarted)
            {
                continue;
            }

            if (!ofTheRoads.Contains(id))
            {
                return $"order {id.Value} of no road";
            }

            if (game.Orders.NodesOf(id).Any(node => !nodes.Contains(node.NodeId)))
            {
                return $"order {id.Value} at a node that is gone";
            }
        }

        return null;
    }

    // The same, with the roads not begun drawn after the edit. Null if they do not fit then.
    private static CutUnfinishedRoadGame? Afresh(Line[] lines, Works[] works, Edit edit)
    {
        var isOfOneNotBegun = edit.Kind != EditKind.Add && works[edit.Road] == Works.NotBegun;
        var game = Begun(lines, works)!;
        if (!isOfOneNotBegun && !Apply(game, lines, edit).Outcome.Applied)
        {
            return null;
        }

        // A road moved by its end still goes through the nodes others made on it.
        if (isOfOneNotBegun && edit is { Kind: EditKind.Move, Road: 0 })
        {
            return null;
        }

        var left = Unbegun(lines, works).Where(line => !isOfOneNotBegun || line != lines[edit.Road]).ToList();
        if (isOfOneNotBegun && edit.Kind == EditKind.Move)
        {
            left.Add(lines[edit.Road] with { End = lines[edit.Road].Moved, HeightAt = lines[edit.Road].End });
        }

        return LayAll(game, left) ? game : null;
    }

    private static IEnumerable<Line> Unbegun(Line[] lines, Works[] works) =>
        lines.Zip(works).Where(road => road.Second == Works.NotBegun).Select(road => road.First);

    // Null if one cannot be drawn.
    private static CutUnfinishedRoadGame? Begun(Line[] lines, Works[] works)
    {
        var game = new CutUnfinishedRoadGame(Hillside);
        var roads = lines.Zip(works).ToList();
        if (!LayAll(game, roads.Where(road => road.Second is Works.Finished or Works.Replaced).Select(road => road.First)))
        {
            return null;
        }

        game.Run(StepsToBuild);
        var begun = roads.Where(road => road.Second == Works.Begun).Select(road => road.First).ToList();
        if (!LayAll(game, begun))
        {
            return null;
        }

        for (var step = 0; begun.Count > 0 && step < StepsToBuild
            && !game.Live.Any(section => section.Condition.State == RoadSectionState.UnderConstruction); step++)
        {
            game.Run(1);
        }

        return roads.Where(road => road.Second == Works.Replaced).All(road => Move(game, road.First).Outcome.Applied) ? game : null;
    }

    private static bool LayAll(CutUnfinishedRoadGame game, IEnumerable<Line> lines) =>
        lines.All(line => game.Build(PlanOf(line)).Applied);

    private static (bool Accepted, CommandOutcome Outcome) Apply(CutUnfinishedRoadGame game, Line[] lines, Edit edit)
    {
        if (edit.Kind == EditKind.Add)
        {
            var plan = PlanOf(lines[^1]);
            return (RoadPlanLimits.IsConfirmable(game.Preview(plan)), game.Build(plan));
        }

        var line = lines[edit.Road];
        if (edit.Kind == EditKind.Move)
        {
            return Move(game, line);
        }

        var road = SectionAt(game, line).Road;
        var outcome = edit.Kind == EditKind.Cancel ? game.Cancel(road) : game.Dismantle(road);

        return (outcome.Applied, outcome);
    }

    private static (bool Accepted, CommandOutcome Outcome) Move(CutUnfinishedRoadGame game, Line line)
    {
        var node = game.NodeAt(line.End);

        return (RoadPlanLimits.IsConfirmable(game.PreviewMove(node, line.Moved)), game.Move(node, line.Moved));
    }

    private static RoadSection SectionAt(CutUnfinishedRoadGame game, Line line) => game.Live.Last(section =>
        new[] { section.Start, section.End }.Any(node =>
            game.Network.Node(node).Position is var at && (at == line.End || at == line.Moved)));

    private static RoadPlan PlanOf(Line line) =>
        Sloped(line.Start, line.End, HeightAt(line.Start), HeightAt(line.HeightAt ?? line.End));

    private static int HeightAt(Mm2 at) => Ground + Hillside(at.X, at.Z);

    private static IEnumerable<Works[]> Choices(int roads) => roads == 0
        ? [[]]
        : Choices(roads - 1).SelectMany(first => Enum.GetValues<Works>().Select(last => (Works[])[.. first, last]));

    private static IEnumerable<Edit> EditsOf(Works[] works) => works
        .SelectMany((of, road) => new[]
        {
            of is Works.Finished ? default(Edit?) : new Edit(EditKind.Cancel, road),
            new Edit(EditKind.Dismantle, road),
            of is Works.Replaced ? default(Edit?) : new Edit(EditKind.Move, road),
        })
        .OfType<Edit>()
        .Append(new Edit(EditKind.Add, works.Length));

    private static Line South(int x) => new(new(x, 32_000), new(x, 54_000), new(x + 3_000, 53_000));

    private static Line North(int x) => new(new(x, 32_000), new(x, 12_000), new(x - 3_000, 13_000));

    /// <param name="Moved">Where a move takes its end.</param>
    /// <param name="HeightAt">Where its end takes its height, if not there: a move keeps it.</param>
    private readonly record struct Line(Mm2 Start, Mm2 End, Mm2 Moved, Mm2? HeightAt = null);

    private readonly record struct Edit(EditKind Kind, int Road);

    private enum EditKind
    {
        Cancel,
        Dismantle,
        Move,
        Add,
    }

    private enum Works
    {
        NotBegun,
        Begun,
        Finished,
        Replaced,
    }
}
