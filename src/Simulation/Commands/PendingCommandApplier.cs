using System;
using System.Linq;

namespace TheGrass.Simulation.Commands;

/// <summary>
/// Applies the pending commands without a step. Only the creation of a game does it (ADR-0024 D2); an architecture
/// test keeps it so.
/// </summary>
internal static class PendingCommandApplier
{
    // Technical bound, not a design value: a chain of commands longer than this is a loop between handlers.
    private const int MaxRounds = 64;

    /// <summary>
    /// Applies, round after round, what is pending and what its handlers send. The outcomes of a round are gone
    /// with the next one, so <paramref name="afterRound"/> is where they are read. False, leaving the rest unapplied,
    /// after a round with a rejection or once <see cref="MaxRounds"/> are not enough.
    /// </summary>
    public static bool Apply(CommandQueue queue, long step, Action afterRound)
    {
        var rejected = RejectedSoFar(queue);
        for (var round = 0; round < MaxRounds && queue.HasPending; round++)
        {
            queue.ApplyWithoutAStep(step);
            afterRound();
            if (RejectedSoFar(queue) != rejected)
            {
                return false;
            }
        }

        return !queue.HasPending;
    }

    private static long RejectedSoFar(CommandQueue queue) => queue.Rejections.Entries().Sum(entry => entry.Count);
}
