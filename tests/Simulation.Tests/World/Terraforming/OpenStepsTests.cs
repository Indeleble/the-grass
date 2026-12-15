using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

/// <summary>The open step as state of the work orders (terraforming, rule 12; stories 016b-1).</summary>
public sealed class OpenStepsTests
{
    private const int Cells = 10;

    // CA-56: an open step that a cancellation left gives its edge and its cause.
    [Fact]
    public void Query_OnAnyCellOfTheStep_GivesItsEdgeAndItsCause()
    {
        var (orders, order) = ClosingOrder();
        var step = StepOf(OpenStepCause.NoEarth);
        Assert.True(orders.AddOpenStep(order, step));

        Assert.True(orders.TryGetOpenStepAt(Cell(3), current => current.Cause, out var found));
        Assert.Equal(step.Edge, found.Edge);
        Assert.Equal(OpenStepCause.NoEarth, found.Cause);
        Assert.True(orders.TryGetOpenStepAt(step.Edge.Cell, current => current.Cause, out _));
        Assert.False(orders.TryGetOpenStepAt(Cell(50), current => current.Cause, out _));
    }

    // CA-56: another work that leaves the border without a vertical drop ends the step.
    [Fact]
    public void Clear_EveryCellOfTheStep_EndsIt()
    {
        var (orders, order) = ClosingOrder();
        orders.AddOpenStep(order, StepOf(OpenStepCause.UnderWater));

        orders.ClearOpenSteps(CellsFrom(0, Cells));

        Assert.Empty(orders.OpenStepsOf(order));
        Assert.False(orders.TryGetOpenStepAt(Cell(3), current => current.Cause, out _));
    }

    // CA-76a: ten cells, four covered by another order: the step goes on in the other six.
    [Fact]
    public void Clear_PartOfTheStep_KeepsTheRest()
    {
        var (orders, order) = ClosingOrder();
        orders.AddOpenStep(order, StepOf(OpenStepCause.UnderWater));

        orders.ClearOpenSteps(CellsFrom(0, 4));

        var rest = Assert.Single(orders.OpenStepsOf(order));
        Assert.Equal(Enumerable.Range(4, 6).Select(Cell), rest.Cells);
        Assert.Equal(OpenStepCause.UnderWater, rest.Cause);
    }

    // CA-76b: the cause given is the current one; the state does not change.
    [Fact]
    public void Query_GivesTheCurrentCause_WithoutChangingTheState()
    {
        var (orders, order) = ClosingOrder();
        orders.AddOpenStep(order, StepOf(OpenStepCause.UnderWater));
        var before = HashOf(orders);

        orders.TryGetOpenStepAt(Cell(3), _ => OpenStepCause.NoEarth, out var found);

        Assert.Equal(OpenStepCause.NoEarth, found.Cause);
        Assert.Equal(before, HashOf(orders));
        Assert.Equal(OpenStepCause.UnderWater, Assert.Single(orders.OpenStepsOf(order)).Cause);
    }

    [Fact]
    public void OpenStep_IsPartOfTheHashOfTheOrders()
    {
        var (without, _) = ClosingOrder();
        var (with, order) = ClosingOrder();
        with.AddOpenStep(order, StepOf(OpenStepCause.Treads));
        var (otherCause, other) = ClosingOrder();
        otherCause.AddOpenStep(other, StepOf(OpenStepCause.NoEarth));

        Assert.NotEqual(HashOf(without), HashOf(with));
        Assert.NotEqual(HashOf(with), HashOf(otherCause));
    }

    [Fact]
    public void AddOpenStep_ToAnOrderThatIsNotClosing_IsRefused()
    {
        var orders = new WorkOrders();
        var order = orders.Create([Cut()]);

        Assert.False(orders.AddOpenStep(order, StepOf(OpenStepCause.NoEarth)));
        Assert.Empty(orders.OpenStepsOf(order));
    }

    private static (WorkOrders Orders, WorkOrderId Order) ClosingOrder()
    {
        var orders = new WorkOrders();
        var order = orders.Create([Cut()]);
        Assert.True(orders.TryMove(order, WorkOrderState.Started));
        Assert.True(orders.TryMove(order, WorkOrderState.Closing));
        return (orders, order);
    }

    private static SegmentDefinition Cut() => new(
        SegmentTask.Cut, new Duration(1_000), [new TargetCell(Cell(0), new Elevation(0))]);

    private static OpenStep StepOf(OpenStepCause cause) => new(
        new ClosingEdgeId(Cell(20), SegmentKind.Cut), cause, [.. Enumerable.Range(0, Cells).Select(Cell)]);

    private static CellIndex Cell(int at) => new(at);

    private static HashSet<CellIndex> CellsFrom(int first, int count) =>
        [.. Enumerable.Range(first, count).Select(Cell)];

    private static ulong HashOf(WorkOrders orders)
    {
        var writer = new CanonicalWriter();
        orders.WriteState(writer);
        return writer.ComputeHash();
    }
}
