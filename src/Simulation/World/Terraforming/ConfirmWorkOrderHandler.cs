using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>Applies <see cref="ConfirmWorkOrderCommand"/>; the result value is the id of the new order, or of the
/// first of the batch. A batch is confirmed whole or not at all. With a fingerprint, a result other than the one
/// seen rejects it as <see cref="RejectionReasons.ResultChanged"/> (ADR-0003 D7).</summary>
public sealed class ConfirmWorkOrderHandler(WorkOrderValidation validation, WorkOrders orders)
    : ICommandHandler<ConfirmWorkOrderCommand>
{
    public CommandResult Validate(in ConfirmWorkOrderCommand command, in CommandContext context)
    {
        var evaluations = EvaluateAll(command);

        // Before the reasons: what can no longer be built has also changed.
        var reason = IsAsSeen(command, evaluations)
            ? WorkOrderBatch.Check(evaluations)
            : RejectionReasons.ResultChanged;
        return new CommandResult(reason == ReasonCode.None, reason);
    }

    private bool IsAsSeen(in ConfirmWorkOrderCommand command, List<WorkOrderEvaluation> evaluations) =>
        !command.Fingerprint.IsValid
        || command.Fingerprint.Matches(
            WorkOrderFingerprint.Of(evaluations, validation.Terrain, validation.Substrates));

    // Evaluated again rather than kept from Validate: nothing changes between the two.
    public long Apply(in ConfirmWorkOrderCommand command, in CommandContext context)
    {
        WorkOrderPart[] parts = [.. WorkOrderBatch.PartsOf(command)];
        WorkOrderId[] created =
        [
            .. WorkOrderBatch.EvaluateAll(validation, parts).Select((evaluation, at) => orders.Create(
                [.. evaluation.Segments], [.. evaluation.Footprint], [.. evaluation.Walls],
                shapes: parts[at].Shapes)),
        ];
        if (created.Length > 1)
        {
            orders.JoinBatch(created);
        }

        return created[0].Value;
    }

    private List<WorkOrderEvaluation> EvaluateAll(in ConfirmWorkOrderCommand command) =>
        WorkOrderBatch.EvaluateAll(validation, WorkOrderBatch.PartsOf(command));
}
