using System;

namespace TheGrass.Simulation.Commands;

/// <summary>
/// Applies the pending commands without a step. Only the creation of a game does it (ADR-0024 D2); an architecture
/// test keeps it so.
/// </summary>
internal static class PendingCommandApplier
{
    public static bool Apply(CommandQueue queue, long step, Action afterRound) =>
        throw new NotImplementedException();
}
