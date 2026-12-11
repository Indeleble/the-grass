using TheGrass.Game.Text;
using Xunit;

namespace TheGrass.Presentation.Tests.Text;

public class LayoutOverlapCheckerTests
{
    private static readonly Rect2Like Screen = new(-1, 0, 0, 100, 100);

    [Fact]
    public void WithNoControls_ThereIsNothingToReport() => Assert.Empty(LayoutOverlapChecker.Find([], Screen));

    [Fact]
    public void TwoControlsOnTopOfEachOther_AreReportedAsAPair()
    {
        var problems = LayoutOverlapChecker.Find([new(3, 0, 0, 50, 20), new(7, 40, 10, 50, 20)], Screen);

        Assert.Equal([new LayoutProblem(3, 7)], problems);
    }

    [Theory]
    [InlineData(50, 0)]
    [InlineData(0, 20)]
    public void TwoControlsThatTouchAtAnEdge_DoNotOverlap(float x, float y) =>
        Assert.Empty(LayoutOverlapChecker.Find([new(0, 0, 0, 50, 20), new(1, x, y, 50, 20)], Screen));

    [Theory]
    [InlineData(-5, 0)]
    [InlineData(60, 0)]
    [InlineData(0, 90)]
    [InlineData(0, -1)]
    [InlineData(200, 200)]
    public void AControlThatLeavesTheArea_IsReportedAlone(float x, float y) =>
        Assert.Equal([new LayoutProblem(4, null)], LayoutOverlapChecker.Find([new(4, x, y, 50, 20)], Screen));

    [Fact]
    public void AControlThatFillsTheArea_IsInside() =>
        Assert.Empty(LayoutOverlapChecker.Find([new(0, 0, 0, 100, 100)], Screen));

    [Fact]
    public void AControlWithoutSize_OverlapsNothing() =>
        Assert.Empty(LayoutOverlapChecker.Find([new(0, 0, 0, 50, 20), new(1, 10, 10, 0, 0)], Screen));

    [Fact]
    public void EveryPairIsReportedOnce()
    {
        var problems = LayoutOverlapChecker.Find([new(0, 0, 0, 10, 10), new(1, 5, 5, 10, 10), new(2, 8, 8, 10, 10)], Screen);

        Assert.Equal([new LayoutProblem(0, 1), new LayoutProblem(0, 2), new LayoutProblem(1, 2)], problems);
    }
}
