using System.Linq;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Publication;
using Xunit;
using static TheGrass.Presentation.Tests.View.ViewFakes;

namespace TheGrass.Presentation.Tests.View;

// Story 041: the skirt of the map copies the edge cells, so it goes stale when a chunk on the edge of the map changes.
public class SkirtStalenessTests
{
    private const int ChunkSide = 16;
    private const int Columns = 4;
    private const int Rows = 3;

    private static readonly LayerId Relief = new(1);
    private static readonly LayerId Substrate = new(2);
    private static readonly LayerId Other = new(3);

    private readonly SkirtStaleness _staleness =
        new(new TerrainHeightLayout(Columns * ChunkSide, Rows * ChunkSide, ChunkSide, 1f));

    public static TheoryData<int> EdgeChunks() =>
        [.. Enumerable.Range(0, Columns * Rows).Where(chunk => !IsInterior(chunk))];

    [Theory]
    [MemberData(nameof(EdgeChunks))]
    public void Mark_AReliefChunkOnTheEdge_LeavesTheSkirtStale(int chunk)
    {
        _staleness.Mark(Relief, chunk);

        Assert.True(_staleness.TakeStale());
    }

    [Theory]
    [MemberData(nameof(EdgeChunks))]
    public void Mark_ASubstrateChunkOnTheEdge_LeavesTheSkirtStale(int chunk)
    {
        _staleness.Mark(Substrate, chunk);

        Assert.True(_staleness.TakeStale());
    }

    [Theory]
    [InlineData(5)]
    [InlineData(6)]
    public void Mark_AnInteriorChunk_LeavesTheSkirtAsItIs(int chunk)
    {
        _staleness.Mark(Relief, chunk);
        _staleness.Mark(Substrate, chunk);

        Assert.False(_staleness.TakeStale());
    }

    [Fact]
    public void Mark_AnEdgeChunkOfAnotherLayer_LeavesTheSkirtAsItIs()
    {
        _staleness.Mark(Other, 0);

        Assert.False(_staleness.TakeStale());
    }

    [Fact]
    public void TakeStale_WithoutChunks_IsFalse() => Assert.False(_staleness.TakeStale());

    [Fact]
    public void TakeStale_AfterSeveralEdgeChunks_IsTrueOnlyOnce()
    {
        _staleness.Mark(Relief, 0);
        _staleness.Mark(Relief, 4);
        _staleness.Mark(Substrate, 11);

        Assert.True(_staleness.TakeStale());
        Assert.False(_staleness.TakeStale());
    }

    [Fact]
    public void Mark_ListeningToTheReplica_GoesStaleWithAChunkOfTheWestEdge()
    {
        var grid = new FakeGrid<int>(Relief, Columns * Rows);
        var mirror = new ViewMirror(new MirrorLayer<int>(Relief, Columns * Rows));
        mirror.ChunkApplied += _staleness.Mark;
        grid.Edit(1, chunk: Columns, cell: 0, value: 7);
        var registry = Registry(grid.Publish);
        registry.Publish(ContextOf(1));

        mirror.Apply(Take(registry.View));

        Assert.True(_staleness.TakeStale());
    }

    private static bool IsInterior(int chunk)
    {
        var (column, row) = (chunk % Columns, chunk / Columns);
        return column > 0 && column < Columns - 1 && row > 0 && row < Rows - 1;
    }
}
