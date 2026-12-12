using System;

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
}

/// <summary>The transition table of a segment.</summary>
public static class SegmentTransitions
{
    /// <param name="isClosing">A batter that closes a cancelled order.</param>
    public static bool IsAllowed(SegmentState from, SegmentState to, SegmentTask task, bool isClosing) =>
        throw new NotImplementedException();
}
