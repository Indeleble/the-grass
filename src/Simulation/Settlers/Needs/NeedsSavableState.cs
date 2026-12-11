using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Settlers.Lifecycle;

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

/// <summary>
/// The section of needs in a save, to register for hashing and saving in place of the systems it covers. The
/// thresholds, the schedule and the workday are those of the game, so the saved ones rule over <c>data/</c>; for
/// that, the systems are built here, once the rules are known. Needs and fuels are saved by their text ids.
/// Everything costs O(settlers).
/// </summary>
// [PREGUNTA: aplicada la recomendada — of the rules, only thresholds, schedule, default workday and its maximum are
// kept; the rest (wear, points, durations) follows data/]
public sealed class NeedsSavableState : ISavableState
{
    private const int CurrentVersion = 1;

    private readonly NeedsRules _data;
    private readonly Func<NeedsRules, NeedsParts> _build;
    private NeedsRules? _rules;
    private NeedsParts? _parts;

    /// <param name="fromData">The rules of a new game.</param>
    /// <param name="build">Wires the systems to everything outside needs.</param>
    public NeedsSavableState(NeedsRules fromData, Func<NeedsRules, NeedsParts> build)
    {
        ArgumentNullException.ThrowIfNull(fromData);
        ArgumentNullException.ThrowIfNull(build);
        _data = fromData;
        _build = build;
    }

    public string SystemId => "settlers.needs";

    public int StateVersion => CurrentVersion;

    public NeedsRules Rules => _rules ?? throw NotStarted();

    public NeedsParts Parts => _parts ?? throw NotStarted();

    public void StartNewGame() => Start(_data);

    public void WriteState(ICanonicalWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        SavedNeedsRules.Write(writer, Rules);
        var parts = Parts;
        parts.Workdays.WriteState(writer);
        parts.Levels.WriteState(writer);
        parts.Rest.WriteState(writer);
        parts.Decision.WriteState(writer);
        parts.Sources.WriteState(writer);
        parts.Water.WriteState(writer);
        parts.Shelter.WriteState(writer);
        parts.Death.WriteState(writer);
        parts.Alerts.WriteState(writer);
    }

    // Needs are a few small rows per settler.
    public ISaveSnapshot CaptureForSave(ISnapshotArena arena)
    {
        ArgumentNullException.ThrowIfNull(arena);
        return ByteSnapshot.Of(this, arena);
    }

    /// <summary>Only before a game has started: a load never merges into one.</summary>
    public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context)
    {
        ArgumentNullException.ThrowIfNull(reader);
        this.ThrowIfUnreadable(savedStateVersion, CurrentVersion);
        if (_parts is not null)
        {
            throw new InvalidOperationException("Needs can only be loaded before the game starts.");
        }

        var saved = SavedNeedsRules.Read(reader);
        Start(saved.Over(_data));
        Import(reader, saved);
    }

    public void RebuildDerived(ILoadContext context) => Parts.Workdays.RebuildDerived();

    private static InvalidOperationException NotStarted() =>
        new("No game of needs has been started or loaded.");

    private void Start(NeedsRules rules)
    {
        _rules = rules;
        _parts = _build(rules);
    }

    // In the order of WriteState.
    private void Import(ICanonicalReader reader, SavedNeedsRules saved)
    {
        var needs = saved.NeedMap(Rules.Needs);
        var parts = Parts;
        parts.Workdays.Import(reader);
        parts.Levels.Import(reader, needs);
        parts.Rest.Import(reader);
        parts.Decision.Import(reader, needs);
        parts.Sources.Import(reader, needs, saved.FuelMap(Rules.Needs));
        parts.Water.Import(reader);
        parts.Shelter.Import(reader);
        parts.Death.Import(reader, saved.Select(need => need.LethalExhaustedHours is not null, needs));
        parts.Alerts.Import(
            reader,
            saved.Select(need => need.Kind == NeedKind.Level, needs),
            saved.Select(
                need => need.SourceKind is NeedSourceKind.Water or NeedSourceKind.ResourceTag, needs));
    }
}

/// <summary>From the position of a need or a fuel in the save to its position in this game.</summary>
internal sealed class SavedIdMap(int[] current)
{
    public int this[int saved] => saved >= 0 && saved < current.Length
        ? current[saved]
        : throw new InvalidDataException($"The save names the position {saved}, which it does not declare.");

    public bool Covers(int position) => Array.IndexOf(current, position) >= 0;
}

/// <summary>The part of the rules of a game that is saved.</summary>
internal sealed record SavedNeedsRules(
    IReadOnlyList<SavedNeed> Needs,
    IReadOnlyList<string> FuelIds,
    Ratio WorkdayMaxHours,
    int WorkdayDefaultStartSecond,
    int WorkdayDefaultEndSecond,
    IReadOnlyList<ScheduleSlot> Slots)
{
    public static void Write(ICanonicalWriter writer, NeedsRules rules)
    {
        var needs = rules.Needs;
        writer.WriteCount(needs.Needs.Count);
        foreach (var need in needs.Needs)
        {
            WriteNeed(writer, need);
        }

        writer.WriteCount(needs.Burning.Fuels.Count);
        foreach (var fuel in needs.Burning.Fuels)
        {
            writer.Write(fuel.ResourceId);
        }

        WriteRatio(writer, needs.WorkdayMaxHours);
        writer.Write(needs.WorkdayDefaultStartSecond);
        writer.Write(needs.WorkdayDefaultEndSecond);
        writer.WriteCount(rules.Schedule.Slots.Count);
        foreach (var slot in rules.Schedule.Slots)
        {
            WriteSlot(writer, slot);
        }
    }

    public static SavedNeedsRules Read(ICanonicalReader reader)
    {
        var needs = ReadList(reader, ReadNeed);
        var fuels = ReadList(reader, static from => from.ReadString());
        return new SavedNeedsRules(
            needs, fuels, ReadRatio(reader), reader.ReadInt32(), reader.ReadInt32(), ReadList(reader, ReadSlot));
    }

    /// <returns>The rules of the data with the saved values in their place.</returns>
    public NeedsRules Over(NeedsRules data)
    {
        var needs = data.Needs.Needs.ToArray();
        foreach (var saved in Needs)
        {
            var at = PositionOf(data.Needs, saved);
            needs[at] = needs[at] with
            {
                ServiceThreshold = saved.ServiceThreshold,
                UrgentThreshold = saved.UrgentThreshold,
                ShortageThreshold = saved.ShortageThreshold,
                LethalExhaustedHours = saved.LethalExhaustedHours,
            };
        }

        var definition = data.Needs with
        {
            Needs = needs,
            WorkdayMaxHours = WorkdayMaxHours,
            WorkdayDefaultStartSecond = WorkdayDefaultStartSecond,
            WorkdayDefaultEndSecond = WorkdayDefaultEndSecond,
        };
        return new NeedsRules(definition, new ScheduleDefinition(Slots));
    }

    public SavedIdMap NeedMap(NeedsDefinition current) =>
        new([.. Needs.Select(saved => current.Needs[PositionOf(current, saved)].Id)]);

    public SavedIdMap FuelMap(NeedsDefinition current) => new([.. FuelIds.Select(id => FuelOf(current, id))]);

    /// <returns>The current ids of the saved needs that match, in their saved order.</returns>
    public int[] Select(Func<SavedNeed, bool> matches, SavedIdMap needs) =>
        [.. Enumerable.Range(0, Needs.Count).Where(at => matches(Needs[at])).Select(at => needs[at])];

    private static int PositionOf(NeedsDefinition current, SavedNeed saved)
    {
        for (var at = 0; at < current.Needs.Count; at++)
        {
            var need = current.Needs[at];
            if (string.Equals(need.TextId, saved.TextId, StringComparison.Ordinal))
            {
                return need.Kind == saved.Kind && need.Source.Kind == saved.SourceKind
                    ? at
                    : throw new InvalidDataException($"The need '{saved.TextId}' is no longer of the same kind.");
            }
        }

        throw new InvalidDataException($"The save has the need '{saved.TextId}', which the data does not declare.");
    }

    private static int FuelOf(NeedsDefinition current, string id)
    {
        for (var at = 0; at < current.Burning.Fuels.Count; at++)
        {
            if (string.Equals(current.Burning.Fuels[at].ResourceId, id, StringComparison.Ordinal))
            {
                return at;
            }
        }

        throw new InvalidDataException($"The save has the fuel '{id}', which the data does not declare.");
    }

    private static void WriteNeed(ICanonicalWriter writer, NeedDefinition need)
    {
        writer.Write(need.TextId);
        writer.Write((int)need.Kind);
        writer.Write((int)need.Source.Kind);
        WriteRatio(writer, need.ServiceThreshold);
        WriteRatio(writer, need.UrgentThreshold);
        WriteRatio(writer, need.ShortageThreshold);
        writer.Write(need.LethalExhaustedHours.HasValue);
        WriteRatio(writer, need.LethalExhaustedHours ?? default);
    }

    private static SavedNeed ReadNeed(ICanonicalReader reader)
    {
        var textId = reader.ReadString();
        var kind = (NeedKind)reader.ReadInt32();
        var sourceKind = (NeedSourceKind)reader.ReadInt32();
        var service = ReadRatio(reader);
        var urgent = ReadRatio(reader);
        var shortage = ReadRatio(reader);
        var isLethal = reader.ReadBoolean();
        var lethal = ReadRatio(reader);
        return new SavedNeed(textId, kind, sourceKind, service, urgent, shortage, isLethal ? lethal : null);
    }

    private static void WriteSlot(ICanonicalWriter writer, ScheduleSlot slot)
    {
        writer.Write(slot.TextId);
        writer.Write(slot.StartSecond);
        writer.Write(slot.EndSecond);
        writer.Write((int)slot.Activity);
        writer.WriteCount(slot.Covers.Count);
        foreach (var need in slot.Covers)
        {
            writer.Write(need);
        }
    }

    private static ScheduleSlot ReadSlot(ICanonicalReader reader) => new(
        reader.ReadString(), reader.ReadInt32(), reader.ReadInt32(), (SlotActivity)reader.ReadInt32(),
        ReadList(reader, static from => from.ReadString()));

    private static T[] ReadList<T>(ICanonicalReader reader, Func<ICanonicalReader, T> read)
    {
        var items = new T[reader.ReadCount()];
        for (var at = 0; at < items.Length; at++)
        {
            items[at] = read(reader);
        }

        return items;
    }

    internal static void WriteRatio(ICanonicalWriter writer, Ratio value)
    {
        writer.Write(value.Numerator);
        writer.Write(value.Denominator);
    }

    internal static Ratio ReadRatio(ICanonicalReader reader)
    {
        var numerator = reader.ReadInt64();
        var denominator = reader.ReadInt64();
        return denominator > 0
            ? new Ratio(numerator, denominator)
            : throw new InvalidDataException($"A ratio cannot have the denominator {denominator}.");
    }
}

internal sealed record SavedNeed(
    string TextId,
    NeedKind Kind,
    NeedSourceKind SourceKind,
    Ratio ServiceThreshold,
    Ratio UrgentThreshold,
    Ratio ShortageThreshold,
    Ratio? LethalExhaustedHours);

/// <summary>The way back from the child tables of needs, whose parent is always the settler.</summary>
internal static class SettlerRows
{
    /// <summary>The keys as <see cref="TableExport"/> wrote them, then one row for each.</summary>
    public static (SettlerId Parent, int Order)[] Read<TRow>(
        ICanonicalReader reader, ChildTable<SettlerId, TRow> table, Func<ICanonicalReader, TRow> readRow)
        where TRow : struct
    {
        var keys = TableImport.ReadChildKeys<SettlerId>(reader);
        foreach (var (settler, order) in keys)
        {
            table.Insert(settler, order, readRow(reader));
        }

        return keys;
    }
}
