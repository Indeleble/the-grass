using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

// Story herramientas-de-trazado 089a: filling an area, a polygon with one absolute target level.
public sealed partial class TerraformingPlanEvaluatorTests
{
    // CA-57 (filling)
    [Fact]
    public void CommandOf_AnAreaAt99And100And101FilledTo100_ChangesOnlyTheOneAt99()
    {
        var world = new World((x, _) => x switch
        {
            10 => 99 * Metre,
            12 => 101 * Metre,
            _ => Ground,
        });

        var command = world.CommandOf(Fill(Area(Ground, 10, 18, 13, 22)));

        Assert.Equal(CellsOf(10, 18, 11, 22), command.Area.Select(target => target.Cell));
        Assert.All(command.Area, target => Assert.Equal(Ground, target.Target.Units));
    }

    // CA-18 (filling): 10 x 10 m on flat ground at 90 m.
    [Theory]
    [InlineData(85 * Metre)]
    [InlineData(90 * Metre)]
    public void Evaluate_AFillAtOrUnderTheGround_ChangesNothing(int target)
    {
        var world = new World((_, _) => 90 * Metre);

        var evaluation = world.Evaluate(Fill(Area(target, 10, 18, 15, 23)));

        var part = Assert.Single(evaluation.Parts);
        Assert.Equal(PlanPartClass.NotBuildable, part.Class);
        Assert.Equal(TerraformingPlanEvaluator.PlanChangesNothing, Assert.Single(part.Reasons).Code);
        Assert.Empty(evaluation.Costs);
    }

    // CA-18 (filling): a centimetre over the ground, 25 cells of 4 m².
    [Fact]
    public void Evaluate_AFillACentimetreOverTheGround_CostsTheWorkAndTheEarthItNeeds()
    {
        var world = new World((_, _) => 90 * Metre);
        var plan = Fill(Area((90 * Metre) + (Metre / 100), 10, 18, 15, 23));

        var evaluation = world.Evaluate(plan);

        var part = Assert.Single(evaluation.Parts);
        Assert.Equal(PlanPartClass.Buildable, part.Class);
        Assert.Empty(part.Reasons);
        Assert.Equal(
            [TerraformingPlanEvaluator.FillCost, TerraformingPlanEvaluator.WorkCost],
            evaluation.Costs.Select(cost => cost.ItemId));
        Assert.True(CostOf(evaluation, TerraformingPlanEvaluator.WorkCost) > 0);
        Assert.Equal(1_000_000, CostOf(evaluation, TerraformingPlanEvaluator.FillCost));
    }

    [Fact]
    public void Evaluate_ATrench_HasNoEarthToBring()
    {
        var world = new World((_, _) => Ground);

        var evaluation = world.Evaluate(Trench(Centre(10, Row), Centre(30, Row), depth: Metre));

        Assert.NotEmpty(evaluation.Costs);
        Assert.DoesNotContain(evaluation.Costs, cost => cost.ItemId == TerraformingPlanEvaluator.FillCost);
    }

    public static TheoryData<string> AreasThatChangeNothing => [.. NothingAreas.Keys];

    private static readonly Dictionary<string, TerraformingPlan> NothingAreas = new()
    {
        ["no polygons"] = new(TerraformingAction.Fill, TerraformingForm.Area, []),
        ["default polygons"] = new(TerraformingAction.Fill, TerraformingForm.Area, default),
        ["no vertices"] = Fill(new TerraformingStroke(default, 0, 2 * Ground)),
        ["two vertices"] = Fill(new TerraformingStroke([Centre(10, 10), Centre(20, 20)], 0, 2 * Ground)),
        ["no cell centre inside"] = Fill(new TerraformingStroke([new(0, 0), new(100, 0), new(0, 100)], 0, 2 * Ground)),
        ["off the map"] = Fill(Area(2 * Ground, -10, -10, -5, -5)),
    };

    // Invariant I1: never an exception.
    [Theory]
    [MemberData(nameof(AreasThatChangeNothing))]
    public void Evaluate_ADegenerateArea_GivesOneNotBuildablePartThatSaysSo(string plan)
    {
        var world = new World((_, _) => Ground);

        var evaluation = world.Evaluate(NothingAreas[plan]);

        var part = Assert.Single(evaluation.Parts);
        Assert.Equal(PlanPartClass.NotBuildable, part.Class);
        Assert.Equal(TerraformingPlanEvaluator.PlanChangesNothing, Assert.Single(part.Reasons).Code);
        Assert.NotNull(ConfirmWorkOrderCommand.CheckShape(world.CommandOf(NothingAreas[plan])));
    }

    // ADR-0016 D8: the command confirms what was evaluated.
    [Fact]
    public void CommandOf_AFillConfirmed_GivesAnOrderWithTheFingerprintFootprintAndWorkOfTheEvaluation()
    {
        var world = new World((x, _) => Ground + (x * (Metre / 20)));
        var plan = Fill(Area(Ground + Metre, 10, 18, 20, 23));
        var evaluation = world.Evaluate(plan);
        var command = world.CommandOf(plan);
        var footprint = world.FootprintOf(command);
        Assert.Equal(PlanPartClass.Buildable, Assert.Single(evaluation.Parts).Class);
        Assert.True(command.Fingerprint.IsValid);

        var order = world.Confirm(command);

        Assert.Equal(footprint, world.FootprintOfOrder(order));
        Assert.Equal(CostOf(evaluation, TerraformingPlanEvaluator.WorkCost), world.Orders.WorkOf(order).Milliseconds);
    }

    // CA-77b
    [Fact]
    public void Evaluate_AFillAcrossADryWadi_IsBuildableWithoutAnyNote()
    {
        static bool InTheWadi(int x) => x is >= 18 and <= 20;
        var world = new World((x, _) => InTheWadi(x) ? Ground - (Metre / 2) : Ground, water: new Depths(_ => 0));

        var evaluation = world.Evaluate(Fill(Area(Ground, 10, 18, 30, 23)));

        var part = Assert.Single(evaluation.Parts);
        Assert.Equal(PlanPartClass.Buildable, part.Class);
        Assert.Empty(part.Reasons);
        Assert.Empty(evaluation.Notes);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CommandOf_SeveralAreas_GivesAPartEachAndTheSharedCellsOnceAtTheHighestLevel(bool highFirst)
    {
        var world = new World((_, _) => Ground);
        var low = Area(Ground + (Metre / 2), 10, 18, 16, 23);
        var high = Area(Ground + Metre, 14, 18, 20, 23);
        var under = Area(Ground - Metre, 40, 40, 45, 45);
        var plan = highFirst ? Fill(high, under, low) : Fill(low, under, high);

        var (evaluation, command) = (world.Evaluate(plan), world.CommandOf(plan));

        Assert.Equal(
            [PlanPartClass.Buildable, PlanPartClass.NotBuildable, PlanPartClass.Buildable],
            evaluation.Parts.Select(part => part.Class));
        Assert.Equal(TerraformingPlanEvaluator.PlanChangesNothing, Assert.Single(evaluation.Parts[1].Reasons).Code);
        Assert.Equal(CellsOf(10, 18, 20, 23), command.Area.Select(target => target.Cell));
        Assert.All(command.Area, target => Assert.Equal(
            Ground + (X(target.Cell) >= 14 ? Metre : Metre / 2), target.Target.Units));
    }

    // The width of the tool is of lines only.
    [Theory]
    [InlineData(-2_000)]
    [InlineData(8_000)]
    public void CommandOf_AFill_DoesNotReadTheWidth(int widthMm)
    {
        var world = new World((_, _) => Ground);
        var area = Area(Ground + Metre, 10, 18, 15, 23);

        var command = world.CommandOf(Fill(area with { WidthMm = widthMm }));

        Assert.Equal(world.CommandOf(Fill(area)).Area.AsEnumerable(), command.Area);
        Assert.NotEmpty(command.Area);
    }

    [Fact]
    public void Evaluate_TheSameFillTwice_GivesTheSameCellsInAscendingOrderAndTheSameCosts()
    {
        var world = new World((x, z) => Ground - ((x + z) % 3 * (Metre / 10)));
        var plan = Fill(Area(Ground, 10, 18, 20, 23), Area(Ground, 8, 8, 12, 12));

        var (first, second) = (world.Evaluate(plan), world.Evaluate(plan));
        var area = world.CommandOf(plan).Area;

        Assert.NotEmpty(area);
        Assert.Equal(area.Select(target => target.Cell.Value).Order(), area.Select(target => target.Cell.Value));
        Assert.Equal(area.AsEnumerable(), world.CommandOf(plan).Area);
        Assert.Equal(first.Costs, second.Costs);
        Assert.Equal(first.Fingerprint(), second.Fingerprint());
    }

    // The least spacing a drawn point may have (story 091): 0.1 m.
    [Fact]
    public void CommandOf_AnAreaWithItsVerticesATenthOfAMetreApart_GivesItsCells()
    {
        const int spacingMm = 100;
        const int from = 10 * CellMm;
        const int to = 13 * CellMm;
        var steps = Enumerable.Range(0, (to - from) / spacingMm).Select(step => step * spacingMm).ToArray();
        ImmutableArray<Mm2> outline =
        [
            .. steps.Select(at => new Mm2(from + at, from)),
            .. steps.Select(at => new Mm2(to, from + at)),
            .. steps.Select(at => new Mm2(to - at, to)),
            .. steps.Select(at => new Mm2(from, to - at)),
        ];
        var world = new World((_, _) => Ground);

        var command = world.CommandOf(Fill(new TerraformingStroke(outline, 0, Ground + Metre)));

        Assert.Equal(CellsOf(10, 10, 13, 13), command.Area.Select(target => target.Cell));
    }

    [Theory]
    [InlineData(TerraformingAction.Excavate, TerraformingForm.Area)]
    [InlineData(TerraformingAction.Fill, TerraformingForm.Line)]
    [InlineData(TerraformingAction.FreeWall, TerraformingForm.Line)]
    public void Evaluate_AnActionOrFormWithoutItsStory_IsNotSupported(TerraformingAction action, TerraformingForm form)
    {
        var world = new World((_, _) => Ground);
        var plan = new TerraformingPlan(action, form, [Area(Ground + Metre, 10, 18, 15, 23)]);

        Assert.Throws<NotSupportedException>(() => world.Evaluate(plan));
    }

    private static TerraformingPlan Fill(params TerraformingStroke[] areas) =>
        new(TerraformingAction.Fill, TerraformingForm.Area, [.. areas]);

    // The rectangle of the cells from the first column and row, included, to the end ones, excluded.
    private static TerraformingStroke Area(int target, int fromX, int fromZ, int endX, int endZ) =>
        new(
            [
                new(fromX * CellMm, fromZ * CellMm),
                new(endX * CellMm, fromZ * CellMm),
                new(endX * CellMm, endZ * CellMm),
                new(fromX * CellMm, endZ * CellMm),
            ],
            0,
            target);

    // In ascending order of cell, as a command takes them.
    private static IEnumerable<CellIndex> CellsOf(int fromX, int fromZ, int endX, int endZ) =>
        from z in Enumerable.Range(fromZ, endZ - fromZ)
        from x in Enumerable.Range(fromX, endX - fromX)
        select Cell(x, z);
}
