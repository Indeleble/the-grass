using System;
using System.Collections.Generic;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>The birth part of the daily step (ciclo-de-vida, rule 16).</summary>
public sealed class BirthEmitter(SettlerTable settlers, PregnancyTable pregnancies, Calendar calendar)
{
    public void Run(long completedSteps, IReadOnlyList<SettlerId> drawnToDie, ICommandSink commands) =>
        throw new NotImplementedException($"{settlers.Count} {pregnancies.SystemId} {calendar.Factor}");
}
