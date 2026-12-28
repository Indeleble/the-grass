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

    public ImmutableArray<ExcavationShape> Shapes { get; init; } = [];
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
        command.Batch.Insert(0, new WorkOrderPart(command.Area, command.Walls) { Shapes = command.Shapes });

    /// <summary>What each part is, in the order of the parts, with the walls the others plan counted as standing
    /// ones, for the batters and the support. The walls are planned before any part is judged: one may be
    /// buildable only against the wall of another. The plan of a wall depends on its own area only.</summary>
    internal static List<WorkOrderEvaluation> EvaluateAll(
        WorkOrderValidation validation, IEnumerable<WorkOrderPart> parts)
    {
        WorkOrderPart[] all = [.. parts];
        StandingWall[][] planned =
        [
            .. all.Select(part => validation.PlannedSectionsOf(part.Area.AsSpan(), part.Walls)),
        ];

        return
        [
            .. all.Select((part, index) =>
                validation.Evaluate(part.Area.AsSpan(), part.Walls, WallsOfOthers(planned, index))),
        ];
    }

    private static StandingWall[] WallsOfOthers(StandingWall[][] planned, int part) =>
        [.. planned.Where((_, index) => index != part).SelectMany(sections => sections)];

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
