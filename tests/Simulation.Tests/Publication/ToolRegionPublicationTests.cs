using System;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Publication;
using Xunit;

namespace TheGrass.Simulation.Tests.Publication;

// The region of the open tool reaches the publishers, in a step and between steps (ADR-0010 D8, note of 2026-12-02).
public class ToolRegionPublicationTests
{
    private static readonly LayerId RegionLayer = new(901);
    private static readonly LayerId PlainLayer = new(902);

    private readonly PublisherRegistry _registry = new();
    private readonly RecordingPublisher _publisher = new();

    public ToolRegionPublicationTests() => _registry.Register(_publisher);

    [Fact]
    public void Publish_AViewThatDeclaresTwoChunks_GivesThemToThePublishers()
    {
        _registry.View.SetInterest(new ViewInterest([], false) { ToolRegionChunks = [3, 4] });

        _registry.Publish(StepContextAt(5));

        Assert.Equal([3, 4], _publisher.LastRegion);
    }

    [Fact]
    public void Publish_AViewWithNoRegion_GivesAnEmptyOne()
    {
        _registry.Publish(StepContextAt(5));

        Assert.Empty(_publisher.LastRegion);
    }

    [Fact]
    public void PublishBetweenSteps_ANewRegion_DeliversItsChunksWithTheStepItStandsAt()
    {
        _registry.StandAt(StepContextAt(7));
        _registry.View.SetInterest(new ViewInterest([], false) { ToolRegionChunks = [3, 4] });

        Assert.True(_registry.PublishBetweenSteps());

        Assert.True(_registry.View.TryTakeNext(out var publication));
        Assert.Equal(7, publication.Step);
        Assert.Equal([(RegionLayer, 3), (RegionLayer, 4)], HeadersOf(publication));
    }

    [Fact]
    public void PublishBetweenSteps_ChunksOfAnotherKind_AreStillDropped()
    {
        _registry.StandAt(StepContextAt(7));
        _registry.View.SetInterest(new ViewInterest([], false) { ToolRegionChunks = [3] });

        _registry.PublishBetweenSteps();

        Assert.True(_registry.View.TryTakeNext(out var publication));
        Assert.DoesNotContain(HeadersOf(publication), header => header.Layer == PlainLayer);
    }

    [Fact]
    public void FullSnapshot_GivesNoRegionAndKeepsNoRegionChunk()
    {
        _registry.StandAt(StepContextAt(7));
        _registry.View.SetInterest(new ViewInterest([], true) { ToolRegionChunks = [3] });

        _registry.PublishBetweenSteps();

        Assert.True(_registry.View.TryTakeNext(out var publication));
        var snapshot = Assert.Single(publication.Shared<FullSnapshot>().ToArray());
        Assert.DoesNotContain(snapshot.Chunks.Headers.ToArray(), header => header.Layer == RegionLayer);
        Assert.Empty(_publisher.WholeLayersRegion);
    }

    [Fact]
    public void Publish_TheRegionOfTheInterest_IsKeptInThePublication()
    {
        _registry.View.SetInterest(new ViewInterest([], false) { ToolRegionChunks = [3] });

        _registry.Publish(StepContextAt(5));

        Assert.True(_registry.View.TryTakeNext(out var publication));
        Assert.Equal([3], publication.ToolRegionChunks);
    }

    [Fact]
    public void Publish_NoToolOpen_GivesAPublicationWithAnEmptyRegion()
    {
        _registry.Publish(StepContextAt(5));

        Assert.True(_registry.View.TryTakeNext(out var publication));
        Assert.Empty(publication.ToolRegionChunks);
    }

    [Fact]
    public void Publish_MergedPublications_KeepTheRegionOfTheLastStep()
    {
        _registry.View.SetInterest(new ViewInterest([], false) { ToolRegionChunks = [3] });
        _registry.Publish(StepContextAt(5));
        _registry.View.SetInterest(new ViewInterest([], false) { ToolRegionChunks = [4] });
        _registry.Publish(StepContextAt(6));

        var publications = new System.Collections.Generic.List<StepPublication>();
        while (_registry.View.TryTakeNext(out var next))
        {
            publications.Add(next);
        }

        Assert.Equal([3], publications[0].ToolRegionChunks);
        Assert.Equal([4], publications[^1].ToolRegionChunks);
    }

    private static StepContext StepContextAt(long step) => default(StepContext) with { Step = step };

    private static (LayerId Layer, int Chunk)[] HeadersOf(StepPublication publication) =>
        publication.Chunks.Headers.ToArray().Select(header => (header.Layer, header.ChunkIndex)).ToArray();

    private sealed class RecordingPublisher : IStatePublisher
    {
        private readonly byte[] _values = new byte[ChunkDeltaSet.ValuesPerChunk];

        public ImmutableArray<int> LastRegion { get; private set; } = [];

        public ImmutableArray<int> WholeLayersRegion { get; private set; } = [];

        public string PublisherId => "test.region";

        public void Publish(in PublishContext context, PublicationWriter writer)
        {
            var region = context.ToolRegionChunks.IsDefault ? [] : context.ToolRegionChunks;
            if (context.WholeLayers)
            {
                WholeLayersRegion = region;
            }
            else
            {
                LastRegion = region;
            }

            foreach (var chunk in region)
            {
                writer.AddRegionChunk<byte>(RegionLayer, chunk, 1, _values);
            }

            writer.AddChunk<byte>(PlainLayer, 0, 1, _values);
        }
    }
}
