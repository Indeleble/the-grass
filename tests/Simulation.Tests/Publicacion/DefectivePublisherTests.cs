using System;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Water;
using Xunit;
using static TheGrass.Simulation.Tests.Publicacion.PublicationFakes;

namespace TheGrass.Simulation.Tests.Publicacion;

/// <summary>A publisher that writes what the view would misread is stopped (publicacion 019).</summary>
public sealed class DefectivePublisherTests
{
    private static readonly LayerId Heights = new(4);
    private static readonly ViewInterest Everything = new([], NeedsFullSnapshot: true);

    private readonly PublisherRegistry _registry = new();

    // CA-H019-1
    [Fact]
    public void TwoPublishersWithRowsOfTheSameType_AreRejectedNamingBoth()
    {
        Register("a.first", writer => writer.Add(1));
        Register("b.second", writer => writer.Add(2));

        var error = Assert.Throws<InvalidOperationException>(() => _registry.Publish(ContextOf(1)));

        Assert.Contains("a.first", error.Message, StringComparison.Ordinal);
        Assert.Contains("b.second", error.Message, StringComparison.Ordinal);
    }

    // CA-H019-1
    [Fact]
    public void TwoPublishersWithEventsOfTheSameType_AreRead()
    {
        Register("a.first", writer => writer.AddEvent(1));
        Register("b.second", writer => writer.AddEvent(2));

        _registry.Publish(ContextOf(1));

        Assert.Equal([1, 2], Take(_registry.View).Events<int>().ToArray());
    }

    // CA-H019-1: also while steps are merged, where the rows of the earlier one are replaced.
    [Fact]
    public void APublisherWithSeveralRowsOfAType_IsReadStepAfterStep()
    {
        Register("a.first", writer =>
        {
            writer.Add(1);
            writer.Add(2);
        });
        for (var step = 1; step <= 20; step++)
        {
            _registry.Publish(ContextOf(step));
        }

        Assert.Equal([1, 2], Take(_registry.View).Rows<int>().ToArray());
    }

    // CA-H019-2
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void APublisherWithoutAnId_IsNotRegistered(string? id) =>
        Assert.ThrowsAny<ArgumentException>(() => Register(id!, _ => { }));

    // CA-H019-3
    [Fact]
    public void ASnapshotSharedAsItsBaseType_IsRejectedNamingItsOwn()
    {
        Register("a.owner", writer => writer.Share<SharedSnapshot>(new Sheet()));

        var error = Assert.Throws<ArgumentException>(() => _registry.Publish(ContextOf(1)));

        Assert.Contains(nameof(Sheet), error.Message, StringComparison.Ordinal);
    }

    // CA-H019-4
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AChunkOfAStepMissingFromTheFullSnapshot_IsRejectedNamingItsLayerAndIndex(bool isBatch)
    {
        _registry.Register(new FakePublisher("a.owner", (in PublishContext context, PublicationWriter writer) =>
        {
            AddChunk(writer, 0, isBatch);
            if (!context.WholeLayers)
            {
                AddChunk(writer, 37, isBatch);
            }
        }));
        _registry.Publish(ContextOf(1));
        _registry.View.SetInterest(Everything);

        var error = Assert.Throws<InvalidOperationException>(() => _registry.PublishBetweenSteps());

        Assert.Contains("layer 4", error.Message, StringComparison.Ordinal);
        Assert.Contains("chunk 37", error.Message, StringComparison.Ordinal);
    }

    // CA-H019-4
    [Fact]
    public void AChunkOfTheToolRegion_IsNotMissedInTheFullSnapshot()
    {
        Register("a.owner", writer =>
            writer.AddRegionChunk<int>(Heights, 37, 1, new int[ChunkDeltaSet.ValuesPerChunk]));
        _registry.Publish(ContextOf(1));
        _registry.View.SetInterest(Everything);

        Assert.True(_registry.PublishBetweenSteps());
    }

    // CA-H019-4
    [Fact]
    public void AfterAFullSnapshotThatFailed_TheNextStepsArePublished()
    {
        _registry.Register(new FakePublisher("a.owner", (in PublishContext context, PublicationWriter writer) =>
        {
            writer.AddEvent(context.StepContext.Step);
            if (!context.WholeLayers)
            {
                AddChunk(writer, 37, isBatch: false);
            }
        }));
        _registry.Publish(ContextOf(1));
        _registry.View.Release(Take(_registry.View));
        _registry.View.SetInterest(Everything);
        Assert.Throws<InvalidOperationException>(() => _registry.PublishBetweenSteps());

        _registry.Publish(ContextOf(2));

        var publication = Take(_registry.View);
        Assert.Equal([2L], publication.Events<long>().ToArray());
        Assert.Equal(1, publication.Chunks.Headers.Length);
    }

    [Fact]
    public void AfterARepublicationThatFailed_TheNextStepsKeepTheirEvents()
    {
        var fails = false;
        _registry.Register(new FakePublisher("a.owner", (in PublishContext context, PublicationWriter writer) =>
        {
            if (fails)
            {
                throw new NotSupportedException();
            }

            writer.AddEvent(context.StepContext.Step);
        }));
        _registry.Publish(ContextOf(1));
        _registry.View.Release(Take(_registry.View));
        _registry.View.SetInterest(new ViewInterest([Heights], NeedsFullSnapshot: false));
        fails = true;
        Assert.Throws<NotSupportedException>(() => _registry.PublishBetweenSteps());

        fails = false;
        _registry.Publish(ContextOf(2));

        Assert.Equal([2L], Take(_registry.View).Events<long>().ToArray());
    }

    // CA-H019-5
    [Fact]
    public void TwoFramesOfTheSameSettler_AreRejectedNamingIt()
    {
        PathVertex[] path = [default];
        Register("a.owner", writer =>
        {
            writer.AddColonist(new SettlerId(8), path);
            writer.AddColonist(new SettlerId(3), path);
            writer.AddColonist(new SettlerId(8), path);
        });

        var error = Assert.Throws<InvalidOperationException>(() => _registry.Publish(ContextOf(1)));

        Assert.Contains("8", error.Message, StringComparison.Ordinal);
    }

    // CA-H019-7
    [Fact]
    public void ADailyLayerPublishedByItsCadence_IsRejectedBeforeItIsBuilt()
    {
        var datum = new LayerDatum();
        Register("a.owner", writer => writer.Publish(PublicationCadence.Daily, datum));

        var error = Assert.Throws<InvalidOperationException>(() => _registry.Publish(ContextOf(1)));

        Assert.Contains(nameof(IDailyLayerSource), error.Message, StringComparison.Ordinal);
        Assert.Equal(0, datum.Built);
    }

    private static void AddChunk(PublicationWriter writer, int chunk, bool isBatch)
    {
        if (isBatch)
        {
            writer.AddChunks<int>(
                Heights, new[] { new ChunkEdit(chunk, 1) }, new PooledPartitionRunner(2), (_, values) => values.Clear());
        }
        else
        {
            writer.AddChunk<int>(Heights, chunk, 1, new int[ChunkDeltaSet.ValuesPerChunk]);
        }
    }

    private void Register(string id, Action<PublicationWriter> publish) =>
        _registry.Register(new FakePublisher(
            id, (in PublishContext _, PublicationWriter writer) => publish(writer)));

    private sealed class Sheet : SharedSnapshot
    {
    }

    private sealed class Picture() : LayerSnapshot(Heights, 1)
    {
    }

    private sealed class LayerDatum : ICadencedDatum<Picture>
    {
        public int Built { get; private set; }

        public Picture DailySnapshot
        {
            get
            {
                Built++;
                return new Picture();
            }
        }

        public void CopyTo(PublicationWriter writer) => throw new NotSupportedException();
    }
}
