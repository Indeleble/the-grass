using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Roads;

namespace TheGrass.Presentation.Tools;

/// <summary>The key of the text that says why a roads order came back (tools rule 8, ADR-0027).</summary>
public static class RoadRejectionTexts
{
    /// <returns>The key of a reason of <c>roads.build</c>; withdrawn for no reason, as an order withdrawn comes back
    /// with none; the general one for a code this tool does not know, such as one of a mod.</returns>
    public static string Of(ReasonCode reason)
    {
        if (reason == ReasonCode.None)
        {
            return "tools.rejected.withdrawn";
        }

        if (reason == BuildRoadRejections.NotBuildable)
        {
            return "tools.rejected.not_buildable";
        }

        if (reason == BuildRoadRejections.UnknownType)
        {
            return "tools.rejected.unknown_type";
        }

        return reason == RejectionReasons.ResultChanged ? "tools.rejected.result_changed" : "tools.rejected.other";
    }

    /// <returns>The key of what the status of the panel says of the last confirmation; null if nothing.</returns>
    public static string? StatusOf(ConfirmationOutcome? outcome) => outcome is null ? null : string.Empty;
}
