using System;
using System.Collections.Generic;
using TheGrass.Presentation.View;
using Xunit;

namespace TheGrass.Presentation.Tests.View;

/// <summary>The layers of the road texture array, handed out without the engine (story 023b-1, CA-H023b1-2 and -4).</summary>
public class RoadTileSlotsTests
{
    private const int Chunks = 16;

    private readonly List<string> _diagnostics = [];

    private RoadTileSlots Slots(int layersMax) => new(Chunks, layersMax, _diagnostics.Add);

    [Fact]
    public void AChunkThatGetsATile_GetsTheFirstFreeLayer()
    {
        var slots = Slots(4);

        Assert.True(slots.TryAssign(7, out var layer));

        Assert.Equal(0, layer);
        Assert.Equal(0, slots.LayerOf(7));
    }

    [Fact]
    public void AChunkWithoutATile_HasNoLayer()
    {
        Assert.Equal(RoadTileSlots.NoLayer, Slots(4).LayerOf(3));
    }

    [Fact]
    public void TwoChunks_GetTwoDifferentLayers()
    {
        var slots = Slots(4);

        slots.TryAssign(7, out var first);
        slots.TryAssign(2, out var second);

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void AChunkThatAlreadyHadALayer_KeepsTheSameOne()
    {
        var slots = Slots(4);
        slots.TryAssign(7, out var first);
        slots.TryAssign(2, out _);

        Assert.True(slots.TryAssign(7, out var again));

        Assert.Equal(first, again);
    }

    [Fact]
    public void ReleasingAChunk_FreesItsLayer_AndTheNextTileReusesIt()
    {
        var slots = Slots(4);
        slots.TryAssign(7, out var freed);
        slots.TryAssign(2, out _);

        Assert.Equal(freed, slots.Release(7));
        slots.TryAssign(9, out var reused);

        Assert.Equal(RoadTileSlots.NoLayer, slots.LayerOf(7));
        Assert.Equal(freed, reused);
    }

    [Fact]
    public void ReleasingAChunkWithoutALayer_FreesNothing()
    {
        Assert.Equal(RoadTileSlots.NoLayer, Slots(4).Release(5));
    }

    [Fact]
    public void WithEveryLayerTaken_ATileThatDoesNotFitGetsNone_AndTheResidentOnesStay()
    {
        var slots = Slots(2);
        slots.TryAssign(1, out var one);
        slots.TryAssign(2, out var two);

        Assert.False(slots.TryAssign(3, out var none));

        Assert.Equal(RoadTileSlots.NoLayer, none);
        Assert.Equal(RoadTileSlots.NoLayer, slots.LayerOf(3));
        Assert.Equal(one, slots.LayerOf(1));
        Assert.Equal(two, slots.LayerOf(2));
        Assert.Equal(1, slots.DroppedTotal);
    }

    [Fact]
    public void WithEveryLayerTaken_AResidentChunkStillRewritesItsTile()
    {
        var slots = Slots(1);
        slots.TryAssign(1, out var layer);

        Assert.True(slots.TryAssign(1, out var again));

        Assert.Equal(layer, again);
        Assert.Equal(0, slots.DroppedTotal);
    }

    [Fact]
    public void TheDroppedTilesOfACommit_GoToTheDiagnosticsOnce()
    {
        var slots = Slots(1);
        slots.TryAssign(1, out _);
        slots.TryAssign(2, out _);
        slots.TryAssign(3, out _);

        Assert.Empty(_diagnostics);
        slots.EndCommit();

        var line = Assert.Single(_diagnostics);
        Assert.Contains("2", line, StringComparison.Ordinal);
    }

    [Fact]
    public void ACommitWithoutDroppedTiles_WritesNoDiagnostic()
    {
        var slots = Slots(1);
        slots.TryAssign(1, out _);
        slots.TryAssign(2, out _);
        slots.EndCommit();

        slots.EndCommit();

        Assert.Single(_diagnostics);
    }

    [Fact]
    public void ATileThatDidNotFit_FitsOnceALayerIsFreed()
    {
        var slots = Slots(1);
        slots.TryAssign(1, out var layer);
        slots.TryAssign(2, out _);

        slots.Release(1);

        Assert.True(slots.TryAssign(2, out var now));
        Assert.Equal(layer, now);
    }

    [Theory]
    [InlineData(0, 4)]
    [InlineData(4, 0)]
    public void ANonPositiveSize_IsRejected(int chunkCount, int layersMax)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RoadTileSlots(chunkCount, layersMax, _diagnostics.Add));
    }

    [Fact]
    public void TheErrorOfAViewBuiltWithoutRoads_IsAnInvalidOperationThatSaysSo()
    {
        var error = RoadTileSlots.NotBuiltError();

        Assert.IsType<InvalidOperationException>(error);
        Assert.Contains("without roads", error.Message, StringComparison.Ordinal);
    }
}
