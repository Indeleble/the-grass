using System;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Tests.Publicacion;
using TheGrass.Simulation.Tests.Water;
using TheGrass.Simulation.Vegetation;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Vegetation;

/// <summary>
/// What phase 7 costs on a map of 4 km the day the grass of every chunk changes (vegetacion 030, publicacion 020).
/// </summary>
[Collection(ThreadPoolAlone.Name)]
public sealed class HerbaceousPublisherCostTests(ITestOutputHelper output)
{
    // ADR-0010, note of 2026-12-02: the publication of a day close has its own budget.
    private const double BudgetMs = 10;

    // ADR-0010, "Rendimiento": the eight buffers together, once the view has given them back.
    private const long BudgetBytes = 4_000_000;

    private const int Buffers = 8;
    private const int Rounds = 11;
    private const int WarmUpPasses = 4;
    private static readonly TimeSpan PromotionPause = TimeSpan.FromMilliseconds(250);

    private static readonly GridShape Shape = new(2048, 2048, 16);

    private readonly HerbaceousLayer _grass = new(Shape);
    private readonly PublisherRegistry _registry = new();
    private long _step;
    private bool _isGrown;

    [Trait("Category", "Slow")]
    [Fact]
    public void ADayThatChangesTheWholeMap_IsPublishedInItsTime()
    {
        Assert.SkipUnless(
            typeof(HerbaceousLayer).Assembly.GetCustomAttribute<DebuggableAttribute>()?.IsJITOptimizerDisabled != true,
            "The budget is of a Release build.");
        Register();

        // The runtime promotes hot methods only after a pause without new compilations.
        var first = TimeOfAClose();
        for (var pass = 0; pass < WarmUpPasses; pass++)
        {
            TimeOfAClose();
            TimeOfAClose();
            Thread.Sleep(PromotionPause);
        }

        var times = Enumerable.Range(0, Rounds).Select(_ => TimeOfAClose()).Order().ToArray();

        output.WriteLine(
            $"median_ms={times[Rounds / 2]:F2} min_ms={times[0]:F2} max_ms={times[^1]:F2} first_ms={first:F2}");
        Assert.InRange(times[Rounds / 2], 0, BudgetMs);
    }

    [Trait("Category", "Slow")]
    [Fact]
    public void AfterSuchADayInEveryBuffer_TheirMemoryIsGivenBack()
    {
        Register();
        var before = GC.GetTotalMemory(forceFullCollection: true);

        // The view keeps the last two, so the buffers take turns; each is given such a day more than once.
        StepPublication? older = null;
        StepPublication? newer = null;
        for (var day = 0; day < 3 * Buffers; day++)
        {
            ChangeEveryChunk();
            Close();
            if (older is not null)
            {
                _registry.View.Release(older);
            }

            older = newer;
            newer = PublicationFakes.Take(_registry.View);
            Assert.Equal(2 * Shape.ChunkCount, newer.Chunks.Headers.Length);
        }

        _registry.View.Release(older!);
        _registry.View.Release(newer!);
        var kept = GC.GetTotalMemory(forceFullCollection: true) - before;

        output.WriteLine($"kept_bytes={kept}");
        Assert.InRange(kept, long.MinValue, BudgetBytes);
        GC.KeepAlive(_registry);
    }

    private void Register() => _registry.Register(new HerbaceousPublisher(
        _grass, new TerrainChangeSet(), new PooledPartitionRunner(Environment.ProcessorCount)));

    private double TimeOfAClose()
    {
        ChangeEveryChunk();
        var start = Stopwatch.GetTimestamp();
        Close();
        var elapsed = Stopwatch.GetElapsedTime(start).TotalMilliseconds;

        var publication = PublicationFakes.Take(_registry.View);
        Assert.Equal(2 * Shape.ChunkCount, publication.Chunks.Headers.Length);
        _registry.View.Release(publication);

        return elapsed;
    }

    private void Close()
    {
        _step++;
        _registry.Publish(PublicationFakes.ContextOf(_step) with { ClosesDay = true });
    }

    // Every cell of the map goes from bare to half covered, or back.
    private void ChangeEveryChunk()
    {
        _isGrown = !_isGrown;
        for (var cell = 0; cell < Shape.CellCount; cell++)
        {
            if (_isGrown)
            {
                _grass.Grow(new CellIndex(cell), HerbaceousLayer.FullCover / 2);
            }
            else
            {
                _grass.Clear(new CellIndex(cell));
            }
        }
    }
}
