using System;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>The rules of a game that its save keeps (necesidades, case 15).</summary>
public sealed record NeedsRules(NeedsDefinition Needs, ScheduleDefinition Schedule);

/// <summary>The systems of needs that hold state, all built on the same rules.</summary>
public sealed record NeedsParts(
    NeedLevels Levels,
    ExhaustedRest Rest,
    ServiceDecision Decision,
    SourceSelection Sources,
    WaterExtraction Water,
    ShelterAssignment Shelter,
    DeprivationDeath Death,
    NeedAlerts Alerts,
    DayScheduleBook Workdays);

/// <summary>The section of needs in a save.</summary>
public sealed class NeedsSavableState : ISavableState
{
    public NeedsSavableState(NeedsRules fromData, Func<NeedsRules, NeedsParts> build)
    {
    }

    public string SystemId => throw new NotImplementedException();

    public int StateVersion => throw new NotImplementedException();

    public NeedsRules Rules => throw new NotImplementedException();

    public NeedsParts Parts => throw new NotImplementedException();

    public void StartNewGame() => throw new NotImplementedException();

    public void WriteState(ICanonicalWriter writer) => throw new NotImplementedException();

    public ISaveSnapshot CaptureForSave(ISnapshotArena arena) => throw new NotImplementedException();

    public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context) =>
        throw new NotImplementedException();

    public void RebuildDerived(ILoadContext context) => throw new NotImplementedException();
}
