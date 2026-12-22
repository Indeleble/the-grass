using System.Linq;
using TheGrass.Presentation.Tests.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>CA-H018b2b1-3: the text that says why a roads order came back, by reason.</summary>
public class RoadRejectionTextsTests
{
    [Fact]
    public void APartThatCannotBeBuilt_HasItsText() =>
        Assert.Equal("tools.rejected.not_buildable", RoadRejectionTexts.Of(BuildRoadRejections.NotBuildable).Value);

    [Fact]
    public void AnUnknownType_HasItsText() =>
        Assert.Equal("tools.rejected.unknown_type", RoadRejectionTexts.Of(BuildRoadRejections.UnknownType).Value);

    [Fact]
    public void AResultThatChanged_HasItsText() =>
        Assert.Equal("tools.rejected.result_changed", RoadRejectionTexts.Of(RejectionReasons.ResultChanged).Value);

    // An order withdrawn comes back with no reason.
    [Fact]
    public void NoReason_IsAnOrderWithdrawn() =>
        Assert.Equal("tools.rejected.withdrawn", RoadRejectionTexts.Of(ReasonCode.None).Value);

    // A code no one here knows, such as one of a mod.
    [Fact]
    public void AnUnknownCode_HasTheGeneralText() =>
        Assert.Equal("tools.rejected.other", RoadRejectionTexts.Of(new ReasonCode(77)).Value);

    // CA-H018b2b2-2: a plan that comes back says why in the status of the panel.
    [Fact]
    public void TheStatusOfAPlanThatCameBack_IsItsReason()
    {
        var outcome = new ConfirmationOutcome(ConfirmationResult.Returned, 3) { Reason = RejectionReasons.ResultChanged };

        Assert.Equal("tools.rejected.result_changed", RoadRejectionTexts.StatusOf(outcome)?.Value);
    }

    // [PREGUNTA: aplicada la recomendada] A confirmation that sent nothing because the preview changed, was not ready
    // or could not be checked says so; one that sent the order, or that the counts already explain, says nothing.
    [Theory]
    [InlineData(ConfirmationResult.Differs, "tools.status.plan_changed")]
    [InlineData(ConfirmationResult.NotSeen, "tools.status.not_ready")]
    [InlineData(ConfirmationResult.QueryFailed, "tools.status.query_failed")]
    [InlineData(ConfirmationResult.Sent, null)]
    [InlineData(ConfirmationResult.Problems, null)]
    public void TheStatusOfAConfirmation_SaysWhyNothingWasSent(ConfirmationResult result, string? key) =>
        Assert.Equal(key, RoadRejectionTexts.StatusOf(new ConfirmationOutcome(result, 3))?.Value);

    [Fact]
    public void NoOutcome_HasNoStatus() => Assert.Null(RoadRejectionTexts.StatusOf(null));

    // CA-H018b2b2-3: every text the panel and the mark of the queue can ask for exists in both languages.
    [Theory]
    [InlineData("tools.status.queued")]
    [InlineData("tools.status.plan_changed")]
    [InlineData("tools.status.not_ready")]
    [InlineData("tools.mark.queued")]
    [InlineData("tools.rejected.not_buildable")]
    [InlineData("tools.rejected.unknown_type")]
    [InlineData("tools.rejected.result_changed")]
    [InlineData("tools.rejected.withdrawn")]
    [InlineData("tools.rejected.other")]
    public void EveryTextOfTheQueueAndTheRejection_IsInEachLanguage(string key)
    {
        var data = LocaleData.Base();

        foreach (var language in new[] { "en", "es" })
        {
            var text = data.Translated[language].SingleOrDefault(entry => entry.Key == key)?.Text;
            Assert.False(string.IsNullOrWhiteSpace(text), $"'{key}' has no text in '{language}'.");
        }
    }
}
