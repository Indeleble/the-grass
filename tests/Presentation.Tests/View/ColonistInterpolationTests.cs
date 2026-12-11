using System;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Settlers.Lifecycle;
using Xunit;
using static TheGrass.Presentation.Tests.View.ViewFakes;

namespace TheGrass.Presentation.Tests.View;

public class ColonistInterpolationTests
{
    // East for the first half of the step, then north: a right angle at (10 m, 0 m).
    private static readonly PathVertex[] Turn =
        [new(0, 0, 0), new(10_000, 0, 30_000), new(10_000, 10_000, 60_000)];

    [Theory]
    [InlineData(0.0, 0, 0)]
    [InlineData(0.25, 5, 0)]
    [InlineData(0.5, 10, 0)]
    [InlineData(0.75, 10, 5)]
    [InlineData(1.0, 10, 10)]
    public void ThePointFollowsThePolylineAtTheInstantOfTheFraction(double fraction, float x, float z)
    {
        var position = PositionAt(Published(Turn), fraction);

        Assert.Equal(new WorldPoint(x, z), position);
    }

    [Fact]
    public void ThePointNeverCutsTheCorner()
    {
        var publication = Published(Turn);

        for (var frame = 0; frame <= 1_000; frame++)
        {
            var position = PositionAt(publication, frame / 1_000.0);

            Assert.True(position.Z == 0 || position.X == 10, $"Off the path at {position}.");
        }
    }

    [Theory]
    [InlineData(0.25)]
    [InlineData(0.5)]
    [InlineData(0.75)]
    public void TwoVerticesInOnePlaceKeepTheSettlerStill(double fraction)
    {
        var publication = Published(
            [new(0, 0, 0), new(4_000, 2_000, 15_000), new(4_000, 2_000, 45_000), new(8_000, 2_000, 60_000)]);

        Assert.Equal(new WorldPoint(4, 2), PositionAt(publication, fraction));
    }

    [Fact]
    public void BeforeItsFirstVertexAndAfterItsLastTheSettlerStays()
    {
        var publication = Published([new(1_000, 1_000, 15_000), new(3_000, 1_000, 30_000)]);

        Assert.Equal(new WorldPoint(1, 1), PositionAt(publication, 0));
        Assert.Equal(new WorldPoint(3, 1), PositionAt(publication, 1));
    }

    [Fact]
    public void ASingleVertexIsAStillSettler()
    {
        var publication = Published([new(2_500, 500, 0)]);

        Assert.Equal(new WorldPoint(2.5f, 0.5f), PositionAt(publication, 0.4));
    }

    [Fact]
    public void AFrozenFractionGivesTheSamePosition()
    {
        var publication = Published(Turn);

        Assert.Equal(PositionAt(publication, 0.3), PositionAt(publication, 0.3));
    }

    [Fact]
    public void AJumpIsNotInterpolated()
    {
        var publication = Published(Turn, ColonistFrameFlags.Jump);

        Assert.Equal(new WorldPoint(10, 10), PositionAt(publication, 0));
    }

    [Fact]
    public void AMergedPublicationIsNotInterpolated()
    {
        var registry = Registry(Settler(Turn, default));
        for (var step = 1; step <= 12; step++)
        {
            registry.Publish(ContextOf(step));
        }

        var publication = LastOf(registry);

        Assert.True(publication.FirstStep < publication.Step);
        Assert.Equal(new WorldPoint(10, 10), PositionAt(publication, 0.25));
    }

    [Theory]
    [InlineData(-0.5, 0, 0)]
    [InlineData(1.5, 10, 10)]
    [InlineData(double.NegativeInfinity, 0, 0)]
    [InlineData(double.PositiveInfinity, 10, 10)]
    public void AFractionOutsideTheStretchIsHeldInside(double fraction, float x, float z)
    {
        Assert.Equal(new WorldPoint(x, z), PositionAt(Published(Turn), fraction));
    }

    [Theory]
    [InlineData(ColonistFrameFlags.None)]
    [InlineData(ColonistFrameFlags.Jump)]
    public void AFractionThatIsNotANumberIsRejected(ColonistFrameFlags flags)
    {
        var publication = Published(Turn, flags);

        Assert.Throws<ArgumentException>(() => PositionAt(publication, double.NaN));
    }

    [Fact]
    public void InterpolatingAllocatesNothing()
    {
        var publication = Published(Turn);
        PositionAt(publication, 0.1);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 1_000; frame++)
        {
            PositionAt(publication, frame / 1_000.0);
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    private static WorldPoint PositionAt(StepPublication publication, double fraction) =>
        StepInterpolation.ColonistPosition(publication, 0, fraction, StepSeconds);

    private static PublishAction Settler(PathVertex[] path, ColonistFrameFlags flags) =>
        (in PublishContext context, PublicationWriter writer) => writer.AddColonist(new SettlerId(1), path, flags);

    private static StepPublication Published(PathVertex[] path, ColonistFrameFlags flags = default)
    {
        var registry = Registry(Settler(path, flags));
        registry.Publish(ContextOf(1));
        return Take(registry.View);
    }

    // With no buffer left, the later steps are merged into the one that stays; publishing again sends it.
    private static StepPublication LastOf(PublisherRegistry registry)
    {
        while (registry.View.TryTakeNext(out var sent))
        {
            registry.View.Release(sent);
        }

        registry.PublishBetweenSteps();
        return Take(registry.View);
    }
}
