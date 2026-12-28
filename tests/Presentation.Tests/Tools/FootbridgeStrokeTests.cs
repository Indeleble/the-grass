using System;
using System.Linq;
using System.Threading;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 110: the plan of the roads keeps and sends footbridge strokes.</summary>
public sealed class FootbridgeStrokeTests
{
    private const int FootbridgeType = 1;
    private const int RoadWidthMm = 4_000;
    private const int FootbridgeWidthMm = 1_500;
    private const int EndHeightMm = 500;
    private const int EndHeightTenthMm = 5_000;

    private bool _footbridgeIsActive;
    private readonly ToolPlan _plan = new(minPointSpacingMm: 2_000);
    private readonly RoadPlanAssembler _assembler = new(RoadWidthMm, 0, TestStrokeLimits.Dirt)
    {
        Footbridge = new FootbridgeSections(FootbridgeType, FootbridgeWidthMm),
    };

    public FootbridgeStrokeTests() =>
        _plan.LayFootbridges(new FootbridgeDrawing(() => _footbridgeIsActive, EndHeightMm, Ground));

    [Fact]
    public void AStrokeStartedWithTheFootbridge_StaysOne_WhenTheSubToolChanges()
    {
        _footbridgeIsActive = true;
        _plan.PlacePoint(10, 10);
        _footbridgeIsActive = false;
        _plan.PlacePoint(20, 10);
        Assert.NotNull(_plan.CurrentPlanStroke!.Footbridge);

        _plan.FinishStroke();

        var footbridge = Assert.Single(_plan.Strokes).Footbridge;
        Assert.Equal((EndHeightMm, EndHeightMm), (footbridge?.StartHeightMm, footbridge?.EndHeightMm));
    }

    [Fact]
    public void AStrokeStartedAsARoad_StaysARoad_WhenTheFootbridgeIsChosenLater()
    {
        _plan.PlacePoint(10, 10);
        _footbridgeIsActive = true;
        _plan.PlacePoint(20, 10);

        _plan.FinishStroke();

        Assert.Null(Assert.Single(_plan.Strokes).Footbridge);
    }

    [Fact]
    public void AFirstPointTakenBack_LeavesNothingOfItsClassToTheNextOne()
    {
        _footbridgeIsActive = true;
        _plan.PlacePoint(10, 10);
        _plan.Undo();
        _footbridgeIsActive = false;

        Draw(10);

        Assert.Null(Assert.Single(_plan.Strokes).Footbridge);
    }

    [Theory]
    [InlineData(StrokeEnd.Start)]
    [InlineData(StrokeEnd.End)]
    public void Reopening_KeepsTheFootbridge_AndItsHeightsStayWithTheirEnds(StrokeEnd end)
    {
        _plan.Return([Uneven(new Mm2(10_000, 10_000), new Mm2(20_000, 10_000))]);

        _plan.Reopen(_plan.Strokes[0], end);
        _plan.FinishStroke();

        var stroke = Assert.Single(_plan.Strokes);
        var atTenMetres = stroke.Points[0].X == 10_000
            ? stroke.Footbridge?.StartHeightMm
            : stroke.Footbridge?.EndHeightMm;
        Assert.Equal(1_000, atTenMetres);
        Assert.Equal(3_000, stroke.Footbridge?.StartHeightMm + stroke.Footbridge?.EndHeightMm);
    }

    [Fact]
    public void Invert_SwapsTheHeightsOfTheEnds()
    {
        var reversed = Uneven(new Mm2(10_000, 10_000), new Mm2(20_000, 10_000)).Reversed();

        Assert.Equal((2_000, 1_000), (reversed.Footbridge?.StartHeightMm, reversed.Footbridge?.EndHeightMm));
    }

    // Criterion 6: with the other sub-tool active, redoing gives each stroke its class.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void UndoingAllAndRedoing_GivesEachStrokeItsClass(bool footbridgeFirst)
    {
        _footbridgeIsActive = footbridgeFirst;
        Draw(10);
        _footbridgeIsActive = !footbridgeFirst;
        Draw(30);
        _footbridgeIsActive = footbridgeFirst;

        while (_plan.CanUndo)
        {
            _plan.Undo();
        }

        Assert.Empty(_plan.Strokes);
        while (_plan.CanRedo)
        {
            _plan.Redo();
        }

        Assert.Equal(
            [footbridgeFirst, !footbridgeFirst], _plan.Strokes.Select(stroke => stroke.Footbridge is not null));
    }

    [Fact]
    public void TheAssembledPlan_MixesARoadAndAFootbridge()
    {
        Draw(10);
        _footbridgeIsActive = true;
        Draw(30);

        var sections = _assembler.Assemble(_plan.Strokes).Plan.Sections;

        Assert.Equal(
            [(0, RoadWidthMm), (FootbridgeType, FootbridgeWidthMm)],
            sections.Select(section => (section.TypeId, section.WidthMm)));
        Assert.All(sections[0].Stroke.Points.ToArray(), point => Assert.Null(point.HeightTenthMm));
    }

    // Each end over its own ground.
    [Fact]
    public void TheEndsOfAFootbridge_AreTheirHeightOverTheGroundOfThePoint()
    {
        _footbridgeIsActive = true;
        Draw(10);

        var section = Assert.Single(_assembler.Assemble(_plan.Strokes).Plan.Sections);

        Assert.Equal(
            [Ground(new Mm2(10_000, 10_000)) + EndHeightTenthMm, Ground(new Mm2(20_000, 10_000)) + EndHeightTenthMm],
            section.Stroke.Points.ToArray().Select(point => point.HeightTenthMm ?? 0));
    }

    // What 156 changes: each end has a height of its own.
    [Fact]
    public void TheEndsOfAFootbridge_TakeEachItsOwnHeight()
    {
        var section = Assert.Single(
            _assembler.Assemble([Uneven(new Mm2(10_000, 10_000), new Mm2(20_000, 10_000))]).Plan.Sections);

        Assert.Equal(
            [Ground(new Mm2(10_000, 10_000)) + 10_000, Ground(new Mm2(20_000, 10_000)) + 20_000],
            section.Stroke.Points.ToArray().Select(point => point.HeightTenthMm ?? 0));
    }

    [Fact]
    public void WithoutFootbridgeRules_AFootbridgeStrokeIsNotAssembled()
    {
        var assembler = new RoadPlanAssembler(RoadWidthMm, 0, TestStrokeLimits.Dirt);
        _footbridgeIsActive = true;
        Draw(10);
        _footbridgeIsActive = false;
        Draw(30);

        var assembled = assembler.Assemble(_plan.Strokes);

        Assert.Equal(0, Assert.Single(assembled.Plan.Sections).TypeId);
        // Marks still count the strokes as the plan has them.
        Assert.Equal([1], assembled.SectionStrokes);
    }

    // The pieces are cut in the worker, which may not read the ground of the view, and they have no heights.
    [Fact]
    public void ThePiecesOfAFootbridge_AreCutWithoutAskingTheGround()
    {
        var stroke = new PlanStroke([new Mm2(10_000, 10_000), new Mm2(20_000, 10_000)])
        {
            Footbridge = new StrokeFootbridge(
                EndHeightMm, EndHeightMm, _ => throw new InvalidOperationException("The ground is of the view.")),
        };

        var cut = new PieceCutter(new FootbridgePieceRules()).CutOf(1, [stroke], null, CancellationToken.None);

        Assert.Null(cut.Failure);
        Assert.NotEmpty(cut.Set.Pieces);
    }

    // Story 110b: the game says the ground and the height in metres.
    [Fact]
    public void AGroundAndAHeightInMetres_GiveTheEndsInTheUnitsOfThePlan()
    {
        var plan = new ToolPlan(minPointSpacingMm: 2_000);
        plan.LayFootbridges(FootbridgeDrawing.Over(() => true, 0.5, point => point.X / 10_000f));
        plan.PlacePoint(10, 10);
        plan.PlacePoint(20, 10);
        plan.FinishStroke();

        var section = Assert.Single(_assembler.Assemble(plan.Strokes).Plan.Sections);

        Assert.Equal(
            [15_000, 25_000], section.Stroke.Points.ToArray().Select(point => point.HeightTenthMm ?? 0));
    }

    private void Draw(double z)
    {
        _plan.PlacePoint(10, z);
        _plan.PlacePoint(20, z);
        _plan.FinishStroke();
    }

    private static PlanStroke Uneven(Mm2 from, Mm2 to) =>
        new([from, to]) { Footbridge = new StrokeFootbridge(1_000, 2_000, Ground) };

    private static int Ground(Mm2 point) => 1_000_000 + point.X + (point.Z / 10);
}
