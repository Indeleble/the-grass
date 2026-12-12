using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Roads;
using Xunit;
using State = TheGrass.Simulation.Roads.RoadSectionState;

namespace TheGrass.Simulation.Tests.Roads;

public sealed class RoadNetworkTests
{
    private const int ChunksPerSide = 4;
    private const int ChunkSideMm = 64_000;
    private const int WidthMm = 3_000;

    private static readonly bool[] Flags = [false, true];

    // Each row of the table "Estados y transiciones"; the flags are (started, cut by water) before the move.
    [Theory]
    [InlineData(State.ConfirmedNotStarted, false, false, State.UnderConstruction)]
    [InlineData(State.ConfirmedNotStarted, false, false, State.Cancelled)]
    [InlineData(State.ConfirmedNotStarted, false, false, State.Blocked)]
    [InlineData(State.UnderConstruction, true, false, State.Blocked)]
    [InlineData(State.Blocked, false, false, State.ConfirmedNotStarted)]
    [InlineData(State.Blocked, true, false, State.UnderConstruction)]
    [InlineData(State.Blocked, false, false, State.Cancelled)]
    [InlineData(State.Blocked, true, false, State.Cancelled)]
    [InlineData(State.UnderConstruction, true, false, State.Built)]
    [InlineData(State.UnderConstruction, true, false, State.Cancelled)]
    [InlineData(State.Built, true, false, State.Cut)]
    [InlineData(State.Cut, true, false, State.Built)]
    [InlineData(State.Built, true, false, State.BeingReplaced)]
    [InlineData(State.Cut, true, false, State.BeingReplaced)]
    [InlineData(State.BeingReplaced, true, false, State.Replaced)]
    [InlineData(State.BeingReplaced, true, false, State.Built)]
    [InlineData(State.BeingReplaced, true, true, State.Cut)]
    [InlineData(State.ConfirmedNotStarted, false, false, State.Split)]
    [InlineData(State.UnderConstruction, true, false, State.Split)]
    [InlineData(State.Blocked, true, false, State.Split)]
    [InlineData(State.Built, true, false, State.Split)]
    [InlineData(State.Cut, true, false, State.Split)]
    [InlineData(State.Dismantling, true, false, State.Split)]
    [InlineData(State.BeingReplaced, true, false, State.Split)]
    [InlineData(State.Built, true, false, State.Dismantled)]
    [InlineData(State.Cut, true, false, State.Dismantled)]
    [InlineData(State.BeingReplaced, true, false, State.Dismantled)]
    [InlineData(State.Built, true, false, State.Dismantling)]
    [InlineData(State.Cut, true, false, State.Dismantling)]
    [InlineData(State.BeingReplaced, true, false, State.Dismantling)]
    [InlineData(State.Dismantling, true, false, State.Dismantled)]
    public void Apply_RowOfTheTable_MovesToTheTarget(State from, bool started, bool cut, State to)
    {
        var moved = RoadSectionTransitions.Apply(new RoadSectionCondition(from, started, cut), to);

        Assert.Equal(to, moved.State);
    }

    [Fact]
    public void Apply_PairOutsideTheTable_Throws()
    {
        foreach (var condition in AllConditions())
        {
            foreach (var target in Enum.GetValues<State>().Where(target => !IsInTable(condition, target)))
            {
                var error = Record.Exception(() => RoadSectionTransitions.Apply(condition, target));

                Assert.True(
                    error is InvalidOperationException, $"{condition} -> {target} gave {error?.GetType().Name ?? "nothing"}.");
            }
        }
    }

    [Theory]
    [InlineData(State.Cancelled)]
    [InlineData(State.Split)]
    [InlineData(State.Dismantled)]
    [InlineData(State.Replaced)]
    public void Apply_FromAFinalState_Throws(State final)
    {
        foreach (var target in Enum.GetValues<State>())
        {
            Assert.Throws<InvalidOperationException>(
                () => RoadSectionTransitions.Apply(new RoadSectionCondition(final, true, false), target));
        }
    }

    [Theory]
    [InlineData(false, State.ConfirmedNotStarted)]
    [InlineData(true, State.UnderConstruction)]
    public void Blocked_RemembersTheStateItCameFrom(bool start, State origin)
    {
        var (network, section) = NetworkWithOneSection();
        if (start)
        {
            network.Transition(section, State.UnderConstruction);
        }

        network.Transition(section, State.Blocked);
        Assert.Equal(origin, network.Section(section).Condition.BlockedFrom);

        network.Transition(section, origin);
        Assert.Equal(origin, network.Section(section).Condition.State);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CancellingABlockedSection_TellsWhetherItHadStarted(bool start)
    {
        var (network, section) = NetworkWithOneSection();
        if (start)
        {
            network.Transition(section, State.UnderConstruction);
        }

        network.Transition(section, State.Blocked);
        network.Transition(section, State.Cancelled);

        Assert.Equal(start, network.Section(section).Condition.HasStarted);
    }

    [Theory]
    [InlineData(false, true, State.Cut)]
    [InlineData(true, false, State.Built)]
    [InlineData(false, false, State.Built)]
    [InlineData(true, true, State.Cut)]
    public void CancellingAReplacement_ReturnsToBuiltOrCutAsTheWaterLeftIt(bool cutOnEntry, bool cutDuring, State expected)
    {
        var (network, section) = BuiltSection();
        if (cutOnEntry)
        {
            network.Transition(section, State.Cut);
        }

        network.Transition(section, State.BeingReplaced);
        network.SetWaterCut(section, cutDuring);
        network.Transition(section, expected);

        Assert.Equal(expected, network.Section(section).Condition.State);
    }

    [Theory]
    [InlineData(false, State.Built)]
    [InlineData(true, State.Cut)]
    public void EnteringAReplacement_KeepsTheCutOfTheSection(bool cutOnEntry, State expected)
    {
        var (network, section) = BuiltSection();
        if (cutOnEntry)
        {
            network.Transition(section, State.Cut);
        }

        network.Transition(section, State.BeingReplaced);
        network.Transition(section, expected);

        Assert.Equal(expected, network.Section(section).Condition.State);
    }

    [Fact]
    public void SetWaterCut_WhileDismantling_DoesNotLeaveTheState()
    {
        var (network, section) = BuiltSection();
        network.Transition(section, State.Dismantling);

        network.SetWaterCut(section, true);

        Assert.Equal(State.Dismantling, network.Section(section).Condition.State);
        Assert.True(network.Section(section).Condition.IsCut);
    }

    [Fact]
    public void SetWaterCut_OutsideAReplacementOrDismantling_Throws()
    {
        var (network, section) = BuiltSection();

        Assert.Throws<InvalidOperationException>(() => network.SetWaterCut(section, true));
    }

    [Fact]
    public void Transition_OutsideTheTable_LeavesTheSectionAsItWas()
    {
        var (network, section) = NetworkWithOneSection();

        Assert.Throws<InvalidOperationException>(() => network.Transition(section, State.Built));

        Assert.Equal(State.ConfirmedNotStarted, network.Section(section).Condition.State);
    }

    [Fact]
    public void Transition_OfAnUnknownSection_Throws()
    {
        var network = EmptyNetwork();

        Assert.Throws<InvalidOperationException>(
            () => network.Transition(new RoadSectionId(7), State.UnderConstruction));
    }

    [Fact]
    public void Rows_KeepWhatWasGivenAndStableIds()
    {
        var network = EmptyNetwork();
        var road = network.AddRoad();
        var from = network.AddNode(new Mm2(1_000, 2_000), 15);
        var to = network.AddNode(new Mm2(9_000, 2_000), 25);
        var draft = Draft(network, road, from, to);

        var section = network.AddSection(draft);

        var node = network.Node(to);
        Assert.Equal((new Mm2(9_000, 2_000), 25), (node.Position, node.HeightTenthMm));
        var row = network.Section(section);
        Assert.Equal((road, from, to, 0, WidthMm), (row.Road, row.Start, row.End, row.TypeId, row.WidthMm));
        Assert.Equal((RoadPlanMode.Straight, RoadProfileMode.FollowTerrain), (row.PlanMode, row.ProfileMode));
        Assert.Same(draft.Stroke, row.Stroke);
        Assert.Equal(State.ConfirmedNotStarted, row.Condition.State);
        Assert.Equal((1L, 1L, 2L), (road.Value, from.Value, to.Value));
    }

    [Fact]
    public void Road_GroupsItsSectionsInIdOrder()
    {
        var network = EmptyNetwork();
        var road = network.AddRoad();
        var other = network.AddRoad();
        var first = AddStraight(network, road, new(1_000, 1_000), new(5_000, 1_000));
        var foreign = AddStraight(network, other, new(1_000, 9_000), new(5_000, 9_000));
        var second = AddStraight(network, road, new(5_000, 1_000), new(9_000, 1_000));

        Assert.Equal([first, second], network.SectionsOf(road).ToArray());
        Assert.Equal([foreign], network.SectionsOf(other).ToArray());
    }

    [Fact]
    public void AddSection_StrokeThatDoesNotJoinItsNodes_Throws()
    {
        var network = EmptyNetwork();
        var road = network.AddRoad();
        var from = network.AddNode(new Mm2(1_000, 1_000), 0);
        var to = network.AddNode(new Mm2(9_000, 1_000), 0);
        var draft = Draft(network, road, from, to) with { Stroke = Straight(new(1_000, 1_000), new(8_000, 1_000)) };

        Assert.Throws<ArgumentException>(() => network.AddSection(draft));
    }

    [Fact]
    public void ChunkIndex_FollowsAddRemoveAndSplit()
    {
        var network = EmptyNetwork();
        var road = network.AddRoad();
        var whole = AddStraight(network, road, new(1_000, 1_000), new(200_000, 1_000));
        var other = AddStraight(network, road, new(1_000, 100_000), new(9_000, 100_000));
        Assert.Equal([whole], network.SectionsInChunk(2));

        var middle = network.AddNode(new Mm2(70_000, 1_000), 0);
        var row = network.Section(whole);
        var parts = network.Split(whole, [
            new(road, row.Start, middle, 0, WidthMm, row.PlanMode, row.ProfileMode, Straight(new(1_000, 1_000), new(70_000, 1_000))),
            new(road, middle, row.End, 0, WidthMm, row.PlanMode, row.ProfileMode, Straight(new(70_000, 1_000), new(200_000, 1_000))),
        ]);
        Assert.Equal([parts[1]], network.SectionsInChunk(2));
        Assert.Equal([parts[0], parts[1]], network.SectionsInChunk(1));

        network.RemoveSection(other);
        Assert.Empty(network.SectionsInChunk(ChunksPerSide));
        Assert.Equal(Rebuilt(network), Incremental(network));
    }

    [Fact]
    public void ChunkIndex_AnArc_IsInTheChunksItBulgesInto()
    {
        var network = EmptyNetwork();

        var section = AddArc(network, new(1_000, 60_000), new(61_000, 60_000), -10_000);

        Assert.Equal([section], network.SectionsInChunk(0));
        Assert.Equal([section], network.SectionsInChunk(ChunksPerSide));
    }

    [Fact]
    public void AddSection_AnArcThatLeavesTheMap_ThrowsAndAddsNothing()
    {
        var network = EmptyNetwork();

        Assert.Throws<ArgumentOutOfRangeException>(
            () => AddArc(network, new(1_000, 1_000), new(61_000, 1_000), 10_000));

        Assert.Empty(network.SectionIds);
    }

    [Theory]
    [InlineData(State.Cancelled)]
    [InlineData(State.Dismantled)]
    public void ASectionInAFinalState_LeavesTheIndexButKeepsItsRow(State final)
    {
        var (network, section) = final == State.Cancelled ? NetworkWithOneSection() : BuiltSection();

        network.Transition(section, final);

        Assert.Empty(network.SectionsInChunk(0));
        Assert.Equal(final, network.Section(section).Condition.State);
        network.RemoveSection(section);
        Assert.Throws<InvalidOperationException>(() => network.Section(section));
    }

    [Fact]
    public void Split_PartsInheritTheConditionAndTheOriginalEndsSplit()
    {
        var (network, section) = BuiltSection();
        network.Transition(section, State.Cut);
        network.Transition(section, State.BeingReplaced);
        var row = network.Section(section);

        var parts = network.Split(section, [Draft(network, row.Road, row.Start, row.End)]);

        Assert.Equal(State.Split, network.Section(section).Condition.State);
        Assert.Equal(row.Condition, network.Section(parts[0]).Condition);
    }

    [Fact]
    public void Split_WithNoParts_LeavesNothingInTheIndex()
    {
        var (network, section) = BuiltSection();

        Assert.Empty(network.Split(section, []));

        Assert.Empty(network.SectionsInChunk(0));
    }

    [Fact]
    public void Split_ARefusedPart_ChangesNothing()
    {
        var (network, section) = BuiltSection();
        var row = network.Section(section);
        var good = Draft(network, row.Road, row.Start, row.End);
        var bad = good with { Stroke = Straight(new(1_000, 1_000), new(2_000, 1_000)) };
        var before = Export(network);

        Assert.Throws<ArgumentException>(() => network.Split(section, [good, bad]));

        Assert.Equal(before, Export(network));
    }

    [Fact]
    public void Split_FromAFinalState_Throws()
    {
        var (network, section) = NetworkWithOneSection();
        network.Transition(section, State.Cancelled);

        Assert.Throws<InvalidOperationException>(() => network.Split(section, []));
    }

    [Fact]
    public void Export_SameOperations_GivesTheSameBytes()
    {
        Assert.Equal(Export(Scripted()), Export(Scripted()));
    }

    [Fact]
    public void Export_ADifferenceInState_GivesDifferentBytes()
    {
        var (network, section) = NetworkWithOneSection();
        var before = Export(network);

        network.Transition(section, State.UnderConstruction);

        Assert.NotEqual(before, Export(network));
    }

    private static RoadNetwork Scripted()
    {
        var network = EmptyNetwork();
        var road = network.AddRoad();
        var first = AddStraight(network, road, new(1_000, 1_000), new(9_000, 1_000));
        var second = AddStraight(network, road, new(9_000, 1_000), new(9_000, 90_000));
        network.Transition(first, State.UnderConstruction);
        network.Transition(first, State.Blocked);
        network.RemoveSection(second);
        return network;
    }

    private static byte[] Export(RoadNetwork network)
    {
        var writer = new CanonicalWriter();
        network.WriteState(writer, new RoadTypes("dirt_road"));
        return writer.WrittenBytes.ToArray();
    }

    private static List<string> Incremental(RoadNetwork network) =>
        [.. Enumerable.Range(0, ChunksPerSide * ChunksPerSide)
            .Select(chunk => string.Join(',', network.SectionsInChunk(chunk).Select(id => id.Value)))];

    private static List<string> Rebuilt(RoadNetwork network)
    {
        var index = new NetworkChunkIndex(ChunksPerSide, ChunksPerSide, ChunkSideMm);
        foreach (var id in network.SectionIds)
        {
            var row = network.Section(id);
            if (!RoadSectionTransitions.IsFinal(row.Condition.State))
            {
                index.Add(id.Value, new[] { row.Stroke.Points[0].Position, row.Stroke.Points[^1].Position });
            }
        }

        return [.. Enumerable.Range(0, ChunksPerSide * ChunksPerSide)
            .Select(chunk => string.Join(',', index.SegmentsIn(chunk)))];
    }

    private static RoadNetwork EmptyNetwork() => new(ChunksPerSide, ChunksPerSide, ChunkSideMm);

    private static (RoadNetwork Network, RoadSectionId Section) NetworkWithOneSection()
    {
        var network = EmptyNetwork();
        var section = AddStraight(network, network.AddRoad(), new(1_000, 1_000), new(9_000, 1_000));
        return (network, section);
    }

    private static (RoadNetwork Network, RoadSectionId Section) BuiltSection()
    {
        var (network, section) = NetworkWithOneSection();
        network.Transition(section, State.UnderConstruction);
        network.Transition(section, State.Built);
        return (network, section);
    }

    private static RoadSectionId AddStraight(RoadNetwork network, RoadId road, Mm2 start, Mm2 end)
    {
        var from = network.AddNode(start, 0);
        var to = network.AddNode(end, 0);
        return network.AddSection(Draft(network, road, from, to));
    }

    private static RoadSectionId AddArc(RoadNetwork network, Mm2 start, Mm2 end, int sagittaMm)
    {
        var road = network.AddRoad();
        var draft = Draft(network, road, network.AddNode(start, 0), network.AddNode(end, 0));
        var arc = new Stroke([new(start), new(end)], [new Primitive(sagittaMm)]);
        return network.AddSection(draft with { Stroke = arc });
    }

    private static RoadSectionDraft Draft(RoadNetwork network, RoadId road, RoadNodeId from, RoadNodeId to) => new(
        road,
        from,
        to,
        TypeId: 0,
        WidthMm,
        RoadPlanMode.Straight,
        RoadProfileMode.FollowTerrain,
        Straight(network.Node(from).Position, network.Node(to).Position));

    private static Stroke Straight(Mm2 start, Mm2 end) => new([new(start), new(end)], [new Primitive(0)]);

    private static IEnumerable<RoadSectionCondition> AllConditions() =>
        from state in Enum.GetValues<State>()
        from started in Flags
        from cut in Flags
        select new RoadSectionCondition(state, started, cut);

    // Written out on purpose, apart from the code under test.
    private static bool IsInTable(RoadSectionCondition from, State to) => from.State switch
    {
        State.ConfirmedNotStarted => to is State.UnderConstruction or State.Cancelled or State.Blocked or State.Split,
        State.UnderConstruction => to is State.Blocked or State.Built or State.Cancelled or State.Split,
        State.Blocked => to is State.Cancelled or State.Split
            || to == (from.HasStarted ? State.UnderConstruction : State.ConfirmedNotStarted),
        State.Built => to is State.Cut or State.BeingReplaced or State.Split or State.Dismantled or State.Dismantling,
        State.Cut => to is State.Built or State.BeingReplaced or State.Split or State.Dismantled or State.Dismantling,
        State.BeingReplaced => to is State.Replaced or State.Split or State.Dismantled or State.Dismantling
            || to == (from.IsCut ? State.Cut : State.Built),
        State.Dismantling => to is State.Dismantled or State.Split,
        _ => false,
    };

    private sealed class RoadTypes(params string[] textIds) : IContentTable<int>
    {
        public int Count => textIds.Length;

        public bool Contains(int id) => id >= 0 && id < textIds.Length;

        public int IdOf(string textId) => Array.IndexOf(textIds, textId);

        public int Get(int id) => id;

        public string TextIdOf(int id) => textIds[id];

        public string OriginOf(int id) => "base";
    }
}
