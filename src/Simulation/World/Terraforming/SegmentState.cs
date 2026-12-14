namespace TheGrass.Simulation.World.Terraforming;

/// <summary>The states of a segment ("States and transitions" of terraforming).</summary>
public enum SegmentState : byte
{
    Pending,
    WaitingForEarth,
    WaitingForMaterial,
    InProgress,
    Underwater,
    Finished,
    Cancelled,
}

/// <summary>What a segment does.</summary>
public enum SegmentTask : byte
{
    Cut,
    Fill,
    Wall,
    Emptying,
    Relocation,

    /// <summary>Takes down the section of a wall: its cell and its crown tell which.</summary>
    Demolition,
}

/// <summary>The transition table of a segment.</summary>
public static class SegmentTransitions
{
    /// <param name="isClosing">A batter that closes a cancelled order.</param>
    public static bool IsAllowed(SegmentState from, SegmentState to, SegmentTask task, bool isClosing) => to switch
    {
        SegmentState.Pending => from is SegmentState.WaitingForEarth
            or SegmentState.WaitingForMaterial or SegmentState.Underwater,

        // A closing batter reserves its earth when it is ordered (rule 12).
        SegmentState.WaitingForEarth => from == SegmentState.Pending && task == SegmentTask.Fill && !isClosing,
        SegmentState.WaitingForMaterial => from == SegmentState.Pending && task == SegmentTask.Wall,
        SegmentState.InProgress => from == SegmentState.Pending,

        // Under water nothing is dug or carried away, but it can be filled and walled (rule 14).
        SegmentState.Underwater => from is SegmentState.Pending or SegmentState.InProgress
            && task is SegmentTask.Cut or SegmentTask.Emptying or SegmentTask.Relocation,
        SegmentState.Finished => from == SegmentState.InProgress,

        // What is finished stays, but for a wall with nothing done at its sides (rule 12).
        SegmentState.Cancelled => from != SegmentState.Cancelled
            && (from != SegmentState.Finished || task == SegmentTask.Wall),
        _ => false,
    };
}
