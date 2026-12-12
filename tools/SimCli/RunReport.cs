using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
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

    public void Header(string seed, string dataHash)
    {
        Line($"seed: {seed} world_seed={WorldSeed.FromText(seed).Value:x16}");
        Line($"data_hash: {dataHash}");

        // Until mods are loaded (ADR-0021), the list is always empty.
        Line($"mods: none");
    }

    public void Header(
        string seed, string dataHash, IReadOnlyList<LoadedMod> mods, IReadOnlyList<string> absentSystems) =>
        throw new NotImplementedException();

    public void ModFailures(IReadOnlyList<ModFailure> failures) => throw new NotImplementedException();

    public void Violations(IReadOnlyList<RecordedViolation> violations) => throw new NotImplementedException();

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

    public void Timing(TimeSpan elapsed, long steps) =>
        Line($"timing total_ms={elapsed.TotalMilliseconds:F1} per_step_us={elapsed.TotalMicroseconds / steps:F2}");

    private void Line(FormattableString line) => output.WriteLine(line.ToString(CultureInfo.InvariantCulture));
}
