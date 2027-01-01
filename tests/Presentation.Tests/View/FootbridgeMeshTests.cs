using System;
using System.Collections.Immutable;
using System.Linq;
using System.Numerics;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Presentation.Tests.View;

// Story caminos 037: the deck and the pillars of the built footbridges, from the published network. The meshes are
// closed, so their signed volume says that every face looks outwards and that they have the size asked for.
public class FootbridgeMeshTests
{
    private const int Dirt = 0;
    private const int Deck = 1;
    private const int Metre = 10_000;
    private const float Tolerance = 0.001f;

    private static readonly FootbridgeShape Shape = new(150, 200, 0);

    [Fact]
    public void Of_ABuiltFootbridge_HasADeckOfItsWidthAndThicknessBelowTheHeightOfItsNodes()
    {
        var network = Network(Deck, (2 * Metre, 2 * Metre), [new(10_000, 20_000), new(19_000, 20_000)]);

        var mesh = Assert.Single(Meshes(network, _ => 0));

        Assert.Equal(9f * 3f * 0.15f, Volume(mesh), Tolerance);
        AssertBox(mesh, new(10f, 1.85f, 18.5f), new(19f, 2f, 21.5f));
    }

    // The top of the deck is a straight ramp by the distance along its axis, round its bend too.
    [Fact]
    public void Of_AFootbridgeBetweenNodesOfTwoHeights_RampsAlongItsAxis()
    {
        var network = Network(Deck, (Metre, 2 * Metre), [new(10_000, 20_000), new(16_000, 20_000), new(16_000, 26_000)]);

        var mesh = Assert.Single(Meshes(network, _ => 0));

        // The two corners of the mitred bend, halfway up the ramp.
        Assert.Contains(mesh.Vertices, vertex => Near(vertex, new(17.5f, 1.5f, 18.5f)));
        Assert.Contains(mesh.Vertices, vertex => Near(vertex, new(14.5f, 1.5f, 21.5f)));
        Assert.Contains(mesh.Vertices, vertex => Near(vertex, new(17.5f, 1.35f, 18.5f)));
        Assert.Equal(12f * 3f * 0.15f, Volume(mesh), Tolerance);
    }

    // A pillar from the ground of its own point to the underside of the deck over it.
    [Fact]
    public void Of_AFootbridgeWithPillars_RaisesAPrismFromTheGroundToTheUnderside()
    {
        var network = Network(Deck, (2 * Metre, 2 * Metre), [new(10_000, 20_000), new(19_000, 20_000)]);
        network.RememberPiers(network.SectionIds[0], [new(30_000, new(13_000, 20_000), default)]);

        var mesh = Assert.Single(Meshes(network, point => point.X is > 12f and < 14f ? 0.5f : 0f));

        var prism = 0.2f * 0.2f * (1.85f - 0.5f);
        Assert.Equal((9f * 3f * 0.15f) + prism, Volume(mesh), Tolerance);
        Assert.Contains(mesh.Vertices, vertex => Near(vertex, new(12.9f, 0.5f, 19.9f)));
        Assert.Contains(mesh.Vertices, vertex => Near(vertex, new(13.1f, 1.85f, 20.1f)));
    }

    // Each side of the pillar meets the underside at its own distance, so that no slit opens on a ramp.
    [Fact]
    public void Of_APillarUnderARamp_EndsOnTheUndersideAtEachOfItsSides()
    {
        var network = Network(Deck, (Metre, 2 * Metre), [new(10_000, 20_000), new(19_000, 20_000)]);
        network.RememberPiers(network.SectionIds[0], [new(30_000, new(13_000, 20_000), default)]);

        var mesh = Assert.Single(Meshes(network, _ => 0));

        Assert.Contains(mesh.Vertices, vertex => Near(vertex, new(12.9f, 0.85f + (2.9f / 9f), 19.9f)));
        Assert.Contains(mesh.Vertices, vertex => Near(vertex, new(13.1f, 0.85f + (3.1f / 9f), 20.1f)));
    }

    // On a slope the foot goes down to the lowest corner, so that no edge of the pillar hangs.
    [Fact]
    public void Of_APillarOnASlope_StandsOnTheGroundOfItsLowestCorner()
    {
        var network = Network(Deck, (2 * Metre, 2 * Metre), [new(10_000, 20_000), new(19_000, 20_000)]);
        network.RememberPiers(network.SectionIds[0], [new(30_000, new(13_000, 20_000), default)]);

        var mesh = Assert.Single(Meshes(network, point => ((point.X - 12f) * 0.5f) + (point.Z - 19.9f)));

        Assert.Contains(mesh.Vertices, vertex => Near(vertex, new(12.9f, 0.45f, 19.9f)));
        Assert.Contains(mesh.Vertices, vertex => Near(vertex, new(13.1f, 0.45f, 20.1f)));
    }

    // Story 045: the ground reaches the heights of the nodes, so the deck is drawn a little over them.
    [Fact]
    public void Of_AShapeWithALift_RaisesTheDeckAndTheHeadsOfItsPillarsByIt()
    {
        var network = Network(Deck, (2 * Metre, 2 * Metre), [new(10_000, 20_000), new(19_000, 20_000)]);
        network.RememberPiers(network.SectionIds[0], [new(30_000, new(13_000, 20_000), default)]);

        var mesh = Assert.Single(FootbridgeMesh.Of(Publish(network), Deck, Shape with { DeckLiftMm = 10 }, _ => 0f));

        AssertBox(mesh, new(10f, 0f, 18.5f), new(19f, 2.01f, 21.5f));
        Assert.Contains(mesh.Vertices, vertex => Near(vertex, new(13.1f, 1.86f, 20.1f)));
        var prism = 0.2f * 0.2f * 1.86f;
        Assert.Equal((9f * 3f * 0.15f) + prism, Volume(mesh), Tolerance);
    }

    [Theory]
    [InlineData(1.85f)]
    [InlineData(3f)]
    public void Of_APillarWithNoHeight_RaisesNoPrism(float ground)
    {
        var network = Network(Deck, (2 * Metre, 2 * Metre), [new(10_000, 20_000), new(19_000, 20_000)]);
        network.RememberPiers(network.SectionIds[0], [new(30_000, new(13_000, 20_000), default)]);

        var mesh = Assert.Single(Meshes(network, _ => ground));

        Assert.Equal(9f * 3f * 0.15f, Volume(mesh), Tolerance);
    }

    [Theory]
    [InlineData(Dirt, true)]
    [InlineData(Deck, false)]
    public void Of_ARoadOnTheGroundOrAFootbridgeNotBuilt_HasNoMesh(int type, bool isBuilt)
    {
        var network = Network(type, (Metre, Metre), [new(10_000, 20_000), new(19_000, 20_000)], isBuilt);

        Assert.Empty(Meshes(network, _ => 0));
    }

    // Story 038: the field no longer paints a footbridge, so it stays seen while it stands.
    [Theory]
    [InlineData(RoadSectionState.BeingReplaced)]
    [InlineData(RoadSectionState.Dismantling)]
    public void Of_AFootbridgeStillStanding_HasItsMesh(RoadSectionState state)
    {
        var network = Network(Deck, (Metre, Metre), [new(10_000, 20_000), new(19_000, 20_000)]);
        network.Transition(network.SectionIds[0], state);

        Assert.Single(Meshes(network, _ => 0));
    }

    [Fact]
    public void Of_TheSamePublication_GivesTheSameMesh()
    {
        var network = Network(Deck, (Metre, 2 * Metre), [new(10_000, 20_000), new(19_000, 23_000)]);
        network.RememberPiers(network.SectionIds[0], [new(30_000, new(13_000, 21_000), default)]);
        var published = Publish(network);

        var first = Assert.Single(FootbridgeMesh.Of(published, Deck, Shape, _ => 0));
        var second = Assert.Single(FootbridgeMesh.Of(published, Deck, Shape, _ => 0));

        Assert.NotEmpty(first.Triangles);
        Assert.Equal(first.SectionId, second.SectionId);
        Assert.Equal(first.Vertices, second.Vertices);
        Assert.Equal(first.Triangles, second.Triangles);
    }

    private static ImmutableArray<FootbridgeSectionMesh> Meshes(RoadNetwork network, Func<WorldPoint, float> ground) =>
        FootbridgeMesh.Of(Publish(network), Deck, Shape, ground);

    private static RoadNetwork Network(int type, (int Start, int End) heights, Mm2[] axis, bool isBuilt = true)
    {
        var network = new RoadNetwork(4, 4, 64_000);
        var start = network.AddNode(axis[0], heights.Start);
        var end = network.AddNode(axis[^1], heights.End);
        var id = network.AddSection(new(
            network.AddRoad(), start, end, type, 3_000, RoadPlanMode.Straight, RoadProfileMode.FixedGrade,
            new Stroke([.. axis.Select(point => new StrokePoint(point))], new Primitive[axis.Length - 1])));
        if (isBuilt)
        {
            network.Transition(id, RoadSectionState.UnderConstruction);
            network.Transition(id, RoadSectionState.Built);
        }

        return network;
    }

    private static PublishedRoadNetwork Publish(RoadNetwork network)
    {
        var registry = new PublisherRegistry();
        registry.Register(new RoadNetworkPublisher(network));
        registry.Publish(default(StepContext) with { Step = 1 });
        Assert.True(registry.View.TryTakeNext(out var publication));

        return Assert.Single(publication.Shared<PublishedRoadNetwork>().ToArray());
    }

    // Godot takes the clockwise side of a triangle as its front, so outward faces give a negative signed sum.
    private static float Volume(FootbridgeSectionMesh mesh) => -mesh.Triangles.Chunk(3).Sum(triangle => Vector3.Dot(
        mesh.Vertices[triangle[0]], Vector3.Cross(mesh.Vertices[triangle[1]], mesh.Vertices[triangle[2]]))) / 6f;

    private static bool Near(Vector3 vertex, Vector3 expected) => Vector3.Distance(vertex, expected) < Tolerance;

    private static void AssertBox(FootbridgeSectionMesh mesh, Vector3 low, Vector3 high)
    {
        Assert.True(Near(mesh.Vertices.Aggregate(Vector3.Min), low), $"{mesh.Vertices.Aggregate(Vector3.Min)}");
        Assert.True(Near(mesh.Vertices.Aggregate(Vector3.Max), high), $"{mesh.Vertices.Aggregate(Vector3.Max)}");
    }
}
