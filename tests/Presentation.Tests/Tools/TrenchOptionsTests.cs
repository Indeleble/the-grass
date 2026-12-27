using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 088b: the width and the depth of the trench, as steps of the plan.</summary>
public class TrenchOptionsTests
{
    private const int Metre = 10_000; // units of Elevation

    // The values of the base game (data/game/tools/drawing.jsonc).
    internal static readonly TrenchLimits Limits = new(
        MinWidthM: 2, MaxWidthM: 20, WidthStepM: 2, DefaultWidthM: 2, HeightStepM: 0.25, DefaultDepthM: 1, MaxDepthM: 5);

    private readonly ToolPlan _plan = new(minPointSpacingMm: 1000);
    private readonly TrenchOptions _trench;

    public TrenchOptionsTests() => _trench = new TrenchOptions(_plan, Limits);

    // CA-58
    [Fact]
    public void Deepen_ThreeTimesFromTheDefault_GivesThreeStepsMore_AndShallowComesBack()
    {
        Assert.Equal(Metre, _trench.Depth);

        Repeat(_trench.Deepen, 3);

        Assert.Equal(Metre * 7 / 4, _trench.Depth);
        Repeat(_trench.Shallow, 3);
        Assert.Equal(Metre, _trench.Depth);
    }

    // CA-58: never zero nor less.
    [Fact]
    public void Shallow_AtOneStep_StaysThere_AndIsNoChange()
    {
        Repeat(_trench.Shallow, 3);
        var version = _plan.Version;

        _trench.Shallow();

        Assert.Equal((Metre / 4, version), (_trench.Depth, _plan.Version));
    }

    // CA-58 (H6 of the previa r684)
    [Fact]
    public void Deepen_StopsAtTheMaximum_AndThereItIsNoAdjust()
    {
        _plan.PlacePoint(10, 10);
        Repeat(_trench.Deepen, 15);
        Assert.Equal(Metre * 19 / 4, _trench.Depth);

        _trench.Deepen();
        Assert.Equal(5 * Metre, _trench.Depth);
        var version = _plan.Version;
        _trench.Deepen();

        Assert.Equal((5 * Metre, version), (_trench.Depth, _plan.Version));
        _plan.Undo();
        Assert.Equal(Metre * 19 / 4, _trench.Depth);
    }

    // CA-58 and CA-59b: each change is a step of the plan (088b0).
    [Fact]
    public void AChange_WithAPlan_IsAStepThatUndoAndRedoFollow()
    {
        _plan.PlacePoint(10, 10);

        _trench.Deepen();
        _trench.Widen();
        _plan.Undo();
        _plan.Undo();

        Assert.Equal((Metre, 2_000, 1), (_trench.Depth, _trench.WidthMm, _plan.CurrentStroke.Count));
        _plan.Redo();
        _plan.Redo();
        Assert.Equal((Metre * 5 / 4, 4_000), (_trench.Depth, _trench.WidthMm));
    }

    // CA-59b
    [Fact]
    public void Narrow_FromSixMetres_GoesDownByTwo_AndStopsAtTwo()
    {
        Repeat(_trench.Widen, 2);
        Assert.Equal(6_000, _trench.WidthMm);

        _trench.Narrow();
        Assert.Equal(4_000, _trench.WidthMm);
        _trench.Narrow();
        var version = _plan.Version;
        _trench.Narrow();

        Assert.Equal((2_000, version), (_trench.WidthMm, _plan.Version));
    }

    // CA-59b
    [Fact]
    public void Widen_FromEighteenMetres_StopsAtTwenty()
    {
        Repeat(_trench.Widen, 8);
        Assert.Equal(18_000, _trench.WidthMm);

        _trench.Widen();
        var version = _plan.Version;
        _trench.Widen();

        Assert.Equal((20_000, version), (_trench.WidthMm, _plan.Version));
    }

    // CA-H100-10
    [Fact]
    public void TheValuesInForce_SizeWhatIsDrawn()
    {
        _plan.PlacePoint(10, 10);
        _plan.PlacePoint(20, 10);

        _trench.Widen();
        _trench.Deepen();
        _plan.PlacePoint(30, 10);

        Assert.Equal(new StrokeSize(2_000, Metre), Assert.Single(_plan.Strokes).Size);
        Assert.Equal(new StrokeSize(4_000, Metre * 5 / 4), _plan.CurrentPlanStroke!.Size);
    }

    // CA-H100-10
    [Fact]
    public void AChangeAtALimit_DoesNotCut()
    {
        _plan.PlacePoint(10, 10);
        _plan.PlacePoint(20, 10);

        _trench.Narrow();
        _plan.PlacePoint(30, 10);

        Assert.Empty(_plan.Strokes);
        Assert.Equal(new StrokeSize(2_000, Metre), _plan.CurrentPlanStroke!.Size);
    }

    private static void Repeat(System.Action change, int times)
    {
        for (var i = 0; i < times; i++)
        {
            change();
        }
    }
}
