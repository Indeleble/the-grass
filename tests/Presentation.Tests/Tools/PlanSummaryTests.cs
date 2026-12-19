using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Preview;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

// CA-H018b1a-1: the panel reads a neutral summary of the answer of the preview.
public class PlanSummaryTests
{
    private const string PlanId = "plan";
    private const long Version = 3;
    private const long Step = 7;

    [Fact]
    public void Of_ASuccessfulAnswer_CountsNotBuildableAsProblemsAndReasonedBuildableAsWarnings()
    {
        var evaluation = new PlanEvaluation();
        evaluation.AddPart(PlanPartClass.Buildable);
        evaluation.AddPart(PlanPartClass.Buildable, new PlanReason("a_note"));
        evaluation.AddPart(PlanPartClass.Adjusted, new PlanReason("adjusted"));
        evaluation.AddPart(PlanPartClass.NotBuildable, new PlanReason("blocked"));
        evaluation.AddPart(PlanPartClass.NotBuildable, new PlanReason("blocked"));

        var summary = PlanSummary.Of(PreviewResult.Success(PlanId, Version, Step, evaluation));

        Assert.Equal(2, summary.Problems);
        Assert.Equal(1, summary.Warnings);
        Assert.False(summary.QueryFailed);
    }

    // Rule 3 of the spec: "adjusted" and "buildable with a warning" are different states; only the second warns.
    [Fact]
    public void Of_APathOfThreeAdjustedParts_ShowsNoWarnings()
    {
        var evaluation = new PlanEvaluation();
        evaluation.AddPart(PlanPartClass.Adjusted, new PlanReason("adjusted"));
        evaluation.AddPart(PlanPartClass.Adjusted, new PlanReason("adjusted"));
        evaluation.AddPart(PlanPartClass.Adjusted, new PlanReason("adjusted"));

        var summary = PlanSummary.Of(PreviewResult.Success(PlanId, Version, Step, evaluation));

        Assert.Equal(0, summary.Warnings);
        Assert.Equal(0, summary.Problems);
    }

    [Fact]
    public void Of_ASuccessfulAnswer_GivesOneCostLinePerItemInTheOrderOfTheEvaluation()
    {
        var evaluation = new PlanEvaluation();
        evaluation.AddCost("work", 500);
        evaluation.AddCost("wood", 20);
        evaluation.AddCost("work", 250);

        var summary = PlanSummary.Of(PreviewResult.Success(PlanId, Version, Step, evaluation));

        Assert.Equal([new CostLine("wood", 20), new CostLine("work", 750)], summary.Costs);
    }

    [Fact]
    public void Of_AFailedQuery_HasNoCountsOrCosts_AndSaysItFailed()
    {
        var summary = PlanSummary.Of(PreviewResult.Failure(PlanId, Version, Step, "no capture"));

        Assert.True(summary.QueryFailed);
        Assert.Equal(0, summary.Problems);
        Assert.Equal(0, summary.Warnings);
        Assert.Empty(summary.Costs);
    }

    [Fact]
    public void Of_APlanWithNothingToSay_IsAnEmptySuccessfulSummary()
    {
        var summary = PlanSummary.Of(PreviewResult.Success(PlanId, Version, Step, new PlanEvaluation()));

        Assert.Equal(0, summary.Problems);
        Assert.Equal(0, summary.Warnings);
        Assert.False(summary.QueryFailed);
        Assert.Empty(summary.Costs);
    }
}
