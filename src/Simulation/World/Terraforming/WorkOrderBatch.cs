using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>One order of a batch: its area and the walls drawn with it.</summary>
public readonly record struct WorkOrderPart(
    ImmutableArray<TargetCell> Area, ImmutableArray<WallLine> Walls = default)
{
    public ImmutableArray<WallLine> Walls { get; init; } = Walls.IsDefault ? [] : Walls;
}

/// <summary>The batch an order was confirmed with; the default value is none.</summary>
public readonly record struct BatchId(long Value);

/// <summary>What the orders of a batch ask of each other (terraforming, rule 10): each one has to be buildable
/// and no two share a cell. The batters are not worked out again for the cells they share: the batch is
/// rejected.</summary>
internal static class WorkOrderBatch
{
    // Commit groups are numbered by work order, and those of the roads take the upper half (bit 62): the groups
    // of the batches take the bit below. A technical value, never reached by either count.
    private const long BatchCommitGroups = 1L << 61;

    internal static long CommitGroupOf(BatchId batch) => BatchCommitGroups | batch.Value;

    /// <summary>The first part is the order of the command itself.</summary>
    internal static IEnumerable<WorkOrderPart> PartsOf(in ConfirmWorkOrderCommand command) =>
        command.Batch.Insert(0, new WorkOrderPart(command.Area, command.Walls));

    /// <summary>What each part is, in the order of the parts. A first pass evaluates each one alone; the second
    /// evaluates it again with the walls the others plan as standing ones, for the batters and the support.
    /// The plan of a wall depends on its own area only, so the second pass cannot change what the others
    /// plan and one is enough.</summary>
    internal static List<WorkOrderEvaluation> EvaluateAll(
        WorkOrderValidation validation, IEnumerable<WorkOrderPart> parts)
    {
        WorkOrderPart[] all = [.. parts];
        List<WorkOrderEvaluation> alone =
        [
            .. all.Select(part => validation.Evaluate(part.Area.AsSpan(), part.Walls)),
        ];
        // A part that cannot be built alone rejects the batch whatever the others do, and plans no walls.
        if (alone.Any(part => !part.IsBuildable))
        {
            return alone;
        }

        return [.. all.Select((part, index) => WithOthers(validation, part, WallsOfOthers(alone, index), alone[index]))];
    }

    private static WorkOrderEvaluation WithOthers(
        WorkOrderValidation validation, WorkOrderPart part, StandingWall[] ofOthers, WorkOrderEvaluation alone) =>
        ofOthers.Length == 0
            ? alone
            : validation.Evaluate(part.Area.AsSpan(), part.Walls, ofOthers);

    private static StandingWall[] WallsOfOthers(List<WorkOrderEvaluation> alone, int part) =>
    [
        .. alone.Where((_, index) => index != part)
            .SelectMany(evaluation => WorkOrderValidation.Sections(evaluation.Walls)),
    ];

    internal static ReasonCode Check(IReadOnlyList<WorkOrderEvaluation> parts)
    {
        foreach (var part in parts)
        {
            if (!part.IsBuildable)
            {
                return part.Reason;
            }
        }

        return Overlap(parts) ? WorkOrderRejections.OverlapsWorkOrder : ReasonCode.None;
    }

    private static bool Overlap(IReadOnlyList<WorkOrderEvaluation> parts)
    {
        var taken = new HashSet<CellIndex>();
        return parts.Any(part => part.Footprint.Any(cell => !taken.Add(cell)));
    }
}
