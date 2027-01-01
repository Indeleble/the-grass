using System.Linq;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.HydraulicWorks;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story obras-hidraulicas 057: with the game paused, a ditch traced from one confirmed and not applied, and
/// the confirmation of a bed or mouths that are not the ones seen.</summary>
public class DitchPlanControllerQueuedTests
{
    private const double Z = 41;
    private const int Row = 20;
    private const int FirstDepth = 5_000;

    private readonly DitchHarness _ditch = new();

    [Fact]
    public void ContinuingAQueuedDitch_SendsTheSameAsBothAtOnce()
    {
        var together = new DitchHarness();
        DrawTheFirst(together);
        together.Plan.FinishStroke();
        DrawTheSecond(together);
        together.See();
        together.ConfirmAndWait();

        ConfirmTheFirst();
        DrawTheSecond(_ditch);
        _ditch.See();
        _ditch.ConfirmAndWait();

        var expected = Assert.Single(together.Sent).Traces[1];
        var second = Assert.Single(_ditch.Sent[1].Traces);
        Assert.Equal(TerrainHarness.Ground - FirstDepth, Assert.Single(second.Pins).Bed.Units);
        Assert.Equal(expected.Pins, second.Pins);
        Assert.Equal(expected.Faces, second.Faces);
    }

    [Fact]
    public void OverAFaceOfAQueuedDitch_ThePreviewSaysSoAndNothingIsSent()
    {
        ConfirmTheFirst();
        _ditch.Draw((45, Z), (55, Z));
        _ditch.See();

        var finding = Assert.Single(Assert.Single(_ditch.Controller.Detail!.Traces).Findings);
        _ditch.ConfirmAndWait();

        Assert.Equal(DitchReasons.FaceHasChannel, finding.Reason);
        Assert.Single(_ditch.Sent);
        Assert.Equal(ConfirmationResult.Problems, _ditch.Controller.Outcome!.Result);
    }

    [Fact]
    public void TheGhost_FromAQueuedDitch_TakesItsBed()
    {
        ConfirmTheFirst();
        _ditch.Options.Shallow();
        _ditch.Options.Shallow();
        _ditch.Draw((51, Z));
        _ditch.See();

        FittedPart[] toTheEast = [new(new Mm2(61_000, 41_000), default, IsAdjusted: false)];
        _ditch.Controller.Ghost.Frame(toTheEast);
        _ditch.Publish();
        _ditch.Controller.Ghost.Frame(toTheEast);

        var ditch = Assert.Single(_ditch.Controller.Ghost.View!.Answer!.Traces);
        Assert.Equal(TerrainHarness.Ground - FirstDepth, ditch.Levels[0].Bed.Units);
    }

    // The same faces: only the bed of the first one is another, as the ditch it carries on from has been built.
    [Fact]
    public void Confirm_IfTheBedChanged_SendsNothing()
    {
        DrawTheSecond(_ditch);
        _ditch.See();
        _ditch.Build(Row, fromColumn: 20, toColumn: 25, FirstDepth);
        _ditch.Publish();

        _ditch.ConfirmAndWait();

        Assert.Empty(_ditch.Sent);
        Assert.Equal(ConfirmationResult.Differs, _ditch.Controller.Outcome!.Result);
    }

    // A trench dug at its east end makes a mouth of it, with the same faces and bed.
    [Fact]
    public void Confirm_IfTheMouthsChanged_SendsNothing()
    {
        _ditch.DrawStroke((40, Z), (50, Z));
        _ditch.See();
        var seen = Assert.Single(_ditch.Controller.Detail!.Traces);
        _ditch.DigTrench(column: 25);
        _ditch.Publish();

        _ditch.ConfirmAndWait();

        Assert.False(seen.Order!.Value.Profile.OpensAtEnd);
        Assert.Empty(_ditch.Sent);
        Assert.Equal(ConfirmationResult.Differs, _ditch.Controller.Outcome!.Result);
    }

    // Cells 20 to 25, at the depth of the ditch.
    private static void DrawTheFirst(DitchHarness ditch) => ditch.Draw((41, Z), (51, Z));

    // From its east tip, and shallower than it.
    private static void DrawTheSecond(DitchHarness ditch)
    {
        ditch.Options.Shallow();
        ditch.Options.Shallow();
        ditch.Draw((51, Z), (61, Z));
    }

    // Nothing publishes it as built: it stays in the queue.
    private void ConfirmTheFirst()
    {
        DrawTheFirst(_ditch);
        _ditch.See();
        _ditch.ConfirmAndWait();
        Assert.Single(_ditch.Controller.Queued);
    }
}
