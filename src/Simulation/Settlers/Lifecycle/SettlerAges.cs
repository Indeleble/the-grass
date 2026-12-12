using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Settlers.Needs;
using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Settlers.Lifecycle;

public sealed class SettlerAges(SettlerTable settlers, Calendar calendar, Func<long> completedSteps) : ISettlerAgeSource
{
    public Ratio AgeYearsOf(SettlerId settler) =>
        throw new NotImplementedException($"{settlers} {calendar} {completedSteps}");
}
