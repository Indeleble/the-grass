using System;

namespace TheGrass.Simulation.Commands;

public readonly record struct CommandKey(
    long Step, ApplyStage Stage, int InstantMs, CommandOrigin Origin, EmitterId Emitter, long Sequence)
    : IComparable<CommandKey>
{
    public int CompareTo(CommandKey other) => throw new NotImplementedException();

    public static bool operator <(CommandKey left, CommandKey right) => left.CompareTo(right) < 0;

    public static bool operator >(CommandKey left, CommandKey right) => left.CompareTo(right) > 0;

    public static bool operator <=(CommandKey left, CommandKey right) => left.CompareTo(right) <= 0;

    public static bool operator >=(CommandKey left, CommandKey right) => left.CompareTo(right) >= 0;
}
