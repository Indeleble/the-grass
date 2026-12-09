using System;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>The interval of a building's workday, meal break included; the times are seconds of the world day.</summary>
public readonly record struct Workday(int StartSecond, int EndSecond);

/// <summary>Why a workday cannot be configured.</summary>
public enum WorkdayFlaw
{
    None,
    NotOnWorldStep,
    NoWorkTime,
    ExceedsMaximum,
}

/// <summary>Derives the slots of a settler with a post from the default schedule (necesidades, rule 5b). Pure.</summary>
public sealed class WorkdayDerivation
{
    public WorkdayDerivation(ScheduleDefinition schedule, NeedsDefinition needs, int worldStepSeconds)
    {
    }

    public Workday BuildingDefault => throw new NotImplementedException();

    public DaySchedule ColonySchedule => throw new NotImplementedException();

    public WorkdayFlaw Check(Workday workday) => throw new NotImplementedException();

    public int WorkSeconds(Workday workday) => throw new NotImplementedException();

    public DaySchedule Derive(Workday workday) => throw new NotImplementedException();
}
