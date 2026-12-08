using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>The day of the game that a daily step closes.</summary>
internal readonly record struct ClosingDay(long Number, Ratio Counter, Ratio NaturalDays)
{
    public static ClosingDay Of(Calendar calendar, long completedSteps) => throw new NotImplementedException();
}

/// <summary>The daily step of the life cycle.</summary>
public sealed class LifecycleDailyProcess
{
    public LifecycleDailyProcess(SettlerTable settlers, Calendar calendar, DeathRisk risk, DailyDeathRoll roll)
    {
    }

    public static ProcessDescriptor Descriptor => throw new NotImplementedException();

    public IReadOnlyList<SettlerId> Run(long completedSteps, ICommandSink commands) =>
        throw new NotImplementedException();
}
