using System;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

// Story suavizado-del-terreno 002: the publication keeps the excavation shapes, also of the orders that have ended.
public sealed class ExcavationPublicationTests
{
    private readonly ResourceState _resources = new(SurplusDoubles.Catalogue);
    private readonly StorageSites _sites;
    private readonly WorkOrders _orders = New();
    private readonly Stockpiles _stockpiles;
    private readonly PublisherRegistry _registry = new();
    private long _step;

    public ExcavationPublicationTests()
    {
        _sites = new StorageSites(_resources);
        _stockpiles = SurplusDoubles.Empty(_resources);
        _registry.Register(new EarthworksPublisher(_orders, _stockpiles, () => []));
    }

    [Fact]
    public void Publish_SharesTheShapesByAscendingOrder()
    {
        Dig(1, Shape(1), Shape(2));
        Dig(2);
        Dig(3, Shape(3));

        Assert.Equal([Shape(1), Shape(2), Shape(3)], Publish().Excavations.Select(Plain), Same);
    }

    [Fact]
    public void Publish_AFinishedOrder_KeepsItsShapes()
    {
        var order = Dig(1, Shape(1));
        var first = Publish();
        Start(order);
        Finish(_orders.Segments.Of(order)[0]);
        Assert.True(_orders.TryMove(order, WorkOrderState.Finished));

        var published = Publish();

        Assert.DoesNotContain(published.Orders, one => one.Id == order.Value);
        Assert.Equal([Shape(1)], published.Excavations, Same);
        Assert.Equal([Shape(1)], first.Excavations, Same);
    }

    [Fact]
    public void Publish_AnOrderCancelledBeforeDigging_GivesNoShape()
    {
        var order = Dig(1, Shape(1));
        var first = Publish();

        Assert.True(_orders.TryMove(order, WorkOrderState.Cancelled));

        Assert.Empty(Publish().Excavations);
        Assert.Equal([Shape(1)], first.Excavations, Same);
    }

    // Started, with a segment being dug but none done: the ground has not changed.
    [Fact]
    public void Publish_AnOrderCancelledWithNoSegmentDone_GivesNoShape()
    {
        var order = Dig(1, Shape(1));
        var segment = _orders.Segments.Of(order)[0];
        Start(order);
        Assert.True(_orders.TryMove(segment, SegmentState.InProgress));
        Assert.True(_orders.TryMove(segment, SegmentState.Cancelled));
        Assert.True(_orders.TryMove(order, WorkOrderState.Closing));
        Assert.True(_orders.TryMove(order, WorkOrderState.Cancelled));

        Assert.Empty(Publish().Excavations);
    }

    [Fact]
    public void Publish_AnOrderCancelledAfterDiggingASegment_KeepsItsShapes()
    {
        var order = _orders.Create([Cut(1), Cut(2)], shapes: [Shape(1)]);
        var (done, left) = (_orders.Segments.Of(order)[0], _orders.Segments.Of(order)[1]);
        Start(order);
        Finish(done);
        Assert.True(_orders.TryMove(left, SegmentState.Cancelled));
        Assert.True(_orders.TryMove(order, WorkOrderState.Closing));
        Assert.True(_orders.TryMove(order, WorkOrderState.Cancelled));

        Assert.Equal([Shape(1)], Publish().Excavations, Same);
    }

    [Fact]
    public void Publish_AfterLoading_GivesTheShapesOfTheSave()
    {
        var order = Dig(1, Shape(1));
        Start(order);
        Finish(_orders.Segments.Of(order)[0]);
        Assert.True(_orders.TryMove(order, WorkOrderState.Finished));
        var writer = new CanonicalWriter();
        _orders.ExportState(writer);
        var loaded = New();
        loaded.ImportState(new CanonicalReader(writer.WrittenBytes.ToArray()), loaded.StateVersion, new NoContent());
        var registry = new PublisherRegistry();
        registry.Register(new EarthworksPublisher(loaded, _stockpiles, () => []));

        Assert.Equal([Shape(1)], Publish(registry).Excavations, Same);
    }

    [Fact]
    public void Publish_WithoutChanges_NeitherCopiesNorAllocatesTheShapes()
    {
        Dig(1, Shape(1));
        var first = Publish();

        var second = Publish();
        var before = GC.GetAllocatedBytesForCurrentThread();
        var isStillTrue = _orders.StillPublishesExcavations(first.Excavations);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Same(first, second);
        Assert.True(isStillTrue);
        Assert.Equal(0, allocated);
    }

    // The shapes only grow, so another change of the earthworks must not copy them again.
    [Fact]
    public void Publish_AfterAChangeOfSomethingElse_SharesTheSameShapes()
    {
        Dig(1, Shape(1));
        var first = Publish();

        _stockpiles.MarkPrepared(_stockpiles.Add([new CellIndex(100)], _sites.Create()));
        var second = Publish();

        Assert.NotSame(first, second);
        Assert.False(first.Excavations.IsEmpty);
        Assert.True(first.Excavations == second.Excavations);
    }

    private static readonly ExcavationShape[] Shapes =
        [.. Enumerable.Range(0, 4).Select(at => new ExcavationShape(
            [new Mm2(at * 1_000, 0), new Mm2(at * 1_000, 8_000)], 2_000 + at, new Elevation(at)))];

    // The same instances every time: a shape is the same if it keeps its arrays.
    private static ExcavationShape Shape(int number) => Shapes[number];

    private static ExcavationShape Plain(ExcavationShape shape) => shape;

    private static bool Same(ExcavationShape one, ExcavationShape other) =>
        one.WidthMm == other.WidthMm && one.Bottom == other.Bottom && one.Axis.SequenceEqual(other.Axis);

    private static WorkOrders New() => new(new WorkOrderSaveContent(SurplusDoubles.Catalogue, ["silt"], ["stone"]));

    private static SegmentDefinition Cut(int cell) =>
        new(SegmentTask.Cut, new Duration(1), [new TargetCell(new CellIndex(cell), new Elevation(1))]);

    private WorkOrderId Dig(int cell, params ExcavationShape[] shapes) =>
        _orders.Create([Cut(cell)], shapes: [.. shapes]);

    private void Start(WorkOrderId order) => Assert.True(_orders.TryMove(order, WorkOrderState.Started));

    private void Finish(SegmentId segment)
    {
        Assert.True(_orders.TryMove(segment, SegmentState.InProgress));
        Assert.True(_orders.TryMove(segment, SegmentState.Finished));
    }

    private PublishedEarthworks Publish() => Publish(_registry);

    private PublishedEarthworks Publish(PublisherRegistry registry)
    {
        var context = default(StepContext) with { Step = ++_step };
        registry.Publish(in context);
        Assert.True(registry.View.TryTakeNext(out var publication));
        var published = Assert.Single(publication.Shared<PublishedEarthworks>().ToArray());
        registry.View.Release(publication);
        return published;
    }

    private sealed class NoContent : ILoadContext
    {
        public SaveHeader Header => throw new NotSupportedException("This test gives no header.");

        public int[] ResolveContentIds(string table, System.Collections.Generic.IReadOnlyList<string> savedTextIds) =>
            savedTextIds.Count == 0 ? [] : throw new NotSupportedException("These orders name no content.");
    }
}
