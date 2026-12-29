using System;
using System.Linq;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.Publication;
using Xunit;

namespace TheGrass.Presentation.Tests.View;

/// <summary>The copy the view keeps of the ditches (obras-hidraulicas 013).</summary>
public sealed class DitchMirrorTests
{
    private const int Chunks = 4;

    // Chunks of 32 m, and a metre of margin.
    private static readonly RoadFieldSettings Settings = new(32_000, 250, 1_000);

    [Fact]
    public void ANewDitch_MarksTheChunksItRunsThroughAndIsKept()
    {
        var mirror = Mirror();
        var ditch = Ditch(1, new(10_000, 16_000), new(50_000, 16_000));

        var marked = mirror.Update([ditch]);

        Assert.Equal([0, 1], marked);
        Assert.Equal([ditch], mirror.Ditches);
    }

    [Fact]
    public void AnotherDitch_MarksOnlyItsOwnChunks()
    {
        var mirror = Mirror();
        var first = Ditch(1, new(10_000, 16_000), new(20_000, 16_000));
        mirror.Update([first]);

        var marked = mirror.Update([first, Ditch(2, new(80_000, 80_000), new(90_000, 80_000))]);

        Assert.Equal([10], marked);
        Assert.Equal(2, mirror.Ditches.Count);
    }

    [Fact]
    public void ARemovedDitch_MarksItsChunksAndLeavesTheCopy()
    {
        var mirror = Mirror();
        mirror.Update([Ditch(1, new(10_000, 16_000), new(50_000, 16_000))]);

        var marked = mirror.Update([]);

        Assert.Equal([0, 1], marked);
        Assert.Empty(mirror.Ditches);
    }

    [Fact]
    public void TheSameDitchesAgain_MarkNothing()
    {
        var mirror = Mirror();
        var first = mirror.Update([Ditch(1, new(10_000, 16_000), new(20_000, 16_000))]);

        var marked = mirror.Update([Ditch(1, new(10_000, 16_000), new(20_000, 16_000))]);

        Assert.Equal([0], first);
        Assert.Empty(marked);
    }

    // The margin and half the width reach the next chunk from 1.25 m away, not from a millimetre further.
    [Theory]
    [InlineData(30_750, 2)]
    [InlineData(30_749, 1)]
    public void TheReachOfADitch_IsHalfItsWidthAndTheMargin(int endX, int chunks)
    {
        var marked = Mirror().Update([Ditch(1, new(10_000, 16_000), new(endX, 16_000))]);

        Assert.Equal(Enumerable.Range(0, chunks), marked);
    }

    [Fact]
    public void Apply_TakesTheDitchesOfThePublication()
    {
        var published = new PublishedDitches([Ditch(1, new(10_000, 16_000), new(50_000, 16_000))]);
        var registry = new PublisherRegistry();
        registry.Register(new Sharing(published));
        registry.Publish(new(1, 60, default, default, 0, default, ClosesDay: false));
        Assert.True(registry.View.TryTakeNext(out var publication));
        var mirror = Mirror();

        var marked = mirror.Apply(publication);

        Assert.Equal([0, 1], marked);
        Assert.Equal(published.Ditches, mirror.Ditches);

        // Without changes it is not compared again, and nothing is allocated.
        var before = GC.GetAllocatedBytesForCurrentThread();
        var again = mirror.Apply(publication);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.Empty(again);
    }

    private static DitchMirror Mirror() => new(Settings, Chunks, Chunks);

    private static PublishedDitch Ditch(long id, Mm2 start, Mm2 end) => new(id, 0, 500, [start, end], []);

    private sealed class Sharing(PublishedDitches ditches) : IStatePublisher
    {
        public string PublisherId => "test.ditches";

        public void Publish(in PublishContext context, PublicationWriter writer) => writer.Share(ditches);
    }
}
