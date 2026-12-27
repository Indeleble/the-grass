using TheGrass.Presentation.Text;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Roads;

namespace TheGrass.Presentation.Tools;

/// <summary>The key of the text that says why a roads order came back (tools rule 8, ADR-0027).</summary>
public static class RoadRejectionTexts
{
    private static readonly TextKey Withdrawn = new("tools.rejected.withdrawn");
    private static readonly TextKey NotBuildable = new("tools.rejected.not_buildable");
    private static readonly TextKey UnknownType = new("tools.rejected.unknown_type");
    private static readonly TextKey ResultChanged = new("tools.rejected.result_changed");
    private static readonly TextKey Other = new("tools.rejected.other");
    private static readonly TextKey EraseNoSuchTarget = new("tools.rejected.erase.no_such_target");
    private static readonly TextKey EraseNotEditable = new("tools.rejected.erase.not_editable");
    private static readonly TextKey PlanChanged = new("tools.status.plan_changed");
    private static readonly TextKey NotReady = new("tools.status.not_ready");
    private static readonly TextKey QueryFailed = new("tools.status.query_failed");

    /// <returns>The key of a reason of <c>roads.build</c>; withdrawn for no reason, as an order withdrawn comes back
    /// with none; the general one for a code this tool does not know, such as one of a mod.</returns>
    public static TextKey Of(ReasonCode reason)
    {
        if (reason == BuildRoadRejections.NotBuildable)
        {
            return NotBuildable;
        }

        return reason == BuildRoadRejections.UnknownType ? UnknownType : OfAnyOrder(reason);
    }

    /// <returns>The key of a reason of an order that erases roads (<c>roads.delete_segment</c>,
    /// <c>roads.delete_segments</c> and <c>roads.dismantle</c>), whose codes have the numbers of those of
    /// <c>roads.build</c>; withdrawn and the general one as in <see cref="Of"/>.</returns>
    public static TextKey OfErase(ReasonCode reason)
    {
        if (reason == EditRoadRejections.NoSuchTarget)
        {
            return EraseNoSuchTarget;
        }

        return reason == EditRoadRejections.NotEditable ? EraseNotEditable : OfAnyOrder(reason);
    }

    // The reasons that mean the same whatever the order.
    private static TextKey OfAnyOrder(ReasonCode reason)
    {
        if (reason == ReasonCode.None)
        {
            return Withdrawn;
        }

        return reason == RejectionReasons.ResultChanged ? ResultChanged : Other;
    }

    /// <returns>The key of what the status of the panel says of the last confirmation; null if nothing.</returns>
    /// <remarks>[PREGUNTA: aplicada la recomendada] A confirmation that sent nothing because the preview changed, was
    /// not ready or could not be checked says so; one that was sent, or that the counts of problems explain, says
    /// nothing.</remarks>
    public static TextKey? StatusOf(ConfirmationOutcome? outcome) => outcome?.Result switch
    {
        ConfirmationResult.Returned => Of(outcome.Reason),
        ConfirmationResult.Differs => PlanChanged,
        ConfirmationResult.NotSeen => NotReady,
        ConfirmationResult.QueryFailed => QueryFailed,
        _ => null,
    };
}
