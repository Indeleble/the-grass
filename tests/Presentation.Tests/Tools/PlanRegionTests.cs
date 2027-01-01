using System;
using System.Collections.Immutable;
using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story calidad-de-codigo 007: whether the region a tool asked for has arrived.</summary>
public class PlanRegionTests
{
    private readonly PlanRegion _region = new();

    [Fact]
    public void WithNoRegionAsked_ThereIsNothingToWaitFor()
    {
        Assert.True(_region.HasArrived);
    }

    [Fact]
    public void ARegionServedWhole_HasArrived()
    {
        _region.Ask([1, 4, 5]);

        _region.Serve([1, 4, 5]);

        Assert.True(_region.HasArrived);
    }

    // Nothing served, and the first, middle and last chunk missing, or all of them.
    public static TheoryData<ImmutableArray<int>> ServedWithSomethingMissing =>
        new()
        {
            ImmutableArray<int>.Empty,
            ImmutableArray.Create(4, 5),
            ImmutableArray.Create(1, 5),
            ImmutableArray.Create(1, 4),
            ImmutableArray.Create(0, 2, 3, 6),
        };

    [Theory]
    [MemberData(nameof(ServedWithSomethingMissing))]
    public void ARegionWithAChunkMissing_HasNotArrived(ImmutableArray<int> served)
    {
        _region.Ask([1, 4, 5]);

        _region.Serve(served);

        Assert.False(_region.HasArrived);
    }

    [Fact]
    public void ChunksServedBeyondTheOnesAsked_DoNotMatter()
    {
        _region.Ask([1, 4]);

        _region.Serve([0, 1, 2, 3, 4, 5]);

        Assert.True(_region.HasArrived);
    }

    [Fact]
    public void AnEmptyRegion_HasArrived_WhateverWasServed()
    {
        _region.Serve([2, 3]);

        _region.Ask([]);

        Assert.True(_region.HasArrived);
    }

    [Fact]
    public void APublicationBuiltForNoRegion_ServesNothing()
    {
        _region.Ask([1]);
        _region.Serve([1]);

        _region.Serve(default);

        Assert.False(_region.HasArrived);
    }

    [Fact]
    public void AskingGivesTheRegionBack_AndTheAnswerFollowsTheLatestOne()
    {
        _region.Serve([1, 2]);

        Assert.Equal([1, 2], _region.Ask([1, 2]));
        Assert.True(_region.HasArrived);
        _region.Ask([3]);
        Assert.False(_region.HasArrived);
    }

    [Fact]
    public void AnotherRegion_IsComparedWithTheServedOne_AndTheAskedOneStays()
    {
        _region.Ask([7]);
        _region.Serve([1, 2]);

        Assert.True(_region.Covers([2]));
        Assert.False(_region.Covers([2, 7]));
        Assert.False(_region.HasArrived);
    }

    [Fact]
    public void AFrameWithNothingNew_AllocatesNothing()
    {
        ImmutableArray<int> chunks = [1, 4, 5];
        _region.Ask(chunks);
        _region.Serve(chunks);
        var arrived = 0;

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 100; frame++)
        {
            _region.Serve(chunks);
            arrived += _region.HasArrived && _region.Covers(chunks) ? 1 : 0;
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.Equal(100, arrived);
    }
}
