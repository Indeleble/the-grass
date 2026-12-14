using TheGrass.Simulation.Loop;

namespace TheGrass.Simulation.Roads;

/// <summary>`roads.daily` (ADR-0014 D3): what changes on the network and its ground at the close of each day.
/// </summary>
public sealed class DailyRoadsProcess(WearLayer wear, MudState mud, Passability passability) : IStepProcess
{
    public ProcessDescriptor Descriptor { get; } = new("roads.daily", StepPhase.Daily, Cadence.DayClose, [], []);

    public void Run(in StepContext context)
    {
        wear.CloseDay();
        mud.CloseDay();
        passability.ApplyDailyCosts(context.Step);
    }
}
