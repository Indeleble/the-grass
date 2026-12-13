using System;
using System.Linq;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>The highest water surface of each wet chunk, published for the camera (ADR-0017 D12).</summary>
public sealed class WaterCeilingPublisherTests
{
    private static readonly ChunkWater Dry = new(0, 0, 0, new Elevation(0));

    private readonly PublisherRegistry _registry = new();
    private WaterChunkSummary? _summary;
    private long _step;

    public WaterCeilingPublisherTests() => _registry.Register(new WaterCeilingPublisher(() => _summary));

    [Fact]
    public void Publish_SendsOneRowPerWetChunkWithItsHighestSurface()
    {
        _summary = SummaryOf(Dry, Wet(120_000), Dry, Wet(95_000));

        var rows = Publish();

        Assert.Equal([new(1, new Elevation(120_000)), new(3, new Elevation(95_000))], rows);
    }

    [Fact]
    public void Publish_BeforeTheFirstSummary_SendsNoRow()
    {
        _summary = null;

        Assert.Empty(Publish());
    }

    [Fact]
    public void Publish_BetweenSteps_SendsTheRowsOfTheSummaryInForce()
    {
        _summary = SummaryOf(Wet(120_000));
        var context = default(StepContext) with { Step = 1 };
        _registry.StandAt(in context);
        _registry.View.SetInterest(new ViewInterest([], true));

        Assert.True(_registry.PublishBetweenSteps());

        Assert.Equal([new(0, new Elevation(120_000))], Take());
    }

    [Fact]
    public void Publish_AChunkThatDries_IsNotInTheNextPublication()
    {
        _summary = SummaryOf(Wet(120_000), Wet(95_000));
        Publish();
        _summary = SummaryOf(Dry, Wet(95_000));

        Assert.Equal([new(1, new Elevation(95_000))], Publish());
    }

    [Fact]
    public void Publish_TheSummaryOfARunningWorld_DoesNotChangeTheHashOfTheWater()
    {
        using var world = new WaterProcessesTests.TestWorld();
        var registry = new PublisherRegistry();
        registry.Register(new WaterCeilingPublisher(() => world.Water.Publication.Summary));
        world.Run(10);
        var before = world.Hash();

        var context = default(StepContext) with { Step = 10 };
        registry.Publish(in context);

        Assert.Equal(before, world.Hash());
        Assert.True(registry.View.TryTakeNext(out var publication));
        Assert.NotEmpty(publication.Rows<ChunkWaterCeilingRow>().ToArray());
    }

    [Fact]
    public void Constructor_WithoutASourceOfSummaries_Throws() =>
        Assert.Throws<ArgumentNullException>(() => new WaterCeilingPublisher(null!));

    private static ChunkWater Wet(int surfaceUnits) => new(1, 1, 1, new Elevation(surfaceUnits));

    private static WaterChunkSummary SummaryOf(params ChunkWater[] chunks) => new(0, chunks);

    private ChunkWaterCeilingRow[] Publish()
    {
        var context = default(StepContext) with { Step = ++_step };
        _registry.Publish(in context);

        return Take();
    }

    private ChunkWaterCeilingRow[] Take()
    {
        Assert.True(_registry.View.TryTakeNext(out var publication));
        var rows = publication.Rows<ChunkWaterCeilingRow>().ToArray();
        _registry.View.Release(publication);

        return rows;
    }
}
