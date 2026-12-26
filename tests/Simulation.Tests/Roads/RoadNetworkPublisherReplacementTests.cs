using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story herramientas-de-trazado 144: the published network says which works replace each section.
public sealed class RoadNetworkPublisherReplacementTests
{
    private static readonly Mm2 West = new(12_000, 32_000);
    private static readonly Mm2 Corner = new(52_000, 32_000);
    private static readonly Mm2 North = new(52_000, 14_000);
    private static readonly Mm2 Moved = new(52_000, 44_000);

    private readonly CutUnfinishedRoadGame _game = new((_, _) => 0);
    private readonly PublisherRegistry _registry = new();
    private readonly RoadSectionId[] _old;
    private long _step;

    // Two built sections that meet at a corner.
    public RoadNetworkPublisherReplacementTests()
    {
        _registry.Register(new RoadNetworkPublisher(_game.Network));
        _old =
        [
            _game.Lay(CutUnfinishedRoadGame.Along(West, Corner)),
            _game.Lay(CutUnfinishedRoadGame.Along(Corner, North)),
        ];
        foreach (var id in _old)
        {
            Build(id);
        }
    }

    [Fact]
    public void Publish_ASectionThatNothingReplaces_GivesNoReplacement()
    {
        Assert.All(Publish().Sections, section => Assert.Null(section.ReplacedBy));
    }

    [Fact]
    public void Publish_AfterANodeIsMoved_GivesTheNewWorksOfEachOldSection()
    {
        Publish();

        var works = MoveTheCorner();

        var published = Publish();
        Assert.Equal(works, _old.Select(id => published.Section(id.Value).ReplacedBy));
        Assert.All(works, id => Assert.Null(published.Section(id!.Value).ReplacedBy));
    }

    [Theory]
    [InlineData(RoadSectionState.Built)]
    [InlineData(RoadSectionState.Cancelled)]
    public void Publish_AfterTheNewWorksEnd_NoLiveSectionGivesThem(RoadSectionState end)
    {
        var works = MoveTheCorner();
        Assert.Equal(works[0], Publish().Section(_old[0].Value).ReplacedBy);
        var ended = new RoadSectionId(works[0]!.Value);

        if (end == RoadSectionState.Built)
        {
            Build(ended);
        }
        else
        {
            _game.Network.Transition(ended, end);
        }

        var published = Publish();
        Assert.DoesNotContain(
            published.Sections.Where(section => _game.Network.HasLiveSection(new(section.Id))),
            section => section.ReplacedBy == ended.Value);
        Assert.Equal(works[1], published.Section(_old[1].Value).ReplacedBy);
    }

    [Fact]
    public void Publish_AfterTheReplacementsAreHandedOver_GivesTheOneThatTookThemOver()
    {
        var works = MoveTheCorner();
        Publish();

        _game.Network.HandOverReplacements(new(works[0]!.Value), new(works[1]!.Value));

        Assert.Equal(works[1], Publish().Section(_old[0].Value).ReplacedBy);
    }

    private void Build(RoadSectionId id)
    {
        _game.Network.Transition(id, RoadSectionState.UnderConstruction);
        _game.Network.Transition(id, RoadSectionState.Built);
    }

    // The new works of each old section, in the order of _old.
    private List<long?> MoveTheCorner()
    {
        var corner = _game.NodeAt(Corner);
        Assert.True(_game.Move(corner, Moved).Applied);
        List<long?> works = [.. _old.Select(id => _game.Network.ReplacementOf(id)?.Value)];
        Assert.DoesNotContain(null, works);

        return works;
    }

    private PublishedRoadNetwork Publish()
    {
        var context = default(StepContext) with { Step = ++_step };
        _registry.Publish(in context);
        Assert.True(_registry.View.TryTakeNext(out var publication));
        var published = Assert.Single(publication.Shared<PublishedRoadNetwork>().ToArray());
        _registry.View.Release(publication);

        return published;
    }
}
