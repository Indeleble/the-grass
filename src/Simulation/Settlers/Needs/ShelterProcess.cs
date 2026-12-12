using System;
using System.Collections.Generic;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>
/// <c>needs.shelter</c>: the daily close of needs. Dwellings are assigned (necesidades, rule 16) and the
/// workdays requested today become those of the next day (rule 5b).
/// </summary>
/// <param name="parts">Read on every run: they are only built when a game starts or is loaded.</param>
/// <param name="dying">Those drawn to die by <c>lifecycle.daily</c> in this same step.</param>
public sealed class ShelterProcess(
    SettlerTable settlers, Func<NeedsParts> parts, Func<IReadOnlyList<SettlerId>> dying) : IStepProcess
{
    public ProcessDescriptor Descriptor => ShelterAssignment.Descriptor;

    public void Run(in StepContext context)
    {
        var game = parts();
        game.Shelter.Run(settlers.LivingIds, dying());

        // After the assignment: what was requested today rules from the step that follows this close.
        game.Workdays.StartNewDay();
    }
}
