using System;
using System.Collections.Generic;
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

        Assert.Equal([Shape(1), Shape(2), Shape(3)], ShapesIn(Publish()), Same);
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
        Assert.Equal([Shape(1)], ShapesIn(published), Same);
        Assert.Equal([Shape(1)], ShapesIn(first), Same);
    }

    [Fact]
    public void Publish_AnOrderCancelledBeforeDigging_GivesNoShape()
    {
        var order = Dig(1, Shape(1));
        var first = Publish();

        Assert.True(_orders.TryMove(order, WorkOrderState.Cancelled));

        Assert.Empty(Publish().Excavations);
        Assert.Equal([Shape(1)], ShapesIn(first), Same);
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

        Assert.Equal([Shape(1)], ShapesIn(Publish()), Same);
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

        Assert.Equal([Shape(1)], ShapesIn(Publish(registry)), Same);
    }

    [Fact]
    public void Publish_WithoutChanges_NeitherCopiesNorAllocatesTheShapes()
    {
        var order = Dig(1, Shape(1));
        Start(order);
        Finish(_orders.Segments.Of(order)[0]);
        var first = Publish();

        var second = Publish();
        var before = GC.GetAllocatedBytesForCurrentThread();
        var isStillTrue = _orders.StillPublishesExcavations(first.Excavations);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Same(first, second);
        Assert.True(isStillTrue);
        Assert.Equal(0, allocated);
    }

    // Another change of the earthworks must not copy what has been dug again.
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

    // A cut must not cost as much as everything dug since the game began.
    [Fact]
    public void Publish_AfterAnotherOrderDigs_SharesTheCellsOfTheOrderThatDidNot()
    {
        DigOut([1], Shape(1));
        var first = Publish();

        DigOut([2], Shape(2));
        var second = Publish();

        Assert.True(first.Excavations[0].Cells == second.Excavations[0].Cells);
    }

    [Fact]
    public void Publish_GivesWithTheShapesTheCellsTheirOrderHasDug()
    {
        var order = _orders.Create([Cut(2), Cut(1), Fill(3)], shapes: [Shape(1)]);
        Start(order);
        var before = Publish();

        Finish(_orders.Segments.Of(order)[0]);
        Finish(_orders.Segments.Of(order)[2]);
        var half = Publish();
        Finish(_orders.Segments.Of(order)[1]);

        Assert.Empty(Assert.Single(before.Excavations).Cells);
        Assert.Equal([new CellIndex(2)], Assert.Single(half.Excavations).Cells);
        Assert.Equal([new CellIndex(1), new CellIndex(2)], Assert.Single(Publish().Excavations).Cells);
    }

    // Story 011: the view needs to know where the ground has been filled back.
    [Fact]
    public void Publish_GivesTheCellsTheirOrderHasFilled()
    {
        DigOut([1, 2], Shape(1));
        var order = _orders.Create([Fill(2), Fill(1)]);
        Start(order);
        var before = Publish();

        Finish(_orders.Segments.Of(order)[0]);
        var half = Publish();
        Finish(_orders.Segments.Of(order)[1]);

        Assert.Single(before.Excavations);
        Assert.Equal(2, half.Excavations.Length);
        Assert.Equal([new CellIndex(2)], half.Excavations[1].Filled);
        var all = Publish().Excavations[1];
        Assert.Equal([new CellIndex(1), new CellIndex(2)], all.Filled);
        Assert.Empty(all.Cells);
    }

    [Fact]
    public void Publish_GivesTheCellsAClosingFillHasFilled()
    {
        var order = _orders.Create([Cut(1), Cut(2)], shapes: [Shape(1)]);
        var (done, left) = (_orders.Segments.Of(order)[0], _orders.Segments.Of(order)[1]);
        Start(order);
        Finish(done);
        Assert.True(_orders.TryMove(left, SegmentState.Cancelled));
        Assert.True(_orders.TryMove(order, WorkOrderState.Closing));
        Finish(_orders.AddClosingSegment(order, Fill(1)));
        Assert.True(_orders.TryMove(order, WorkOrderState.Cancelled));

        var published = Assert.Single(Publish().Excavations);

        Assert.Equal([new CellIndex(1)], published.Cells);
        Assert.Equal([new CellIndex(1)], published.Filled);
    }

    // Dug, filled in and dug again along the same line and to the same bottom: the first shape must not come back.
    [Fact]
    public void Publish_ACellDugAgain_LeavesOnlyTheLaterShapeValid()
    {
        DigOut([1, 2], Shape(1));
        DigOut([1], Shape(2));

        var published = Publish();

        Assert.Equal([Shape(2)], ValidAt(published, 1), Same);
        Assert.Equal([Shape(1), Shape(2)], ValidAt(published, 2), Same);
    }

    [Fact]
    public void Publish_ACancelledOrderFinishedByAnother_LeavesOnlyTheLaterShapeValidWhereItDug()
    {
        var first = _orders.Create([Cut(1), Cut(2)], shapes: [Shape(1)]);
        var (done, left) = (_orders.Segments.Of(first)[0], _orders.Segments.Of(first)[1]);
        Start(first);
        Finish(done);
        Assert.True(_orders.TryMove(left, SegmentState.Cancelled));
        Assert.True(_orders.TryMove(first, WorkOrderState.Closing));
        Assert.True(_orders.TryMove(first, WorkOrderState.Cancelled));
        DigOut([2], Shape(2));

        var published = Publish();

        Assert.Equal([Shape(1), Shape(2)], ValidAt(published, 1), Same);
        Assert.Equal([Shape(2)], ValidAt(published, 2), Same);
    }

    // The second finds the crossing already at the bottom, so it does not dig it: both shapes hold there.
    [Fact]
    public void Publish_ACrossing_KeepsBothShapesValidInTheSharedCell()
    {
        DigOut([1, 2], Shape(1));
        DigOut([3], Shape(2));

        Assert.Equal([Shape(1), Shape(2)], ValidAt(Publish(), 2), Same);
    }

    [Fact]
    public void Publish_ALaterExcavationWithoutShape_VoidsTheEarlierOnesWhereItDug()
    {
        DigOut([7]);
        DigOut([1, 2], Shape(1));
        DigOut([2]);

        var published = Publish();

        Assert.Equal(2, published.Excavations.Length);
        Assert.Equal([Shape(1)], ValidAt(published, 1), Same);
        Assert.Empty(ValidAt(published, 2));
    }

    // Only the batter of the closing was cut: nothing drawn was dug.
    [Fact]
    public void Publish_AnOrderCancelledWithOnlyAClosingCut_GivesNoShape()
    {
        var order = Dig(1, Shape(1));
        var segment = _orders.Segments.Of(order)[0];
        Start(order);
        Assert.True(_orders.TryMove(segment, SegmentState.Cancelled));
        Assert.True(_orders.TryMove(order, WorkOrderState.Closing));
        Finish(_orders.AddClosingSegment(order, Cut(5)));
        Assert.True(_orders.TryMove(order, WorkOrderState.Cancelled));

        Assert.Empty(Publish().Excavations);
    }

    private static readonly ExcavationShape[] Shapes =
        [.. Enumerable.Range(0, 4).Select(at => new ExcavationShape(
            [new Mm2(at * 1_000, 0), new Mm2(at * 1_000, 8_000)], 2_000 + at, new Elevation(at)))];

    // The same instances every time: a shape is the same if it keeps its arrays.
    private static ExcavationShape Shape(int number) => Shapes[number];

    private static IEnumerable<ExcavationShape> ShapesIn(PublishedEarthworks published) =>
        published.Excavations.SelectMany(excavation => excavation.Shapes);

    // The rule of the view (story 003): where a later order dug a cell, the shapes of the earlier ones are void.
    private static IEnumerable<ExcavationShape> ValidAt(PublishedEarthworks published, int cell)
    {
        var last = published.Excavations.Where(one => one.Cells.Contains(new CellIndex(cell)))
            .Select(one => one.Order)
            .DefaultIfEmpty()
            .Max();
        return published.Excavations.Where(one => one.Order >= last).SelectMany(one => one.Shapes);
    }

    private static bool Same(ExcavationShape one, ExcavationShape other) =>
        one.WidthMm == other.WidthMm && one.Bottom == other.Bottom && one.Axis.SequenceEqual(other.Axis);

    private static WorkOrders New() => new(new WorkOrderSaveContent(SurplusDoubles.Catalogue, ["silt"], ["stone"]));

    private static SegmentDefinition Cut(int cell) =>
        new(SegmentTask.Cut, new Duration(1), [new TargetCell(new CellIndex(cell), new Elevation(1))]);

    private static SegmentDefinition Fill(int cell) =>
        Cut(cell) with { Task = SegmentTask.Fill };

    // Confirmed and finished at once.
    private void DigOut(int[] cells, params ExcavationShape[] shapes)
    {
        var order = _orders.Create([.. cells.Select(Cut)], shapes: [.. shapes]);
        Start(order);
        foreach (var segment in _orders.Segments.Of(order).ToArray())
        {
            Finish(segment);
        }

        Assert.True(_orders.TryMove(order, WorkOrderState.Finished));
    }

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

        public int[] ResolveContentIds(string table, IReadOnlyList<string> savedTextIds) =>
            savedTextIds.Count == 0 ? [] : throw new NotSupportedException("These orders name no content.");
    }
}
