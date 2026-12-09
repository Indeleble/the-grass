using System;
using System.Collections.Generic;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>The workdays configured by the player, and the schedule each building's staff follows.</summary>
public sealed class DayScheduleBook(WorkdayDerivation derivation)
{
    public void Request(int buildingId, Workday workday) => throw new NotImplementedException(derivation.ToString());

    public void StartNewDay() => throw new NotImplementedException();

    public DaySchedule ScheduleFor(int? buildingId) => throw new NotImplementedException();

    public static int? FollowedBuilding(IReadOnlyCollection<int> workerBuildingIds) =>
        throw new NotImplementedException();
}

/// <summary><c>needs.set_workday</c>: the workday of a building (necesidades, rule 5b).</summary>
public readonly record struct SetWorkdayCommand(int BuildingId, int StartSecond, int EndSecond)
    : ICommand<DayScheduleBook>
{
    public static CommandDeclaration Declaration { get; } =
        new("needs.set_workday", Version: 1, ApplyStage.General, [CommandOrigin.Player, CommandOrigin.Mod]);

    public static string? CheckShape(in SetWorkdayCommand command) => throw new NotImplementedException();
}

/// <summary>Why a <see cref="SetWorkdayCommand"/> is rejected.</summary>
public static class WorkdayRejections
{
    public static ReasonCode NotOnWorldStep => new(1);

    public static ReasonCode NoWorkTime => new(2);

    public static ReasonCode ExceedsMaximum => new(3);
}

/// <summary>Applies <see cref="SetWorkdayCommand"/>: the new workday rules from the next day.</summary>
public sealed class SetWorkdayHandler(DayScheduleBook book, WorkdayDerivation derivation)
    : ICommandHandler<SetWorkdayCommand>
{
    public CommandResult Validate(in SetWorkdayCommand command, in CommandContext context) =>
        throw new NotImplementedException(derivation.ToString());

    public long Apply(in SetWorkdayCommand command, in CommandContext context) =>
        throw new NotImplementedException(book.ToString());
}
