using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using TheGrass.Presentation.Tests.Text;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.Publication;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story obras-hidraulicas 016b: what is shown of the plan of ditches.</summary>
public class DitchSightTests
{
    // Along the middle of the row of cells 20, which the harness publishes flat.
    private const double Z = 41;
    private const char Nbsp = '\u00a0';

    private static readonly TextKey CalculatingKey = new("tools.status.calculating");

    private readonly DitchHarness _ditch = new();
    private readonly DitchToolFeed _feed;
    private readonly TerrainToolFeed _terrain;
    private readonly RoadToolFeed _roads;
    private readonly TextCatalogue _catalogue = Catalogue();
    private readonly DitchSight _sight;

    public DitchSightTests()
    {
        _feed = new DitchToolFeed(_ditch.Ground.View, _ditch.Controller);
        _terrain = new TerrainToolFeed(_feed, _ditch.Ground.Controller);
        var world = new RoadToolWorld(null, _ => throw new NotSupportedException(), TerrainHarness.Shape, 0);
        var roads = new RoadPlanController(new ToolPlan(1_000), _ditch.Ground.Capture, _ditch.Ground.Orders, world);
        _roads = new RoadToolFeed(_terrain, _ditch.Ground.Capture, roads);
        var quantities = new QuantityFormatter(_catalogue, Languages(), new HashSet<string> { "m", "%" });
        _sight = new DitchSight(_feed, _ditch.Options, TerrainHarness.Shape, _catalogue, quantities);

        _roads.SetInterest(new ViewInterest([], NeedsFullSnapshot: true));
        _ditch.Ground.PublishFull();
        TakeAll();
    }

    [Fact]
    public void EachDitch_HasAMarkWithItsClassAndTheTextOfEachReason()
    {
        _ditch.DrawStroke((40, Z), (60, Z));
        _ditch.DrawStroke((54, Z), (58, Z));
        Answer();

        var drawing = Taken();

        Assert.Equal(
            [PlanMarkClass.Buildable, PlanMarkClass.NotBuildable], drawing.Marks.Select(mark => mark.Class));
        Assert.Empty(drawing.Marks[0].Texts);
        Assert.Equal([DitchRejectionTexts.Of(DitchReasons.FaceHasChannel)], drawing.Marks[1].Texts);
        Assert.Equal(
            [PlanMarkClass.Buildable, PlanMarkClass.NotBuildable], drawing.Pieces.Pieces.Select(piece => piece.Class));
    }

    [Fact]
    public void AStrokeAcrossATrench_GivesTwoMarksWithAGapBetweenThem()
    {
        _ditch.DigTrench(column: 25);
        _ditch.DrawStroke((40, Z), (60, Z));
        Answer();

        var drawing = Taken();

        Assert.Equal(2, drawing.Marks.Count);
        Assert.Equal(2, drawing.Pieces.Pieces.Length);
        Assert.DoesNotContain(drawing.Pieces.Vertices, vertex => vertex.X is > 50_001 and < 51_999);
    }

    [Fact]
    public void APlanThatDigsNothing_HasOneMarkThatSaysSo_OverWhatWasDrawn()
    {
        _ditch.DigTrench(column: 25);
        _ditch.DrawStroke((50.5, 39), (50.5, 43));
        Answer();

        var drawing = Taken();

        var mark = Assert.Single(drawing.Marks);
        Assert.Equal(PlanMarkClass.NotBuildable, mark.Class);
        Assert.Equal([DitchRejectionTexts.Of(DitchPreview.PlanChangesNothing)], mark.Texts);
        Assert.Equal(PlanMarkClass.NotBuildable, Assert.Single(drawing.Pieces.Pieces).Class);
    }

    [Fact]
    public void TheBand_IsAsWideAsEachDitch()
    {
        _ditch.DrawStroke((40, 41), (50, 41));
        _ditch.Options.Widen();
        _ditch.DrawStroke((40, 45), (50, 45));
        Answer();

        var drawing = Taken();

        Assert.Equal(
            [40_750, 41_250, 44_700, 45_300],
            drawing.Pieces.Vertices.Select(vertex => vertex.Z).Distinct().Order());
    }

    [Fact]
    public void TheBandOfAnArc_FollowsTheStroke()
    {
        _ditch.Draw((40, Z), (50, Z));
        Assert.Null(_ditch.Plan.PlaceArc(60, Z, new PlanSpan(new Primitive(500))));
        Answer();

        var drawing = Taken();

        Assert.Contains(drawing.Pieces.Vertices, vertex => Math.Abs(vertex.Z - 41_000) > 600);
    }

    // Rule 3 of the tools: what the player drew stays as a silhouette under an adjusted part.
    [Fact]
    public void AnAdjustedDitch_KeepsInItsMarkWhatWasDrawn_AndItsBandIsTheOpenedOne()
    {
        _ditch.Draw((40, Z));
        Assert.Null(_ditch.Plan.PlaceArc(46, Z, new PlanSpan(new Primitive(2_900))));
        Answer();

        var drawing = Taken();

        var mark = Assert.Single(drawing.Marks);
        Assert.Equal(PlanMarkClass.Adjusted, mark.Class);
        Assert.Equal(2.9f, mark.Metres.Max(point => Math.Abs(point.Y - (float)Z)), 0.01f);
        // The opened arc is wider: further out than the drawn one and half its width.
        Assert.Contains(drawing.Pieces.Vertices, vertex => Math.Abs(vertex.Z - 41_000) > 3_500);
    }

    [Fact]
    public void WhileItCalculates_TheDrawnStrokesHaveNoClassAndSayCalculating()
    {
        _ditch.DrawStroke((40, Z), (50, Z));
        Frame(ToolKind.Ditches);

        var drawing = Taken();

        var mark = Assert.Single(drawing.Marks);
        Assert.Equal(PlanMarkClass.Unknown, mark.Class);
        Assert.Equal([CalculatingKey], mark.Texts);
        Assert.Equal(PlanMarkClass.Unknown, Assert.Single(drawing.Pieces.Pieces).Class);
    }

    [Fact]
    public void AnAnswerOfAnotherVersion_IsNotUsed()
    {
        _ditch.Draw((40, Z), (50, Z));
        Answer();
        Assert.Equal(PlanMarkClass.Buildable, Assert.Single(Taken().Marks).Class);

        _ditch.Draw((60, Z));

        var mark = Assert.Single(Taken().Marks);
        Assert.Equal(PlanMarkClass.Unknown, mark.Class);
        Assert.Equal([CalculatingKey], mark.Texts);
    }

    [Fact]
    public void WithAnotherToolOpen_ItIsPendingWithoutReasons_AndTheMeshIsTheSame()
    {
        _ditch.DrawStroke((40, Z), (60, Z));
        _ditch.DrawStroke((54, Z), (58, Z));
        Answer();
        var first = Taken();
        Frame(ToolKind.Ditches);
        Assert.Null(_sight.TakeDrawing());

        Frame(ToolKind.Terrain);
        var faded = Taken();

        Assert.True(faded.IsPending);
        Assert.Same(first.Pieces, faded.Pieces);
        Assert.Equal(first.Marks.Select(mark => mark.Class), faded.Marks.Select(mark => mark.Class));
        Assert.DoesNotContain(
            DitchRejectionTexts.Of(DitchReasons.FaceHasChannel), faded.Marks.SelectMany(mark => mark.Texts));
        Assert.NotEmpty(faded.Marks[0].Texts);
        Assert.Empty(faded.Marks[1].Texts);
    }

    [Fact]
    public void WithNoToolOpen_ThePlanIsNotDrawn_AndComesBackOnOpeningAnyTool()
    {
        _ditch.DrawStroke((40, Z), (50, Z));
        Frame(ToolKind.Terrain);
        Taken();

        Frame(null);
        var closed = Taken();
        Frame(null);
        var stillClosed = _sight.TakeDrawing();
        Frame(ToolKind.Roads);
        var reopened = Taken();

        Assert.Empty(closed.Pieces.Pieces);
        Assert.Empty(closed.Marks);
        Assert.Null(stillClosed);
        Assert.True(reopened.IsPending);
        Assert.Single(reopened.Pieces.Pieces);
    }

    [Theory]
    [InlineData(ToolKind.Ditches)]
    [InlineData(ToolKind.Terrain)]
    public void OnNewGround_TheBandIsGivenAgainOnceAsAnotherSet(ToolKind open)
    {
        _ditch.DrawStroke((40, Z), (50, Z));
        Frame(open);
        var before = Taken();

        _ditch.Ground.PublishStep();
        TakeAll();
        Frame(open);
        var after = Taken();

        // The view only lays the pieces on the ground again when they are another object.
        Assert.NotSame(before.Pieces, after.Pieces);
        Assert.Equal(before.Pieces.Vertices, after.Pieces.Vertices);
        Assert.Null(_sight.TakeDrawing());
    }

    [Fact]
    public void OnNewGround_WithNothingDrawn_NothingIsGiven()
    {
        Frame(ToolKind.Ditches);
        _sight.TakeDrawing();

        _ditch.Ground.PublishStep();
        TakeAll();
        Frame(ToolKind.Ditches);

        Assert.Null(_sight.TakeDrawing());
    }

    [Fact]
    public void AfterALanguageChange_TheTextsAreGivenAgainOverTheSameMesh()
    {
        _ditch.DrawStroke((40, Z), (50, Z));
        Answer();
        var first = Taken();

        _sight.Refresh();

        Assert.Same(first.Pieces, Taken().Pieces);
    }

    [Fact]
    public void AFrameWithNothingNew_GivesNothingAndAllocatesNothing()
    {
        _ditch.DrawStroke((40, Z), (50, Z));
        Answer();
        Taken();
        _ = _sight.CursorText;

        var before = GC.GetAllocatedBytesForCurrentThread();
        var changed = false;
        for (var frame = 0; frame < 100; frame++)
        {
            changed |= _feed.Frame(ToolKind.Ditches);
            changed |= _sight.TakeDrawing() is not null;
            _ = _sight.CursorText;
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.False(changed);
    }

    [Fact]
    public void NextToTheCursor_WidthDepthAndSlope_AndTheIntakeOnlyWhenItIsNotTheDepth()
    {
        Frame(ToolKind.Ditches);
        var first = _sight.CursorText;
        Assert.Equal($"0.5 × 0.5{Nbsp}m · 0{Nbsp}%", first);
        Assert.Same(first, _sight.CursorText);

        _ditch.Options.Steepen();
        _ditch.Options.DeepenIntake();
        Assert.Equal($"0.5 × 0.5{Nbsp}m · 0.1{Nbsp}% · intake 0.55{Nbsp}m", _sight.CursorText);

        _catalogue.SelectLanguage("es");
        _sight.Refresh();
        Assert.Equal($"0,5 × 0,5{Nbsp}m · 0,1{Nbsp}% · toma 0,55{Nbsp}m", _sight.CursorText);
    }

    // Story 016d: the four rows of the panel.
    [Theory]
    [InlineData("en", "Width|Depth|Intake|Slope", ".")]
    [InlineData("es", "Ancho|Hondo|Toma|Pendiente", ",")]
    public void TheOptionRows_HaveTheirNameAndValueInTheLanguage(string language, string names, string point)
    {
        _catalogue.SelectLanguage(language);

        var rows = _sight.OptionRows();

        Assert.Equal(
            [DitchOption.Width, DitchOption.Depth, DitchOption.Intake, DitchOption.Slope],
            rows.Select(row => row.Option));
        Assert.Equal(names.Split('|'), rows.Select(row => _catalogue.Text(row.Name)));
        Assert.Equal(
            [$"0{point}5{Nbsp}m", $"0{point}5{Nbsp}m", $"0{point}50{Nbsp}m", $"0{Nbsp}%"],
            rows.Select(row => row.Value));
    }

    [Fact]
    public void TheOptionRows_SayWhichButtonsCanMove()
    {
        var rows = _sight.OptionRows();

        Assert.Equal([true, true, true, false], rows.Select(row => row.CanLower));
        Assert.Equal([true, true, true, true], rows.Select(row => row.CanRaise));
    }

    [Fact]
    public void AfterUndo_TheRowGivesTheValueBack()
    {
        _ditch.DrawStroke((40, Z), (50, Z));
        var version = _sight.OptionsVersion;

        _ditch.Options.Raise(DitchOption.Width);
        Assert.NotEqual(version, _sight.OptionsVersion);
        Assert.Equal($"0.6{Nbsp}m", _sight.OptionRows()[0].Value);
        _ditch.Plan.Undo();

        Assert.Equal($"0.5{Nbsp}m", _sight.OptionRows()[0].Value);
    }

    // Story 015i: the answer comes after the click, with no step of the plan.
    [Fact]
    public void WhenTheAnswerTellsTheIntakeOfAJoint_ThePanelAndTheCursorWriteIt()
    {
        _ditch.Options.Shallow();
        _ditch.Options.Shallow();
        _ditch.Build(row: 20, fromColumn: 20, toColumn: 25, depth: 5_000);
        _ditch.Draw((51, Z), (61, Z));
        Frame(ToolKind.Ditches);
        var version = _sight.OptionsVersion;
        Assert.Equal($"0.5 × 0.3{Nbsp}m · 0{Nbsp}%", _sight.CursorText);

        Answer();

        Assert.NotEqual(version, _sight.OptionsVersion);
        Assert.Equal(_sight.OptionsVersion, _sight.OptionsVersion);
        Assert.Equal($"0.50{Nbsp}m", _sight.OptionRows()[2].Value);
        Assert.Equal($"0.5 × 0.3{Nbsp}m · 0{Nbsp}% · intake 0.50{Nbsp}m", _sight.CursorText);
    }

    [Fact]
    public void AFrameWithAStrokeInProgress_AllocatesNothingForItsOptions()
    {
        _ditch.Draw((40, Z), (50, Z));
        Answer();
        _ = (_sight.CursorText, _sight.OptionsVersion);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 100; frame++)
        {
            _ = _sight.CursorText;
            _ = _sight.OptionsVersion;
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Theory]
    [InlineData(ToolKind.Terrain)]
    [InlineData(null)]
    public void WithTheToolClosed_NothingIsWrittenNextToTheCursor(ToolKind? active)
    {
        Frame(active);

        Assert.Null(_sight.CursorText);
    }

    [Fact]
    public void AConfirmedPlan_GivesTheAxisOfEachStrokeInTheQueue()
    {
        _ditch.DrawStroke((40, Z), (50, Z));
        Answer();
        Assert.Empty(_feed.QueuedAxes());

        _feed.Confirm();
        Frame(ToolKind.Ditches);

        var order = Assert.Single(_feed.QueuedAxes());
        Assert.Equal([new Vector2(40.001f, 41), new Vector2(50.001f, 41)], Assert.Single(order));
    }

    private DitchDrawing Taken()
    {
        var drawing = _sight.TakeDrawing();
        Assert.NotNull(drawing);
        return drawing;
    }

    // As the game does each frame: the roads, the terrain and then the ditches.
    private void Frame(ToolKind? active)
    {
        _roads.Frame(active == ToolKind.Roads);
        _terrain.Frame(active == ToolKind.Terrain);
        _feed.Frame(active);
    }

    private void Answer()
    {
        Frame(ToolKind.Ditches);
        _ditch.Ground.PublishStep();
        TakeAll();
        Frame(ToolKind.Ditches);
        Frame(ToolKind.Ditches);
        Assert.NotNull(_feed.Summary);
    }

    private void TakeAll()
    {
        while (_roads.TryTakeNext(out var publication))
        {
            _roads.Release(publication);
        }
    }

    internal static LanguageMetadata[] Languages() =>
    [
        new("en", "en", null, '.', ',', ["none"], ["one", "other"]),
        new("es", "es", null, ',', '.', ["none"], ["one", "other"]),
    ];

    internal static TextCatalogue Catalogue()
    {
        var catalogue = new TextCatalogue(LocaleData.Base().Translated, Languages());
        catalogue.SelectLanguage("en");
        return catalogue;
    }
}
