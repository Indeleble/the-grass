using System;
using System.Collections.Generic;
using TheGrass.Presentation.Time;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Publication;
using Xunit;
using static TheGrass.Presentation.Tests.View.ViewFakes;

namespace TheGrass.Presentation.Tests.View;

public class RefreshThrottleTests
{
    private const int FramesPerSecond = 60;
    private const int Seconds = 10;

    private static readonly RefreshSettings TwoHertz = new(Hz: 2, MinHz: 1, MaxHz: 4);

    [Fact]
    public void AtFiftySpeedTheShownValueChangesAtMostAtTheRefreshRate()
    {
        var clock = new Clock();
        var registry = CountingRegistry();
        var consumer = new PublicationConsumer(registry.View, new ViewMirror());
        var throttle = Throttle(clock, TwoHertz);
        var changes = new List<Panel>();
        var due = TimeSpan.Zero;
        var step = 0L;

        for (var frame = 0; frame < FramesPerSecond * Seconds; frame++)
        {
            clock.Now = TimeSpan.FromSeconds((double)frame / FramesPerSecond);

            // 50x at 0.75 s per step: far more than one step per frame.
            registry.Publish(ContextOf(++step));
            registry.Publish(ContextOf(++step));
            consumer.Consume();
            if (throttle.Update(consumer.Current!))
            {
                changes.Add(throttle.Shown);
                Assert.Equal(step, throttle.Shown.Count);
                Assert.True(clock.Now >= due);
                due = clock.Now + TimeSpan.FromSeconds(0.5);
            }
        }

        Assert.InRange(changes.Count, 18, 2 * Seconds);
    }

    [Fact]
    public void EveryFieldOfARefreshComesFromTheSameStep()
    {
        var registry = CountingRegistry();
        registry.Publish(ContextOf(7));
        var publication = Take(registry.View);
        var throttle = Throttle(new Clock(), TwoHertz);

        Assert.True(throttle.Update(publication));

        Assert.Equal(new Panel(7, 7, 70), throttle.Shown);
    }

    [Fact]
    public void WhatIsShownOutlivesTheReleaseOfItsPublication()
    {
        var registry = CountingRegistry();
        registry.Publish(ContextOf(3));
        var publication = Take(registry.View);
        var throttle = Throttle(new Clock(), TwoHertz);
        throttle.Update(publication);

        registry.View.Release(publication);

        Assert.Equal(new Panel(3, 3, 30), throttle.Shown);
    }

    [Fact]
    public void InAPausedGameTheLastPublicationStays()
    {
        var clock = new Clock();
        var registry = CountingRegistry();
        registry.Publish(ContextOf(4));
        var publication = Take(registry.View);
        var throttle = Throttle(clock, TwoHertz);
        throttle.Update(publication);

        for (var second = 1; second <= 5; second++)
        {
            clock.Now = TimeSpan.FromSeconds(second);
            throttle.Update(publication);

            Assert.Equal(new Panel(4, 4, 40), throttle.Shown);
        }
    }

    [Theory]
    [InlineData(1, 1_000)]
    [InlineData(3, 334)]
    [InlineData(4, 250)]
    public void TheNextRefreshWaitsTheWholeInterval(int hz, int milliseconds)
    {
        var clock = new Clock { Now = TimeSpan.FromSeconds(100) };
        var registry = CountingRegistry();
        registry.Publish(ContextOf(1));
        var publication = Take(registry.View);
        var throttle = Throttle(clock, new RefreshSettings(hz, MinHz: 1, MaxHz: 4));
        Assert.True(throttle.Update(publication));

        clock.Now += TimeSpan.FromMilliseconds(milliseconds - 1);
        Assert.False(throttle.Update(publication));
        clock.Now += TimeSpan.FromMilliseconds(1);
        Assert.True(throttle.Update(publication));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    [InlineData(-2)]
    public void ARateOutsideItsRangeIsRejected(int hz)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => Throttle(new Clock(), new RefreshSettings(hz, MinHz: 1, MaxHz: 4)));
    }

    [Theory]
    [InlineData(0, 4)]
    [InlineData(3, 2)]
    public void ARangeThatMakesNoSenseIsRejected(int min, int max)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => Throttle(new Clock(), new RefreshSettings(Hz: 2, min, max)));
    }

    [Fact]
    public void AFrameWithoutARefreshAllocatesNothing()
    {
        var clock = new Clock();
        var registry = CountingRegistry();
        registry.Publish(ContextOf(1));
        var publication = Take(registry.View);
        var throttle = Throttle(clock, TwoHertz);
        throttle.Update(publication);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 1_000; frame++)
        {
            clock.Now = TimeSpan.FromMilliseconds(frame * 7);
            throttle.Update(publication);
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    private static RefreshThrottle<Panel> Throttle(IRealTimeSource clock, RefreshSettings settings) =>
        new(clock, settings, static publication => new Panel(
            publication.Step, publication.Rows<long>()[0], publication.Rows<long>()[0] * 10));

    private static PublisherRegistry CountingRegistry() =>
        Registry((in PublishContext context, PublicationWriter writer) => writer.Add(context.StepContext.Step));

    private readonly record struct Panel(long Step, long Count, long Tens);

    private sealed class Clock : IRealTimeSource
    {
        public TimeSpan Now { get; set; }
    }
}
