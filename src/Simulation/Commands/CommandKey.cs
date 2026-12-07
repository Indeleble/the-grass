using System;

namespace TheGrass.Simulation.Commands;

/// <summary>
/// The total order in which commands apply, which depends only on where each one comes from and never on the
/// order of arrival (ADR-0003 D4). It checks no range, which is the emission's job, and its default value is
/// the first key possible.
/// </summary>
public readonly record struct CommandKey(
    long Step, ApplyStage Stage, int InstantMs, CommandOrigin Origin, EmitterId Emitter, long Sequence)
    : IComparable<CommandKey>
{
    public int CompareTo(CommandKey other)
    {
        // The order of these comparisons is the contract. The instant goes before the origin because it is world
        // time, which rules over who sends.
        var order = Step.CompareTo(other.Step);
        if (order == 0)
        {
            order = ((byte)Stage).CompareTo((byte)other.Stage);
        }

        if (order == 0)
        {
            order = InstantMs.CompareTo(other.InstantMs);
        }

        if (order == 0)
        {
            order = ((byte)Origin).CompareTo((byte)other.Origin);
        }

        if (order == 0)
        {
            order = Emitter.OrderIndex.CompareTo(other.Emitter.OrderIndex);
        }

        return order != 0 ? order : Sequence.CompareTo(other.Sequence);
    }

    public static bool operator <(CommandKey left, CommandKey right) => left.CompareTo(right) < 0;

    public static bool operator >(CommandKey left, CommandKey right) => left.CompareTo(right) > 0;

    public static bool operator <=(CommandKey left, CommandKey right) => left.CompareTo(right) <= 0;

    public static bool operator >=(CommandKey left, CommandKey right) => left.CompareTo(right) >= 0;
}
