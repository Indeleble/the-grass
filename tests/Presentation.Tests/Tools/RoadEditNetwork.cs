using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Tests.View;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;
using static TheGrass.Presentation.Tests.View.ViewFakes;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>A network drawn by hand and published as the simulation does, for the tests of what Edit erases.</summary>
internal sealed class RoadEditNetwork
{
    public const int Path = 0;
    public const int Footbridge = 1;

    private readonly List<CommandOutcome> _outcomes = [];
    private readonly PublisherRegistry _registry = new();
    private long _step;

    public RoadEditNetwork()
    {
        _registry.Register(new RoadNetworkPublisher(Network));
        _registry.Register(new FakePublisher((in PublishContext _, PublicationWriter writer) =>
        {
            foreach (var outcome in _outcomes)
            {
                writer.AddEvent(in outcome);
            }
        }));
    }

    public delegate void Reader(StepPublication publication, PublishedRoadNetwork network);

    public RoadNetwork Network { get; } = new(4, 4, 32_000);

    public static RoadSelection NodeOf(RoadNodeId node) => new(RoadSelectionKind.Node, node.Value);

    public static RoadSelection SectionOf(RoadSectionId section) => new(RoadSelectionKind.Section, section.Value);

    public static long[] Ids(params RoadSectionId[] sections) => [.. sections.Select(section => section.Value).Order()];

    public RoadNodeId Node(int xM, int zM) => Network.AddNode(new(xM * 1_000, zM * 1_000), 0);

    public RoadSectionId Planned(RoadNodeId start, RoadNodeId end, int type = Path)
    {
        var stroke = new Stroke(
            [new StrokePoint(Network.Node(start).Position), new StrokePoint(Network.Node(end).Position)], [default]);
        return Add(start, end, stroke, type);
    }

    public RoadSectionId Add(RoadNodeId start, RoadNodeId end, Stroke stroke, int type = Path) =>
        Network.AddSection(new RoadSectionDraft(
            Network.AddRoad(), start, end, type, 2_000, RoadPlanMode.Straight, RoadProfileMode.FollowTerrain, stroke));

    public RoadSectionId Built(RoadNodeId start, RoadNodeId end, int type = Path)
    {
        var id = Planned(start, end, type);
        Build(id);
        return id;
    }

    public void Build(RoadSectionId id)
    {
        Network.Transition(id, RoadSectionState.UnderConstruction);
        Network.Transition(id, RoadSectionState.Built);
    }

    /// <summary>The works that will replace a built section, between two nodes.</summary>
    public RoadSectionId Works(RoadSectionId old, RoadNodeId start, RoadNodeId end)
    {
        var works = Planned(start, end);
        Network.Replace(old, works);
        return works;
    }

    /// <summary>Three built sections that meet at a node.</summary>
    public (RoadNodeId Centre, RoadSectionId West, RoadSectionId East, RoadSectionId South) Tee(int xM = 50, int zM = 50)
    {
        var centre = Node(xM, zM);
        return (centre, Built(Node(xM - 10, zM), centre), Built(centre, Node(xM + 10, zM)), Built(centre, Node(xM, zM + 10)));
    }

    public void Publish(Reader read, params CommandOutcome[] outcomes)
    {
        _outcomes.Clear();
        _outcomes.AddRange(outcomes);
        _registry.Publish(ContextOf(++_step));
        var publication = Take(_registry.View);
        read(publication, publication.Shared<PublishedRoadNetwork>()[0]);
        _registry.View.Release(publication);
    }
}
