using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Commands;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>The workdays configured by the player, and the schedule each building's staff follows.</summary>
/// <remarks>A request rules from the next day (necesidades, rule 5b): the day in progress keeps its schedule.</remarks>
public sealed class DayScheduleBook(WorkdayDerivation derivation)
{
    // Only looked up and rewritten key by key, never iterated in a way that affects the result.
    private readonly Dictionary<int, Workday> _requested = [];
    private readonly Dictionary<int, DaySchedule> _today = [];
    private readonly DaySchedule _unconfigured = derivation.Derive(derivation.BuildingDefault);

    public void Request(int buildingId, Workday workday) => _requested[buildingId] = workday;

    /// <summary>Called when the day changes: the requested workdays become the schedules of the day.</summary>
    public void StartNewDay()
    {
        foreach (var (buildingId, workday) in _requested)
        {
            _today[buildingId] = derivation.Derive(workday);
        }

        _requested.Clear();
    }

    /// <summary>
    /// The schedule of a settler whose post is in <paramref name="buildingId"/>; null for one without a post,
    /// a child or the camp, who follow the colony schedule. A building not configured follows its default workday.
    /// </summary>
    public DaySchedule ScheduleFor(int? buildingId)
    {
        if (buildingId is null)
        {
            return derivation.ColonySchedule;
        }

        return _today.TryGetValue(buildingId.Value, out var configured) ? configured : _unconfigured;
    }

    /// <summary>The building whose workday a generic follows: the lowest id of its exploitation zone.</summary>
    public static int? FollowedBuilding(IReadOnlyCollection<int> workerBuildingIds) =>
        workerBuildingIds.Count == 0 ? null : workerBuildingIds.Min();
}

/// <summary><c>needs.set_workday</c>: the workday of a building (necesidades, rule 5b).</summary>
public readonly record struct SetWorkdayCommand(int BuildingId, int StartSecond, int EndSecond)
    : ICommand<DayScheduleBook>
{
    public static CommandDeclaration Declaration { get; } =
        new("needs.set_workday", Version: 1, ApplyStage.General, [CommandOrigin.Player, CommandOrigin.Mod]);

    public static string? CheckShape(in SetWorkdayCommand command)
    {
        if (command.BuildingId <= 0)
        {
            return "it names no building";
        }

        return command.StartSecond < 0 || command.EndSecond < 0 ? "a time is before midnight" : null;
    }
}

/// <summary>Why a <see cref="SetWorkdayCommand"/> is rejected.</summary>
public static class WorkdayRejections
{
    public static ReasonCode NotOnWorldStep => new(1);

    public static ReasonCode NoWorkTime => new(2);

    public static ReasonCode ExceedsMaximum => new(3);
}

/// <summary>
/// Applies <see cref="SetWorkdayCommand"/>. The cap of the workday is checked for every origin, so no mod can
/// go above it (CA-99). Whether the building exists is not checked here: a building without posts is accepted.
/// </summary>
public sealed class SetWorkdayHandler(DayScheduleBook book, WorkdayDerivation derivation)
    : ICommandHandler<SetWorkdayCommand>
{
    public CommandResult Validate(in SetWorkdayCommand command, in CommandContext context)
    {
        var reason = derivation.Check(new Workday(command.StartSecond, command.EndSecond)) switch
        {
            WorkdayFlaw.NotOnWorldStep => WorkdayRejections.NotOnWorldStep,
            WorkdayFlaw.NoWorkTime => WorkdayRejections.NoWorkTime,
            WorkdayFlaw.ExceedsMaximum => WorkdayRejections.ExceedsMaximum,
            _ => ReasonCode.None,
        };
        return new CommandResult(reason == ReasonCode.None, reason);
    }

    public long Apply(in SetWorkdayCommand command, in CommandContext context)
    {
        book.Request(command.BuildingId, new Workday(command.StartSecond, command.EndSecond));

        // This command type declares no result value.
        return 0;
    }
}
