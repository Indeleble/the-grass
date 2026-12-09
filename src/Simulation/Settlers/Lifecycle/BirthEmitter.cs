using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>The birth part of the daily step (ciclo-de-vida, rule 16).</summary>
public sealed class BirthEmitter(SettlerTable settlers, PregnancyTable pregnancies, Calendar calendar)
{
    /// <summary>
    /// Loses the pregnancies of the mothers who are dead or drawn to die, and sends
    /// <c>lifecycle.give_birth</c> for those that reach their end, by the lower id of each couple. It runs
    /// after the deaths and the conceptions of the same day.
    /// </summary>
    /// <param name="completedSteps">Steps finished, counting the one that closes the day.</param>
    /// <param name="drawnToDie">Those the day drew to die.</param>
    /// <param name="commands">The sink of the life cycle system, after the deaths it already sent.</param>
    public void Run(long completedSteps, IReadOnlyList<SettlerId> drawnToDie, ICommandSink commands)
    {
        ArgumentNullException.ThrowIfNull(drawnToDie);
        ArgumentNullException.ThrowIfNull(commands);
        var counter = ClosingDay.Of(calendar, completedSteps).Counter;
        var lost = new List<SettlerId>();
        var due = new List<(SettlerId Mother, SettlerId Father)>();

        foreach (var mother in pregnancies.Mothers)
        {
            if (!settlers.IsAlive(mother) || drawnToDie.Contains(mother))
            {
                lost.Add(mother);
            }
            else if (pregnancies.TryGet(mother, out var pregnancy) && pregnancy.DueCounter <= counter)
            {
                due.Add((mother, pregnancy.Father));
            }
        }

        // The table cannot change while it is being walked.
        lost.ForEach(pregnancies.Lose);

        // The children get their ids in the order of the couples, not in that of the mothers.
        foreach (var (mother, father) in due.OrderBy(birth => Math.Min(birth.Mother.Value, birth.Father.Value)))
        {
            commands.Emit(new GiveBirthCommand(father, mother, counter));
            pregnancies.RecordBirth(mother, counter);
        }
    }
}
