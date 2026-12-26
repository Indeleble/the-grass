using System;
using System.Linq;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Settlers.Lifecycle;
using Xunit;

namespace TheGrass.Simulation.Tests.Publicacion;

public sealed class ColonistFramesTests
{
    private readonly PublisherRegistry _registry = new();
    private PublishAction _publish = static (in PublishContext _, PublicationWriter _) => { };

    public ColonistFramesTests() =>
        _registry.Register(new FakePublisher(
            "fake.settlers",
            (in PublishContext context, PublicationWriter writer) => _publish(in context, writer)));

    [Fact]
    public void SettlersComeOutInIdOrderEachWithItsSliceOfTheVertices()
    {
        _publish = static (in PublishContext _, PublicationWriter writer) =>
        {
            writer.AddColonist(new SettlerId(9), [new(900, 0, 0), new(901, 0, 10), new(902, 0, 20)]);
            writer.AddColonist(new SettlerId(2), [new(200, 0, 0)]);
            writer.AddColonist(new SettlerId(5), [new(500, 0, 0), new(501, 0, 5)]);
        };

        var publication = Publish(1);

        var frames = publication.Colonists.ToArray();
        Assert.Equal([2L, 5L, 9L], frames.Select(frame => frame.Id.Value));
        Assert.Equal([1, 2, 3], frames.Select(frame => (int)frame.PathCount));
        foreach (var frame in frames)
        {
            var path = publication.PathVertices.Slice(frame.PathStart, frame.PathCount);
            Assert.Equal(frame.Id.Value * 100, path[0].X);
        }
    }

    [Fact]
    public void ASettlerThatStopsHasTwoVerticesInOnePlaceAndAJumpIsMarked()
    {
        _publish = static (in PublishContext _, PublicationWriter writer) =>
        {
            writer.AddColonist(new SettlerId(1), [new(0, 0, 0), new(500, 0, 400), new(500, 0, 900), new(800, 0, 1_000)]);
            writer.AddColonist(new SettlerId(2), [new(7, 8, 0)], ColonistFrameFlags.Jump);
        };

        var publication = Publish(1);

        var stopped = publication.PathVertices.Slice(1, 2);
        Assert.Equal((stopped[0].X, stopped[0].Z), (stopped[1].X, stopped[1].Z));
        Assert.NotEqual(stopped[0].InstantMs, stopped[1].InstantMs);
        Assert.Equal(ColonistFrameFlags.None, publication.Colonists[0].Flags);
        Assert.Equal(ColonistFrameFlags.Jump, publication.Colonists[1].Flags);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(PathVertex.MaxPerPath)]
    public void APathAtTheLimitsIsTaken(int count)
    {
        _publish = (in PublishContext _, PublicationWriter writer) =>
            writer.AddColonist(new SettlerId(1), PathOf(count));

        Assert.Equal(count, Publish(1).PathVertices.Length);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(PathVertex.MaxPerPath + 1)]
    public void APathWithTooFewOrTooManyVerticesIsRejected(int count) => AssertRejected(PathOf(count));

    [Fact]
    public void APathWhoseInstantsGoBackIsRejected() => AssertRejected([new(0, 0, 5), new(1, 0, 4)]);

    [Fact]
    public void APathWithANegativeInstantIsRejected() => AssertRejected([new(0, 0, -1)]);

    [Fact]
    public void MergedStepsKeepTheSettlersAndPathsOfTheNewest()
    {
        _publish = static (in PublishContext context, PublicationWriter writer) =>
            writer.AddColonist(new SettlerId(1), [new((int)context.StepContext.Step, 0, 0)]);

        // More steps than there are buffers, with a view that takes none of them.
        const int Steps = 12;
        for (var step = 1; step <= Steps; step++)
        {
            _registry.Publish(PublicationFakes.ContextOf(step));
        }

        while (_registry.View.TryTakeNext(out var older))
        {
            _registry.View.Release(older);
        }

        _registry.Publish(PublicationFakes.ContextOf(Steps + 1));
        var merged = PublicationFakes.Take(_registry.View);

        Assert.True(merged.FirstStep < merged.Step);
        Assert.Equal(1, merged.Colonists.Length);
        Assert.Equal(Steps + 1, Assert.Single(merged.PathVertices.ToArray()).X);
    }

    [Fact]
    public void DefaultValuesHoldNothing()
    {
        Assert.Equal(new PathVertex(0, 0, 0), default(PathVertex));
        Assert.Equal(0, default(ColonistFrame).PathCount);
        Assert.Equal(ColonistFrameFlags.None, default(ColonistFrame).Flags);
    }

    [Fact]
    public void PublishingSettlersAllocatesNothingOnceTheBuffersHaveGrown()
    {
        _publish = static (in PublishContext _, PublicationWriter writer) =>
        {
            Span<PathVertex> path = [new(0, 0, 0), new(1, 0, 1)];
            for (var id = 50; id > 0; id--)
            {
                writer.AddColonist(new SettlerId(id), path);
            }
        };

        for (var step = 1; step <= 20; step++)
        {
            _registry.View.Release(Publish(step));
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var step = 21; step <= 40; step++)
        {
            _registry.View.Release(Publish(step));
        }

        PublicationFakes.AssertAllocatesNoArrays(GC.GetAllocatedBytesForCurrentThread() - before, releases: 20);
    }

    private static PathVertex[] PathOf(int count) =>
        [.. Enumerable.Range(0, count).Select(i => new PathVertex(i, 0, i))];

    private StepPublication Publish(long step)
    {
        _registry.Publish(PublicationFakes.ContextOf(step));
        return PublicationFakes.Take(_registry.View);
    }

    private void AssertRejected(PathVertex[] path)
    {
        _publish = (in PublishContext _, PublicationWriter writer) => writer.AddColonist(new SettlerId(1), path);

        Assert.Throws<ArgumentException>(() => _registry.Publish(PublicationFakes.ContextOf(1)));
    }
}
