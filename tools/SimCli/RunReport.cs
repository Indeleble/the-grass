using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Mods;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Time;

namespace TheGrass.SimCli;

/// <summary>
/// The lines of a run. Two runs of the same build, data and options print the same ones, but for those that
/// start with "timing".
/// </summary>
internal sealed class RunReport(TextWriter output, bool perSystem)
{
    // A universal constant, to write midnight as 24:00.
    private const int SecondsPerDayOfWorld = 24 * 60 * 60;

    public void Header(
        string seed, string dataHash, IReadOnlyList<LoadedMod> mods, IReadOnlyList<string> absentSystems)
    {
        var loaded = mods.OrderBy(mod => mod.Id, StringComparer.Ordinal).Select(mod => $"{mod.Id}@{mod.Version}");
        Line($"seed: {seed} world_seed={WorldSeed.FromText(seed).Value:x16}");
        Line($"data_hash: {dataHash}");
        Line($"mods: {Listed(loaded)}");
        Line($"absent_systems: {Listed(absentSystems)}");
    }

    /// <summary>A line of the header only for a game without its river, so that no one takes it for another.</summary>
    public void River(bool river)
    {
        if (!river)
        {
            Line($"river: off");
        }
    }

    /// <summary>What a repeated recording gave, and each order that did not give what it gave in the game.</summary>
    public void Replay(OrderLogReplay replay, IReadOnlyList<OrderDifference> differences)
    {
        Line($"replay: orders={replay.FedCount} left={replay.LeftCount} without_result={replay.WithoutResultCount} differences={differences.Count}");
        foreach (var (step, sequence, recorded, replayed) in differences)
        {
            var now = replayed is { } result ? Told(result) : "missing";
            Line($"replay_difference: step={step} sequence={sequence} recorded={Told(recorded)} replayed={now}");
        }
    }

    public void ModFailures(IReadOnlyList<ModFailure> failures)
    {
        if (failures.Count == 0)
        {
            Line($"mod_failure: none");
        }

        foreach (var failure in failures)
        {
            Line($"mod_failure: mod={failure.ModId} day={failure.Day}");
        }
    }

    public void Violations(IReadOnlyList<RecordedViolation> violations)
    {
        if (violations.Count == 0)
        {
            Line($"conservation_violation: none");
        }

        foreach (var (step, violation) in violations)
        {
            Line($"conservation_violation: step={step} kind={violation.Kind} resource={violation.Resource}");
        }
    }

    /// <param name="day">Day of the game that the step belongs to, from 1.</param>
    /// <param name="date">Date the step ends at.</param>
    public void Hash(int day, WorldDate date, long step, StateHash hash)
    {
        // Midnight is the end of the day that the step closes, not the start of the next one.
        var second = date.SecondOfDay == 0 ? SecondsPerDayOfWorld : date.SecondOfDay;
        var time = FormattableString.Invariant($"{second / 3_600:00}:{second / 60 % 60:00}");
        Line($"hash day={day} time={time} step={step} total={hash.Total:x16}");
        if (!perSystem)
        {
            return;
        }

        foreach (var system in hash.Systems)
        {
            Line($"system {system.SystemId} {system.Hash:x16}");
        }
    }

    public void Rejections(RejectionCounters counters)
    {
        var entries = counters.Entries();
        if (entries.IsEmpty)
        {
            Line($"rejections: none");
        }

        foreach (var entry in entries)
        {
            Line($"rejections: {entry.CommandTextId} origin={entry.Origin} emitter={entry.Emitter.OrderIndex} count={entry.Count}");
        }
    }

    public void Timing(TimeSpan creation, TimeSpan run, long steps) => Line(
        $"timing create_ms={creation.TotalMilliseconds:F1} total_ms={run.TotalMilliseconds:F1} per_step_us={run.TotalMicroseconds / steps:F2}");

    private static string Told(OrderResult result) =>
        result.Applied ? FormattableString.Invariant($"applied:{result.ResultValue}") : FormattableString.Invariant($"rejected:{result.Reason.Id}");

    private static string Listed(IEnumerable<string> items)
    {
        var joined = string.Join(", ", items);
        return joined.Length == 0 ? "none" : joined;
    }

    private void Line(FormattableString line) => output.WriteLine(line.ToString(CultureInfo.InvariantCulture));
}
