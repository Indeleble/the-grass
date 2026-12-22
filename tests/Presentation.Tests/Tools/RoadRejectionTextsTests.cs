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
        Assert.Equal("tools.rejected.not_buildable", RoadRejectionTexts.Of(BuildRoadRejections.NotBuildable));

    [Fact]
    public void AnUnknownType_HasItsText() =>
        Assert.Equal("tools.rejected.unknown_type", RoadRejectionTexts.Of(BuildRoadRejections.UnknownType));

    [Fact]
    public void AResultThatChanged_HasItsText() =>
        Assert.Equal("tools.rejected.result_changed", RoadRejectionTexts.Of(RejectionReasons.ResultChanged));

    // An order withdrawn comes back with no reason.
    [Fact]
    public void NoReason_IsAnOrderWithdrawn() =>
        Assert.Equal("tools.rejected.withdrawn", RoadRejectionTexts.Of(ReasonCode.None));

    // A code no one here knows, such as one of a mod.
    [Fact]
    public void AnUnknownCode_HasTheGeneralText() =>
        Assert.Equal("tools.rejected.other", RoadRejectionTexts.Of(new ReasonCode(77)));
}
