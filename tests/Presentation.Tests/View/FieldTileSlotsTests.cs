using System;
using System.Collections.Generic;
using TheGrass.Presentation.View;
using Xunit;

namespace TheGrass.Presentation.Tests.View;

/// <summary>The layers of the texture array of a drawn field, handed out without the engine (story 023b-1, CA-H023b1-2 and -4).</summary>
public class FieldTileSlotsTests
{
    private const int Chunks = 16;

    private readonly List<string> _diagnostics = [];

    private FieldTileSlots Slots(int layersMax) => new(Chunks, layersMax, "road", _diagnostics.Add);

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
        Assert.Equal(FieldTileSlots.NoLayer, Slots(4).LayerOf(3));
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

        Assert.Equal(FieldTileSlots.NoLayer, slots.LayerOf(7));
        Assert.Equal(freed, reused);
    }

    [Fact]
    public void ReleasingAChunkWithoutALayer_FreesNothing()
    {
        Assert.Equal(FieldTileSlots.NoLayer, Slots(4).Release(5));
    }

    [Fact]
    public void WithEveryLayerTaken_ATileThatDoesNotFitGetsNone_AndTheResidentOnesStay()
    {
        var slots = Slots(2);
        slots.TryAssign(1, out var one);
        slots.TryAssign(2, out var two);

        Assert.False(slots.TryAssign(3, out var none));

        Assert.Equal(FieldTileSlots.NoLayer, none);
        Assert.Equal(FieldTileSlots.NoLayer, slots.LayerOf(3));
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
        Assert.StartsWith("road field: 2 tiles", line, StringComparison.Ordinal);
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
        Assert.Throws<ArgumentOutOfRangeException>(() => new FieldTileSlots(chunkCount, layersMax, "road", _diagnostics.Add));
    }

    [Fact]
    public void TheErrorOfAViewBuiltWithoutRoads_IsAnInvalidOperationThatSaysSo()
    {
        var error = FieldTileSlots.NotBuiltError(viewBuilt: true, "Roads");

        Assert.IsType<InvalidOperationException>(error);
        Assert.Contains("without TerrainBuildSource.Roads", error.Message, StringComparison.Ordinal);
    }

    // Review r649, finding 3: the same error as UploadChunk before Build.
    [Fact]
    public void TheErrorOfAViewNeverBuilt_SaysItHasNotBeenBuilt()
    {
        var error = FieldTileSlots.NotBuiltError(viewBuilt: false, "Roads");

        Assert.IsType<InvalidOperationException>(error);
        Assert.Contains("has not been built", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("without TerrainBuildSource.Roads", error.Message, StringComparison.Ordinal);
    }

    // Review r649, finding 4.
    [Theory]
    [InlineData(-1)]
    [InlineData(Chunks)]
    public void AChunkOutsideTheView_IsRejectedAsOutOfRange(int chunkIndex)
    {
        var slots = Slots(4);

        Assert.Throws<ArgumentOutOfRangeException>(() => slots.LayerOf(chunkIndex));
        Assert.Throws<ArgumentOutOfRangeException>(() => slots.TryAssign(chunkIndex, out _));
        Assert.Throws<ArgumentOutOfRangeException>(() => slots.Release(chunkIndex));
    }

    // Review r649, finding 2: the view and the field must cut the map into the same chunks.
    [Fact]
    public void ForAView_TheChunksAreThoseOfTheView()
    {
        var slots = FieldTileSlots.ForView(new TerrainHeightLayout(64, 32, 16, 1f), 16000, 4, "road", _diagnostics.Add);

        Assert.Equal(FieldTileSlots.NoLayer, slots.LayerOf(7));
        Assert.Throws<ArgumentOutOfRangeException>(() => slots.LayerOf(8));
    }

    [Fact]
    public void ForAView_AFieldWithAnotherChunkSide_IsRejected()
    {
        var error = Assert.Throws<ArgumentException>(() =>
            FieldTileSlots.ForView(new TerrainHeightLayout(64, 32, 16, 1f), 32000, 4, "road", _diagnostics.Add));

        Assert.Contains("16000", error.Message, StringComparison.Ordinal);
        Assert.Contains("32000", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(60, 32)]
    [InlineData(64, 40)]
    public void ForAView_AMapThatIsNotWholeChunks_IsRejected(int widthCells, int heightCells)
    {
        Assert.Throws<ArgumentException>(() =>
            FieldTileSlots.ForView(new TerrainHeightLayout(widthCells, heightCells, 16, 1f), 16000, 4, "road", _diagnostics.Add));
    }
}
