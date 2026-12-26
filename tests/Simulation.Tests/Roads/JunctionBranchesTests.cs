using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using static TheGrass.Simulation.Tests.Roads.CutUnfinishedRoadGame;

namespace TheGrass.Simulation.Tests.Roads;

/// <summary>
/// Story herramientas-de-trazado 125: which roads at a node make it a junction, before and after a command that takes them
/// away or moves them, and what the ones not begun ask for then; over the mounted game of 114.
/// </summary>
public sealed class JunctionBranchesTests
{
    private const int StepsToBuild = 10;
    private const int Junction = 3;
    private const int Ground = 100_000;

    private static readonly Mm2 Node = new(32_500, 32_300);

    // The far end of each road, and where a move takes it. The first two go on through the node.
    private static readonly (Mm2 End, Mm2 Moved)[] Ways =
    [
        (new(12_000, 32_000), new(12_000, 38_000)),
        (new(54_000, 32_000), new(54_000, 26_000)),
        (new(33_000, 54_000), new(39_000, 54_000)),
        (new(32_000, 12_000), new(26_000, 12_000)),
    ];

    // One in ten eastwards and one in twenty southwards.
    private static readonly Func<int, int, int> Hillside = (x, z) => x + (z / 2);

    // CA-H125-5: the road that goes leaves the node with both its parts at once.
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(false, true)]
    public void Remove_TheRoadARoadNotStartedLeavesFrom_LeavesTheLevelsOfTheOtherAlone(bool isFinished, bool cancels)
    {
        var through = Along(Ways[0].End, new(Ways[1].End.X, Ways[0].End.Z));
        var branch = Along(new(32_500, 32_000), Ways[2].End);
        var alone = new CutUnfinishedRoadGame(Hillside);
        var game = new CutUnfinishedRoadGame(Hillside);
        var road = new RoadId(game.MustBuild(through).ResultValue);
        if (isFinished)
        {
            // What it dug stays, so the other game digs it too.
            var same = new RoadId(alone.MustBuild(through).ResultValue);
            alone.Run(StepsToBuild);
            Assert.True(alone.Dismantle(same).Applied);
            game.Run(StepsToBuild);
        }

        var expected = LevelsAsked(alone, alone.Lay(branch));
        var left = game.Lay(branch);
        Assert.NotEqual(expected, LevelsAsked(game, left));

        Assert.True((cancels ? game.Cancel(road) : game.Dismantle(road)).Applied);

        Assert.Equal(expected, LevelsAsked(game, left));
    }

    // CA-H125-6: two roads at a node are a bend, and moving one of them leaves the other as it was.
    [Fact]
    public void Move_TheFarEndOfARoadOfABend_KeepsTheOrderOfTheOther()
    {
        var game = new CutUnfinishedRoadGame(Hillside);
        game.Lay(Along(Node, Ways[0].End));
        var other = game.Lay(Along(Node, Ways[2].End));
        var order = game.Network.WorkOrderOf(other);

        Assert.True(game.Move(game.NodeAt(Ways[0].End), Ways[0].Moved).Applied);

        Assert.Equal(order, game.Network.WorkOrderOf(other));
    }

    // CA-H125-7: a road not begun asks for the platform when the ones left are three or more, and otherwise the ground ends as
    // if it had been drawn after all that was done to the finished ones. While they are a bend nobody asks again in vain.
    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [Trait("Category", "Slow")]
    public void EditAnyRoadsOfANode_LeavesThoseNotBegunWithAPlatformOnlyIfItIsAJunction(int count)
    {
        List<string> wrong = [];
        var (tried, rejected) = (0, 0);
        foreach (var branches in Combinations(count))
        {
            tried++;
            var game = Drawn(branches);
            if (!AppliesAll(game, branches, wrong))
            {
                rejected++;
            }
            else if (!(IsJunction(branches) ? IsBuiltOnThePlatform(game, branches) : AsksWhatItWouldAlone(game, branches)))
            {
                wrong.Add($"{Described(branches)}: wrong levels");
            }
        }

        Assert.True(wrong.Count == 0, $"{wrong.Count}\n{string.Join("\n", wrong)}");

        // CA-H126-1
        Assert.True(rejected == 0, $"{rejected} rejected of {tried}");
    }

    // CA-H130-1: a road shorter than the platform is still a road when the others at its node change.
    [Theory]
    [InlineData(Edit.Delete)]
    [InlineData(Edit.Move)]
    public void Edit_ARoadBesideOneShorterThanThePlatform_LeavesThemAPlatform(Edit edit)
    {
        // Drawn first, while its node was no junction.
        var stub = Along(Node, new(27_759, 30_887));
        var game = new CutUnfinishedRoadGame(Hillside);
        game.Lay(stub);
        game.Lay(PlanOf(3));
        game.Lay(PlanOf(1));
        game.Lay(PlanOf(2));
        var alone = new CutUnfinishedRoadGame(Hillside);
        alone.Lay(stub);
        alone.Lay(PlanOf(3));
        alone.Lay(PlanOf(1));
        if (edit == Edit.Move)
        {
            alone.Lay(PlanOf(2, isMoved: true));
        }

        Assert.True(Applies(game, 2, edit));

        Assert.Equal(LevelsAsked(alone), LevelsAsked(game));
    }

    // CA-H126-2: the road is moved past others not begun, whose platform changes with it, on steep slopes and at any angle.
    [Fact]
    [Trait("Category", "Slow")]
    public void Move_ARoadOfAJunctionAnywhere_IsAppliedWhereverItCouldBeDrawnAfresh()
    {
        const int Trials = 400;
        var results = new ConcurrentBag<(int Trial, bool Fits, bool IsAccepted, bool IsApplied)>();
        Parallel.For(0, Trials, new() { MaxDegreeOfParallelism = 4 }, trial =>
        {
            if (MoveAtRandom(trial) is { } result)
            {
                results.Add((trial, result.Fits, result.IsAccepted, result.IsApplied));
            }
        });

        var faults = results.Where(result => result.IsAccepted != result.IsApplied || result.Fits != result.IsApplied).Order();
        Assert.True(!faults.Any(), $"{faults.Count()} of {results.Count}\n{string.Join("\n", faults)}");
        Assert.InRange(results.Count(result => result.IsApplied), Trials / 20, Trials);
    }

    // Null if the roads cannot be drawn to begin with.
    private static (bool Fits, bool IsAccepted, bool IsApplied)? MoveAtRandom(int trial)
    {
        var random = new Random(1_260 + trial);
        var (east, south) = (random.Next(-200, 201), random.Next(-200, 201));
        int Slope(int x, int z) => (int)(((long)x * east / 100) + ((long)z * south / 100));
        RoadPlan To(Mm2 end, Mm2 heightAt) =>
            Sloped(Node, end, Ground + Slope(Node.X, Node.Z), Ground + Slope(heightAt.X, heightAt.Z));
        Mm2 Anywhere() => new(random.Next(12_000, 54_001), random.Next(12_000, 54_001));
        var finished = random.Next(0, 3);
        Mm2[] ends = [.. Enumerable.Range(0, random.Next(3, 5)).Select(_ => Anywhere())];
        var (moved, to) = (ends[^1], Anywhere());
        bool Draws(CutUnfinishedRoadGame game, IEnumerable<Mm2> some) => some.All(end => game.Build(To(end, end)).Applied);
        var (game, afresh) = (new CutUnfinishedRoadGame(Slope), new CutUnfinishedRoadGame(Slope));
        if (!Draws(game, ends.Take(finished)) || !Draws(afresh, ends.Take(finished)))
        {
            return null;
        }

        game.Run(StepsToBuild);
        afresh.Run(StepsToBuild);

        // One close to another road joins it or goes on along it instead.
        if (!Draws(game, ends.Skip(finished)) || !EndsAt(game, moved))
        {
            return null;
        }

        var fits = Draws(afresh, ends.Skip(finished).SkipLast(1)) && DrawsOne(afresh, To(to, moved), to);
        var node = game.NodeAt(moved);
        var isAccepted = RoadPlanLimits.IsConfirmable(game.PreviewMove(node, to));

        return (fits, isAccepted, game.Move(node, to).Applied);
    }

    // One that would join or cut another road cannot be moved there, though it could be drawn.
    private static bool DrawsOne(CutUnfinishedRoadGame game, RoadPlan plan, Mm2 end)
    {
        var before = game.Live.Count();

        return game.Build(plan).Applied && game.Live.Count() == before + 1 && EndsAt(game, end);
    }

    private static bool EndsAt(CutUnfinishedRoadGame game, Mm2 at) => game.Live.Any(section =>
        game.Network.Node(section.Start).Position == Node && game.Network.Node(section.End).Position == at);

    // CA-H126-3: past the junction the strip of the other is still in the way.
    [Theory]
    [InlineData(12_000, 35_000)]
    [InlineData(50_000, 53_000)]
    public void Move_ARoadOntoTheStripOfAnotherNotBegun_IsRejected(int x, int z)
    {
        var game = new CutUnfinishedRoadGame(Hillside);
        Array.ForEach([0, 1, 2], way => game.Lay(PlanOf(way)));
        game.Lay(Along(new(40_000, 50_000), new(54_000, 38_000)));
        var before = game.Hash();
        var node = game.NodeAt(Ways[2].End);

        Assert.False(RoadPlanLimits.IsConfirmable(game.PreviewMove(node, new(x, z))));
        Assert.False(game.Move(node, new(x, z)).Applied);

        Assert.Equal(before, game.Hash());
    }

    // False if a move is rejected, which changes nothing.
    private static bool AppliesAll(CutUnfinishedRoadGame game, Branch[] branches, List<string> wrong)
    {
        var left = branches.Length;
        for (var way = 0; way < branches.Length; way++)
        {
            var before = OrdersNotBegunAt(game);
            if (!(way == 1 && LeaveAsOneRoad(branches)) && !Applies(game, way, branches[way].Edit))
            {
                return false;
            }

            wrong.AddRange((left < Junction ? RedoneInVain(game, before) : [])
                .Select(section => $"{Described(branches)}: way {way} redid {section.Value}"));
            left -= IsLeft(branches[way]) ? 0 : 1;
        }

        return true;
    }

    private static bool IsLeft(Branch branch) => branch.Edit is Edit.None or Edit.Move;

    private static bool IsJunction(Branch[] branches) => branches.Count(IsLeft) >= Junction;

    // The first two, when one command can take both away: they are drawn as one road.
    private static bool LeaveAsOneRoad(Branch[] branches) =>
        branches[0] == branches[1] && branches[0].Edit is Edit.Cancel or Edit.Dismantle;

    private static string Described(Branch[] branches) =>
        string.Join(" ", branches.Select(branch => $"{(branch.IsFinished ? "finished" : "not begun")}/{branch.Edit}"));

    private static bool AsksWhatItWouldAlone(CutUnfinishedRoadGame game, Branch[] branches) =>
        LevelsAsked(DrawnAfterwards(branches)).SequenceEqual(LevelsAsked(game));

    // The platform is that of the same roads drawn one after another on the same ground.
    private static bool IsBuiltOnThePlatform(CutUnfinishedRoadGame game, Branch[] branches)
    {
        if (LevelsAsked(game).Length == 0)
        {
            return true;
        }

        var roads = branches.Select((branch, way) => (Way: way, Branch: branch)).Where(road => IsLeft(road.Branch))
            .Select(road => PlanOf(road.Way, road.Branch.Edit == Edit.Move))
            .ToList();
        var ground = Finished(branches);
        var drawn = new CutUnfinishedRoadGame((x, z) => ground.LevelOf(CellAt(x, z)) - Ground);
        roads.SkipLast(1).ToList().ForEach(road => drawn.Lay(road));
        var platform = Assert.Single(drawn.Surface(roads[^1]).Platforms);
        game.Run(StepsToBuild);

        return game.Live.All(section => section.Condition.State == RoadSectionState.Built)
            && platform.Cells.All(cell => platform.Plane.HeightAt(CentreOf(cell)) == game.LevelOf(cell));
    }

    // At the grade of the hill along it, which no other road changes. A move keeps the heights it was drawn with.
    private static RoadPlan PlanOf(int way, bool isMoved = false) =>
        Sloped(Node, isMoved ? Ways[way].Moved : Ways[way].End, HeightAt(Node), HeightAt(Ways[way].End));

    private static CellIndex CellAt(int x, int z) => new((z / GridResolve.CellSizeMm * Side) + (x / GridResolve.CellSizeMm));

    private static int HeightAt(Mm2 at) => Ground + Hillside(at.X, at.Z);

    // Every choice of a state and an edit for each road, whatever the way each one goes.
    private static IEnumerable<Branch[]> Combinations(int count)
    {
        var edits = Enum.GetValues<Edit>();
        Branch[] all =
        [
            .. edits.Where(edit => edit != Edit.Cancel).Select(edit => new Branch(true, edit)),
            .. edits.Select(edit => new Branch(false, edit)),
        ];

        IEnumerable<Branch[]> From(int first, int left) => left == 0
            ? [[]]
            : Enumerable.Range(first, all.Length - first).SelectMany(i => From(i, left - 1).Select(rest => (Branch[])[all[i], .. rest]));

        return From(0, count);
    }

    private static CutUnfinishedRoadGame Drawn(Branch[] branches)
    {
        var game = Finished(branches);
        Lay(game, branches, areFinished: false);
        return game;
    }

    private static void Lay(CutUnfinishedRoadGame game, Branch[] branches, bool areFinished)
    {
        var first = 0;
        if (LeaveAsOneRoad(branches) && branches[0].IsFinished == areFinished)
        {
            game.MustBuild(new([.. PlanOf(0).Sections, .. PlanOf(1).Sections]));
            first = 2;
        }

        for (var way = first; way < branches.Length; way++)
        {
            if (branches[way].IsFinished == areFinished)
            {
                game.Lay(PlanOf(way));
            }
        }
    }

    // Those taken away first, and never drawn if they had not begun; then what is moved, in the order it was.
    private static CutUnfinishedRoadGame DrawnAfterwards(Branch[] branches)
    {
        var game = Finished(branches);
        var ways = branches.Select((branch, way) => (Way: way, branch.IsFinished, branch.Edit)).ToList();
        foreach (var road in ways.Where(road => road.IsFinished && road.Edit != Edit.Move))
        {
            Assert.True((road.Way == 1 && LeaveAsOneRoad(branches)) || Applies(game, road.Way, road.Edit));
        }

        foreach (var road in ways.Where(road => !road.IsFinished && road.Edit == Edit.None))
        {
            game.Lay(PlanOf(road.Way));
        }

        foreach (var road in ways.Where(road => road.Edit == Edit.Move))
        {
            if (road.IsFinished)
            {
                Assert.True(Applies(game, road.Way, Edit.Move));
            }
            else
            {
                game.Lay(PlanOf(road.Way, isMoved: true));
            }
        }

        return game;
    }

    private static CutUnfinishedRoadGame Finished(Branch[] branches)
    {
        var game = new CutUnfinishedRoadGame(Hillside);
        Lay(game, branches, areFinished: true);
        game.Run(StepsToBuild);
        Assert.All(game.Live, section => Assert.Equal(RoadSectionState.Built, section.Condition.State));
        return game;
    }

    // Whatever the preview accepts is applied, and what it does not changes nothing.
    private static bool Applies(CutUnfinishedRoadGame game, int way, Edit edit)
    {
        if (edit == Edit.None)
        {
            return true;
        }

        var end = game.NodeAt(Ways[way].End);
        var section = game.Live.First(section => section.End == end);
        var isAccepted = edit != Edit.Move || RoadPlanLimits.IsConfirmable(game.PreviewMove(end, Ways[way].Moved));
        var before = game.Hash();
        var outcome = edit switch
        {
            Edit.Delete => game.Delete(section.Id),
            Edit.Cancel => game.Cancel(section.Road),
            Edit.Dismantle => game.Dismantle(section.Road),
            _ => game.Move(end, Ways[way].Moved),
        };

        Assert.True(isAccepted == outcome.Applied, $"{edit} of {way}: {outcome.Reason.Id}");
        Assert.True(outcome.Applied || before == game.Hash());
        return outcome.Applied;
    }

    private static Dictionary<RoadSectionId, WorkOrderId?> OrdersNotBegunAt(CutUnfinishedRoadGame game) => game.Live
        .Where(section => section.Condition.State == RoadSectionState.ConfirmedNotStarted)
        .ToDictionary(section => section.Id, section => game.Network.WorkOrderOf(section.Id));

    // Those that gave up their order for another one of the same levels.
    private static IEnumerable<RoadSectionId> RedoneInVain(
        CutUnfinishedRoadGame game, Dictionary<RoadSectionId, WorkOrderId?> before) => game.Live
        .Select(section => section.Id)
        .Where(id => before.TryGetValue(id, out var old) && old is { } order && game.Network.WorkOrderOf(id) is { } now
            && now != order && game.TargetsOf([order]).SequenceEqual(game.TargetsOf([now])));

    private static TargetCell[] LevelsAsked(CutUnfinishedRoadGame game, RoadSectionId section) =>
        game.Network.WorkOrderOf(section) is { } order ? game.TargetsOf([order]) : [];

    // Of all the orders: the later one prevails.
    private static TargetCell[] LevelsAsked(CutUnfinishedRoadGame game) =>
    [
        .. game.Live.Select(section => game.Network.WorkOrderOf(section.Id)).OfType<WorkOrderId>()
            .Where(order => game.OrderStateOf(order) == WorkOrderState.ConfirmedNotStarted)
            .OrderBy(order => order.Value)
            .SelectMany(order => game.TargetsOf([order]))
            .GroupBy(target => target.Cell)
            .Select(cell => cell.Last())
            .OrderBy(target => target.Cell.Value),
    ];

    public enum Edit
    {
        None,
        Delete,
        Cancel,
        Dismantle,
        Move,
    }

    private readonly record struct Branch(bool IsFinished, Edit Edit);
}
