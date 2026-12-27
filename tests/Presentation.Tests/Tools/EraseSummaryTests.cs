using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;
using Xunit;
using static TheGrass.Presentation.Tests.Tools.RoadEditNetwork;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 145: what the panel says of what is marked to be erased (CA-H145-2).</summary>
public class EraseSummaryTests
{
    private readonly RoadEditNetwork _world = new();
    private readonly RoadEditMarks _marks = new(Footbridge);
    private PublishedRoadNetwork? _network;
    private long[] _queued = [];

    [Fact]
    public void OneLoneSection_IsCountedWithItsMetres_AndNoJunction()
    {
        var road = _world.Built(_world.Node(10, 10), _world.Node(13, 14));

        Assert.Equal(new EraseSummary(1, 5, 0), Summary(SectionOf(road)));
    }

    [Fact]
    public void ABranchOfAJunctionOfThree_TakesTheJunctionAway()
    {
        var tee = _world.Tee();

        Assert.Equal(new EraseSummary(1, 10, 1), Summary(SectionOf(tee.South)));
    }

    [Fact]
    public void AWholeJunctionOfThree_IsOneJunction()
    {
        var tee = _world.Tee();

        Assert.Equal(new EraseSummary(3, 30, 1), Summary(NodeOf(tee.Centre)));
    }

    [Fact]
    public void AJunctionOfFourThatLosesOneBranch_Stays()
    {
        var tee = _world.Tee();
        _world.Built(tee.Centre, _world.Node(50, 40));

        Assert.Equal(new EraseSummary(1, 10, 0), Summary(SectionOf(tee.South)));
    }

    [Fact]
    public void TheSectionBetweenTwoJunctions_TakesBothAway()
    {
        var tee = _world.Tee();
        var next = _world.Network.Section(tee.East).End;
        _world.Built(next, _world.Node(70, 50));
        _world.Built(next, _world.Node(60, 60));

        Assert.Equal(new EraseSummary(1, 10, 2), Summary(SectionOf(tee.East)));
    }

    [Fact]
    public void TwoNeighbouringJunctionsMarkedWhole_CountEachSectionOnce()
    {
        var tee = _world.Tee();
        var next = _world.Network.Section(tee.East).End;
        _world.Built(next, _world.Node(70, 50));
        _world.Built(next, _world.Node(60, 60));

        Assert.Equal(new EraseSummary(5, 50, 2), Summary(NodeOf(tee.Centre), NodeOf(next)));
    }

    // The works go round, and are longer than the road they replace.
    [Fact]
    public void ASectionBeingReplacedAndItsWorks_AreOneSection_WithTheLengthOfTheOld()
    {
        var (start, end) = (_world.Node(10, 10), _world.Node(20, 10));
        var old = _world.Built(start, end);
        var works = _world.Add(start, end, new Stroke(
            [
                new StrokePoint(new Mm2(10_000, 10_000)), new StrokePoint(new Mm2(15_000, 20_000)),
                new StrokePoint(new Mm2(20_000, 10_000)),
            ],
            [default, default]));
        _world.Network.Replace(old, works);

        Assert.Equal(new EraseSummary(1, 10, 0), Summary(SectionOf(old)));
        Assert.Equal(2, _marks.Marked.Count);
    }

    [Fact]
    public void WorksOnABranchOfAJunction_DoNotAddABranch()
    {
        var tee = _world.Tee();
        var south = _world.Network.Section(tee.South);
        _world.Works(tee.South, south.Start, south.End);

        Assert.Equal(new EraseSummary(1, 10, 1), Summary(SectionOf(tee.South)));
    }

    [Fact]
    public void ADismantledSection_IsNoBranch()
    {
        var tee = _world.Tee();
        _world.Network.Transition(tee.West, RoadSectionState.Dismantled);

        Assert.Equal(new EraseSummary(1, 10, 0), Summary(SectionOf(tee.South)));
    }

    // What is in the queue is as good as gone: the junction goes with the order that leaves it with two branches.
    [Fact]
    public void WithABranchOfFourInTheQueue_ErasingAnother_TakesTheJunctionAway()
    {
        var tee = _world.Tee();
        var north = _world.Built(tee.Centre, _world.Node(50, 40));
        _queued = Ids(north);

        Assert.Equal(new EraseSummary(1, 10, 1), Summary(SectionOf(tee.South)));
    }

    [Fact]
    public void WithABranchOfThreeInTheQueue_TheJunctionIsNotTakenAwayTwice()
    {
        var tee = _world.Tee();
        _queued = Ids(tee.South);

        Assert.Equal(new EraseSummary(1, 10, 0), Summary(SectionOf(tee.West)));
    }

    private EraseSummary Summary(params RoadSelection[] selections)
    {
        _world.Publish((_, network) => _network = network);
        _marks.Take(_network!, _queued);
        foreach (var selection in selections)
        {
            Assert.Equal(EraseRefusal.None, _marks.Mark(selection, _queued));
        }

        return EraseSummary.Of(_network!, _marks.Marked, _queued);
    }
}
