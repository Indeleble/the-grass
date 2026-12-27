using System;
using System.Linq;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

/// <summary>CA-H133-7 (herramientas-de-trazado 133): what Edit marks, applied by the simulation, leaves the same network
/// in whatever order it was marked.</summary>
public sealed class RoadEditMarksOverTheNetworkTests
{
    public enum Marking
    {
        JunctionAndBranch,
        NeighbouringJunctions,
        TwoBranchesOfOneRoad,
    }

    [Theory]
    [InlineData(Marking.JunctionAndBranch, 3)]
    [InlineData(Marking.NeighbouringJunctions, 5)]
    [InlineData(Marking.TwoBranchesOfOneRoad, 2)]
    public void TheNetworkLeft_DoesNotDependOnTheOrderOfTheMarks(Marking which, int erased)
    {
        Assert.Equal(HashAfterErasing(which, erased, reversed: false), HashAfterErasing(which, erased, reversed: true));
    }

    // Two junctions of one road, 40 m apart, each with a branch.
    private static ulong HashAfterErasing(Marking which, int erased, bool reversed)
    {
        var game = new EditRoadGame();
        var road = game.Network.AddRoad();
        var nodes = Enumerable.Range(1, 4).Select(i => game.Node(new(i * 40_000, 100_000))).ToArray();
        for (var i = 1; i < nodes.Length; i++)
        {
            Build(game, road, nodes[i - 1], nodes[i]);
        }

        var first = Build(game, game.Network.AddRoad(), nodes[1], game.Node(new(80_000, 140_000)));
        var second = Build(game, game.Network.AddRoad(), nodes[2], game.Node(new(120_000, 140_000)));
        RoadSelection[] selections = which switch
        {
            Marking.JunctionAndBranch => [Node(nodes[1]), Section(first)],
            Marking.NeighbouringJunctions => [Node(nodes[1]), Node(nodes[2])],
            _ => [Section(first), Section(second)],
        };

        var marks = new RoadEditMarks(EditRoadGame.FootbridgeType);
        marks.Take(Publish(game.Network));
        foreach (var selection in reversed ? selections.Reverse() : selections)
        {
            Assert.Equal(EraseRefusal.None, marks.Mark(selection, Array.Empty<long>()));
        }

        Assert.Equal(erased, marks.Marked.Count);
        var outcome = game.Send(new DeleteSegmentsCommand([.. marks.Marked.Select(id => new RoadSectionId(id))]));

        Assert.True(outcome.Applied);
        return game.StateHash();
    }

    private static RoadSectionId Build(EditRoadGame game, RoadId road, RoadNodeId start, RoadNodeId end)
    {
        var id = game.Network.AddSection(EditRoadGame.Draft(game, road, start, end));
        game.Network.Transition(id, RoadSectionState.UnderConstruction);
        game.Network.Transition(id, RoadSectionState.Built);
        return id;
    }

    private static RoadSelection Node(RoadNodeId id) => new(RoadSelectionKind.Node, id.Value);

    private static RoadSelection Section(RoadSectionId id) => new(RoadSelectionKind.Section, id.Value);

    private static PublishedRoadNetwork Publish(RoadNetwork network)
    {
        var registry = new PublisherRegistry();
        registry.Register(new RoadNetworkPublisher(network));
        var context = default(StepContext) with { Step = 1 };
        registry.Publish(in context);
        Assert.True(registry.View.TryTakeNext(out var publication));
        return Assert.Single(publication.Shared<PublishedRoadNetwork>().ToArray());
    }
}
