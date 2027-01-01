using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

public sealed class SegmentPlanTests
{
    private const int Level = 100_000;
    private const int Step = 10_000;

    // Segments of 4 m are 2 x 2 cells.
    private static readonly GridShape Shape = new(16, 16, 16);

    [Fact]
    public void An_area_is_divided_into_segments_of_the_segment_size()
    {
        var plan = Plan(Area(0, 0, 4, 2, -Step));

        Assert.Equal(2, plan.Segments.Count);
        Assert.Equal([Index(0, 0), Index(1, 0), Index(0, 1), Index(1, 1)], Cells(plan.Segments[0]));
        Assert.Equal([Index(2, 0), Index(3, 0), Index(2, 1), Index(3, 1)], Cells(plan.Segments[1]));
    }

    [Fact]
    public void The_segments_lie_on_a_lattice_that_starts_at_the_origin_of_the_map()
    {
        var plan = Plan(Area(1, 1, 2, 2, -Step));

        Assert.Equal(
            [Index(1, 1), Index(2, 1), Index(1, 2), Index(2, 2)],
            plan.Segments.Select(segment => Assert.Single(segment.Cells).Cell));
    }

    [Fact]
    public void The_side_of_a_segment_comes_from_the_parameters()
    {
        var parameters = TerraformingSamples.Parameters with { SegmentSizeM = 8 };

        var plan = SegmentPlan.Of(Shape, parameters, Area(0, 0, 4, 4, -Step));

        Assert.Equal(16, Assert.Single(plan.Segments).Cells.Count);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(1)]
    public void A_segment_size_that_is_not_a_whole_number_of_cells_is_rejected(double sizeM)
    {
        var parameters = TerraformingSamples.Parameters with { SegmentSizeM = sizeM };

        Assert.Throws<ArgumentException>(() => SegmentPlan.Of(Shape, parameters, Area(0, 0, 2, 2, -Step)));
    }

    [Fact]
    public void A_segment_without_changes_is_not_created()
    {
        var plan = Plan([.. Area(0, 0, 2, 2, 0), .. Area(2, 0, 2, 2, -1)]);

        Assert.Equal(Index(2, 0), Assert.Single(plan.Segments).Cells[0].Cell);
    }

    [Fact]
    public void A_cell_that_does_not_change_is_in_no_segment()
    {
        var plan = Plan([.. Area(0, 0, 1, 2, 0), .. Area(1, 0, 1, 2, Step)]);

        Assert.Equal([Index(1, 0), Index(1, 1)], Cells(Assert.Single(plan.Segments)));
    }

    [Fact]
    public void A_segment_with_cut_and_fill_is_split_in_two_with_the_cut_first()
    {
        var plan = Plan([.. Area(0, 0, 1, 2, Step), .. Area(1, 0, 1, 2, -Step)]);

        Assert.Equal([SegmentKind.Cut, SegmentKind.Fill], plan.Segments.Select(segment => segment.Kind));
        Assert.Equal([Index(1, 0), Index(1, 1)], Cells(plan.Segments[0]));
        Assert.Equal([Index(0, 0), Index(0, 1)], Cells(plan.Segments[1]));
    }

    [Fact]
    public void A_segment_keeps_the_levels_of_its_cells()
    {
        var plan = Plan(Area(0, 0, 1, 1, -Step));

        Assert.Equal(
            new PlannedCell(Index(0, 0), new Elevation(Level), new Elevation(Level - Step)),
            Assert.Single(Assert.Single(plan.Segments).Cells));
    }

    [Fact]
    public void The_same_order_gives_the_same_identifiers_and_cells_whatever_the_order_of_its_cells()
    {
        PlannedCell[] cells = [.. Area(5, 3, 4, 5, -Step), .. Area(0, 8, 6, 3, Step)];
        var reversed = cells.Reverse().ToArray();

        var plan = Plan(cells);
        var again = Plan(reversed);

        Assert.Equal(Enumerable.Range(0, plan.Segments.Count), plan.Segments.Select(segment => segment.Id));
        Assert.Equal(Flatten(plan), Flatten(again));
        Assert.All(plan.Segments, segment => Assert.Equal(
            Cells(segment).OrderBy(cell => cell.Value), Cells(segment)));
    }

    [Fact]
    public void Identifiers_follow_the_segments_row_by_row()
    {
        var plan = Plan([.. Area(0, 2, 1, 1, -Step), .. Area(2, 0, 1, 1, -Step), .. Area(0, 0, 1, 1, -Step)]);

        Assert.Equal(
            [Index(0, 0), Index(2, 0), Index(0, 2)],
            plan.Segments.Select(segment => segment.Cells[0].Cell));
    }

    [Fact]
    public void An_order_without_changes_has_no_segments()
    {
        Assert.Empty(Plan(Area(0, 0, 4, 4, 0)).Segments);
        Assert.Empty(Plan([]).Segments);
    }

    [Fact]
    public void Every_cut_goes_before_every_fill()
    {
        // Two mixed segments: the cut of the second goes before the fill of the first.
        var plan = Plan(
        [
            .. Area(0, 0, 1, 1, Step), .. Area(1, 0, 1, 1, -Step),
            .. Area(2, 0, 1, 1, Step), .. Area(3, 0, 1, 1, -Step),
        ]);

        var order = SegmentOrder.Of(plan, []);

        Assert.Equal([Segment(0), Segment(2), Segment(1), Segment(3)], order);
    }

    [Fact]
    public void A_wall_goes_before_the_segments_that_touch_its_line()
    {
        var plan = Plan([.. Area(0, 0, 1, 1, Step), .. Area(1, 0, 1, 1, -Step)]);

        var order = SegmentOrder.Of(plan, [7, 3]);

        Assert.Equal([Wall(3), Wall(7), Segment(0), Segment(1)], order);
    }

    // CA-H049-1 and CA-H049-2: the cut of rock, the wall that waits for its stone, the fill.
    [Fact]
    public void A_cut_of_rock_goes_before_the_wall_that_waits_for_its_stone()
    {
        var plan = Plan([.. Area(0, 0, 1, 1, Step), .. Area(1, 0, 1, 1, -Step)]);

        var order = SegmentOrder.Of(plan, [3], Waiting([3], [0]));

        Assert.Equal([Segment(0), Wall(3), Segment(1)], order);
    }

    // CA-H049-3
    [Fact]
    public void Only_the_walls_that_wait_for_stone_let_the_cut_of_rock_go_first()
    {
        var plan = Plan([.. Area(0, 0, 1, 1, Step), .. Area(1, 0, 1, 1, -Step)])
            .WithClearings([new ClearingStore(new SiteId(7), [Index(1, 0)])]);

        var order = SegmentOrder.Of(plan, [7, 3, 5], Waiting([3], [0]));

        Assert.Equal(
            [new OrderStep(OrderStepKind.Emptying, 0), Wall(5), Wall(7), Segment(0), Wall(3), Segment(1)], order);
    }

    // CA-H049-4: the cut of earth has the lower id, so only the rule puts it after the wall.
    [Fact]
    public void A_cut_of_earth_still_waits_for_the_wall_that_waits_for_stone()
    {
        var plan = Plan([.. Area(0, 0, 1, 1, -Step), .. Area(2, 0, 1, 1, -Step)]);

        var order = SegmentOrder.Of(plan, [3], Waiting([3], [1]));

        Assert.Equal([Segment(1), Wall(3), Segment(0)], order);
    }

    // Without a wall that waits, the rock is a cut like any other.
    [Fact]
    public void A_cut_of_rock_goes_with_the_other_cuts_when_no_wall_waits_for_stone()
    {
        var plan = Plan([.. Area(0, 0, 1, 1, -Step), .. Area(2, 0, 1, 1, -Step)]);

        var order = SegmentOrder.Of(plan, [3], Waiting([], [1]));

        Assert.Equal([Wall(3), Segment(0), Segment(1)], order);
    }

    private static StoneWait Waiting(int[] walls, int[] rockCuts) =>
        new(walls.ToHashSet(), rockCuts.ToHashSet());

    private static OrderStep Wall(int id) => new(OrderStepKind.Wall, id);

    private static OrderStep Segment(int id) => new(OrderStepKind.Segment, id);

    private static SegmentPlan Plan(PlannedCell[] cells) =>
        SegmentPlan.Of(Shape, TerraformingSamples.Parameters, cells);

    private static PlannedCell[] Area(int x, int z, int width, int height, int change) =>
    [
        .. from row in Enumerable.Range(z, height)
           from column in Enumerable.Range(x, width)
           select new PlannedCell(Index(column, row), new Elevation(Level), new Elevation(Level + change)),
    ];

    private static CellIndex Index(int x, int z) => Shape.IndexOf(new GridCell(x, z));

    private static IEnumerable<CellIndex> Cells(PlannedSegment segment) =>
        segment.Cells.Select(cell => cell.Cell);

    private static IEnumerable<(int Id, SegmentKind Kind, PlannedCell Cell)> Flatten(SegmentPlan plan) =>
        plan.Segments.SelectMany(segment => segment.Cells.Select(cell => (segment.Id, segment.Kind, cell)));
}
