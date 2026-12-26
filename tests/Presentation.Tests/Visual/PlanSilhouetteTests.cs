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

    private static PlanMark Adjusted(params Vector2[] metres) => new(PlanMarkClass.Adjusted, [], metres);

    private static void AssertDashes(PlanMark[] marks, params (float X1, float Z1, float X2, float Z2)[] expected)
    {
        var dashes = PlanSilhouette.Of(marks, Dash, Gap);

        Assert.Equal(
            expected.Select(dash => Rounded(new(dash.X1, dash.Z1), new(dash.X2, dash.Z2))),
            dashes.Select(dash => Rounded(dash.From, dash.To)));
    }

    private static (double, double, double, double) Rounded(Vector2 from, Vector2 to) => (
        System.Math.Round(from.X, Decimals), System.Math.Round(from.Y, Decimals),
        System.Math.Round(to.X, Decimals), System.Math.Round(to.Y, Decimals));
}
