using System;
using System.Collections.Generic;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Publication;
using Xunit;
using static TheGrass.Presentation.Tests.View.ViewFakes;

namespace TheGrass.Presentation.Tests.View;

// The replica tells who is listening which chunks it took, so that the render can upload them.
public class ViewMirrorChunkEventTests
{
    private static readonly LayerId Heights = new(1);

    private readonly FakeGrid<int> _grid = new(Heights, 4);
    private readonly ViewMirror _mirror = new(new MirrorLayer<int>(Heights, 4));
    private readonly List<(LayerId Layer, int Chunk)> _applied = [];

    public ViewMirrorChunkEventTests() => _mirror.ChunkApplied += (layer, chunk) => _applied.Add((layer, chunk));

    [Fact]
    public void Apply_APublicationWithTwoChunks_RaisesTheEventForEachOfThem()
    {
        _grid.Edit(1, chunk: 3, cell: 0, value: 7);
        _grid.Edit(1, chunk: 1, cell: 0, value: 7);
        var registry = Registry(_grid.Publish);
        registry.Publish(ContextOf(1));

        _mirror.Apply(Take(registry.View));

        Assert.Equal([(Heights, 1), (Heights, 3)], _applied);
    }

    [Fact]
    public void Apply_APublicationWithoutChunks_RaisesNothing()
    {
        var registry = Registry(_grid.Publish);
        registry.Publish(ContextOf(1));

        _mirror.Apply(Take(registry.View));

        Assert.Empty(_applied);
    }

    [Fact]
    public void Apply_WithNobodyListening_DoesNotThrow()
    {
        var mirror = new ViewMirror(new MirrorLayer<int>(Heights, 4));
        _grid.Edit(1, chunk: 0, cell: 0, value: 7);
        var registry = Registry(_grid.Publish);
        registry.Publish(ContextOf(1));

        mirror.Apply(Take(registry.View));

        Assert.Equal(1, mirror.ChunkVersion(Heights, 0));
    }
}
