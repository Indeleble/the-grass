using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Settlers.Needs;
using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>The ages that needs read, from the sheet of each settler and the calendar.</summary>
/// <param name="completedSteps">
/// The steps the loop has finished, read on every call: it is the counter the running phase sees.
/// </param>
public sealed class SettlerAges(SettlerTable settlers, Calendar calendar, Func<long> completedSteps)
    : ISettlerAgeSource
{
    public Ratio AgeYearsOf(SettlerId settler) =>
        SettlerAge.YearsAt(NaturalDays.At(calendar, completedSteps()), settlers.Get(settler).BirthCounter);
}
