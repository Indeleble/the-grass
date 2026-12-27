using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Visual;

/// <summary>Story 041b: what the player drew stays as a dashed line over an adjusted part.</summary>
public sealed class PlanSilhouetteTests
{
    private const float Dash = 0.5f;
    private const float Gap = 0.25f;
    // Longer than any dash of these cases, but the one of the step.
    private const float Step = 10;
    private const int Decimals = 4;

    [Fact]
    public void AnAdjustedMark_IsCutIntoDashesAndGaps() => AssertDashes(
        [Adjusted(new(0, 0), new(2, 0))],
        (0, 0, 0.5f, 0), (0.75f, 0, 1.25f, 0), (1.5f, 0, 2, 0));

    [Fact]
    public void TheLastDash_StopsWhereTheStrokeEnds() => AssertDashes(
        [Adjusted(new(0, 0), new(1, 0))],
        (0, 0, 0.5f, 0), (0.75f, 0, 1, 0));

    // The stroke ends where a dash or a gap does: no dash of no length.
    [Theory]
    [InlineData(0.5f)]
    [InlineData(0.75f)]
    public void AStrokeEndingAtTheEdgeOfADashOrAGap_HasOneDash(float length) => AssertDashes(
        [Adjusted(new(0, 0), new(length, 0))],
        (0, 0, 0.5f, 0));

    // A dash goes round the corner of the kink, and the rhythm carries on beyond it.
    [Fact]
    public void ADashOverACorner_GoesRoundIt() => AssertDashes(
        [Adjusted(new(0, 0), new(0.3f, 0), new(0.3f, 0.7f))],
        (0, 0, 0.3f, 0), (0.3f, 0, 0.3f, 0.2f), (0.3f, 0.45f, 0.3f, 0.7f));

    [Fact]
    public void ARepeatedPoint_AddsNoDash() => AssertDashes(
        [Adjusted(new(0, 0), new(0, 0), new(0.4f, 0))],
        (0, 0, 0.4f, 0));

    [Fact]
    public void EachStroke_StartsWithADash() => AssertDashes(
        [Adjusted(new(0, 0), new(0.6f, 0)), Adjusted(new(0, 5), new(0.4f, 5))],
        (0, 0, 0.5f, 0), (0, 5, 0.4f, 5));

    [Theory]
    [InlineData(PlanMarkClass.Unknown)]
    [InlineData(PlanMarkClass.Buildable)]
    [InlineData(PlanMarkClass.NotBuildable)]
    public void AMarkThatIsNotAdjusted_HasNoSilhouette(PlanMarkClass markClass) =>
        AssertDashes([new PlanMark(markClass, [], [new(0, 0), new(2, 0)])]);

    // A long dash is cut at the sampling step, so each piece rests on the relief.
    [Fact]
    public void ADashLongerThanTheStep_IsCutIntoPiecesNoLongerThanIt() => AssertPieces(
        PlanSilhouette.Of([Adjusted(new(0, 0), new(2.5f, 0))], 2, 0.25f, 1),
        (0, 0, 1, 0), (1, 0, 2, 0), (2.25f, 0, 2.5f, 0));

    [Fact]
    public void TheFirstMarks_AreDrawn()
    {
        var silhouette = new PlanSilhouette(Dash, Gap, Step);

        Assert.True(silhouette.TryRenew([Adjusted(new(0, 0), new(0.4f, 0))], 1, out var dashes));
        AssertPieces(dashes, (0, 0, 0.4f, 0));
    }

    // While the cursor moves the list is new, and so is the ghost, but the adjusted marks are the same.
    [Theory]
    [InlineData(PlanMarkClass.Unknown)]
    [InlineData(PlanMarkClass.Buildable)]
    public void TheSameAdjustedMarks_AreNotCutAgain(PlanMarkClass ghostClass)
    {
        var silhouette = new PlanSilhouette(Dash, Gap, Step);
        var placed = Adjusted(new(0, 0), new(2, 0));
        silhouette.TryRenew([placed], 1, out _);

        Assert.False(silhouette.TryRenew([placed, new PlanMark(ghostClass, [], [new(2, 0), new(3, 0)])], 1, out _));
    }

    [Fact]
    public void AnotherAdjustedMark_IsCutAgain()
    {
        var silhouette = new PlanSilhouette(Dash, Gap, Step);
        var placed = Adjusted(new(0, 0), new(0.4f, 0));
        silhouette.TryRenew([placed], 1, out _);

        Assert.True(silhouette.TryRenew([placed, Adjusted(new(0, 5), new(0.4f, 5))], 1, out var dashes));
        AssertPieces(dashes, (0, 0, 0.4f, 0), (0, 5, 0.4f, 5));
    }

    [Fact]
    public void WithTheAdjustedMarkGone_TheSilhouetteIsRenewedEmpty()
    {
        var silhouette = new PlanSilhouette(Dash, Gap, Step);
        silhouette.TryRenew([Adjusted(new(0, 0), new(2, 0))], 1, out _);

        Assert.True(silhouette.TryRenew([], 1, out var dashes));
        Assert.Empty(dashes);
    }

    // Story 149b: from far away the dashes and the gaps are longer, so they keep a size on the screen.
    [Fact]
    public void AnotherScale_CutsTheSameMarksAgain_WithDashAndGapMultiplied()
    {
        var silhouette = new PlanSilhouette(Dash, Gap, Step);
        var placed = Adjusted(new(0, 0), new(4, 0));
        silhouette.TryRenew([placed], 1, out _);

        Assert.True(silhouette.TryRenew([placed], 4, out var dashes));
        AssertPieces(dashes, (0, 0, 2, 0), (3, 0, 4, 0));
    }

    [Fact]
    public void TheSameScale_DoesNotCutThemAgain()
    {
        var silhouette = new PlanSilhouette(Dash, Gap, Step);
        var placed = Adjusted(new(0, 0), new(4, 0));
        silhouette.TryRenew([placed], 4, out _);

        Assert.False(silhouette.TryRenew([placed], 4, out _));
    }

    // With nothing drawn there is nothing to widen.
    [Fact]
    public void AnotherScale_WithNoAdjustedMark_RenewsNothing()
    {
        var silhouette = new PlanSilhouette(Dash, Gap, Step);
        silhouette.TryRenew([], 1, out _);

        Assert.False(silhouette.TryRenew([], 2, out _));
    }

    private static PlanMark Adjusted(params Vector2[] metres) => new(PlanMarkClass.Adjusted, [], metres);

    private static void AssertDashes(PlanMark[] marks, params (float X1, float Z1, float X2, float Z2)[] expected) =>
        AssertPieces(PlanSilhouette.Of(marks, Dash, Gap, Step), expected);

    private static void AssertPieces(
        IReadOnlyList<(Vector2 From, Vector2 To)> dashes, params (float X1, float Z1, float X2, float Z2)[] expected)
    {
        Assert.Equal(
            expected.Select(dash => Rounded(new(dash.X1, dash.Z1), new(dash.X2, dash.Z2))),
            dashes.Select(dash => Rounded(dash.From, dash.To)));
    }

    private static (double, double, double, double) Rounded(Vector2 from, Vector2 to) => (
        System.Math.Round(from.X, Decimals), System.Math.Round(from.Y, Decimals),
        System.Math.Round(to.X, Decimals), System.Math.Round(to.Y, Decimals));
}
