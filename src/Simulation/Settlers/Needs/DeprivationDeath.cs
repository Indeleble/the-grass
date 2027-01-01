using System;
using System.Collections.Generic;
using System.IO;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>
/// Counts the steps each settler spends exhausted of each lethal need and sends <c>lifecycle.die</c> once, in the
/// first step that goes past the lethal hours (necesidades, rule 19). Only exhausted settlers are kept.
/// </summary>
public sealed class DeprivationDeath : IHashableState, IDeathEvents
{
    private readonly NeedStates _states;
    private readonly LethalNeed[] _lethal;

    // The rows of a settler are in the order of _lethal.
    private readonly ChildTable<SettlerId, long> _exhaustedSteps = new();

    /// <param name="needs">The needs and their lethal hours, which are data.</param>
    /// <param name="stepHours">The hours of a step of the world (dt_h), exact.</param>
    public DeprivationDeath(NeedsDefinition needs, Ratio stepHours)
    {
        ArgumentNullException.ThrowIfNull(needs);
        _states = new NeedStates(needs);
        var lethal = new List<LethalNeed>();
        foreach (var need in needs.Needs)
        {
            if (need.LethalExhaustedHours is { } hours)
            {
                lethal.Add(new LethalNeed(need.Id, DeathCauses.CodeOf(CauseOf(need)), FirstStepPast(hours, stepHours)));
            }
        }

        _lethal = [.. lethal];
    }

    public string SystemId => "settlers.needs.exhaustion";

    /// <summary>One step of a living settler, after the wear of its levels; once per settler and step.</summary>
    /// <param name="settler">The settler.</param>
    /// <param name="levels">The level of each need, by need id.</param>
    /// <param name="commands">The sink of the needs system.</param>
    public void Run(SettlerId settler, ReadOnlySpan<Ratio> levels, ICommandSink commands)
    {
        ArgumentNullException.ThrowIfNull(commands);
        if (!IsExhaustedOfALethalNeed(levels))
        {
            Forget(settler);
            return;
        }

        var steps = StepsOf(settler);
        int? cause = null;
        for (var row = 0; row < _lethal.Length; row++)
        {
            var need = _lethal[row];
            steps[row] = IsExhausted(need, levels) ? steps[row] + 1 : 0;

            // Two needs due at once send one death, for the one declared first.
            if (steps[row] == need.DeathStep)
            {
                cause ??= need.CauseCode;
            }
        }

        if (cause is { } code)
        {
            commands.Emit(new DieCommand(settler, code));
        }
    }

    /// <summary>Its death has been sent and not applied yet.</summary>
    public bool IsDying(SettlerId settler)
    {
        var steps = _exhaustedSteps.RowsOf(settler);
        for (var row = 0; row < steps.Length; row++)
        {
            if (steps[row] >= _lethal[row].DeathStep)
            {
                return true;
            }
        }

        return false;
    }

    public void SettlerDied(SettlerId settler) => Forget(settler);

    public void WriteState(ICanonicalWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        TableExport.WriteRows(writer, _exhaustedSteps);
        writer.WriteBlock<long>(_exhaustedSteps.Rows);
    }

    /// <param name="reader">The saved rows.</param>
    /// <param name="savedLethalNeeds">The need of each row of a settler in the save, by its current id.</param>
    internal void Import(ICanonicalReader reader, int[] savedLethalNeeds)
    {
        var keys = TableImport.ReadChildKeys<SettlerId>(reader);
        foreach (var (settler, saved) in keys)
        {
            var need = saved < savedLethalNeeds.Length ? savedLethalNeeds[saved] : -1;
            var row = Array.FindIndex(_lethal, lethal => lethal.NeedId == need);
            if (row < 0)
            {
                throw new InvalidDataException($"The save counts a death of row {saved}, of no lethal need.");
            }

            _exhaustedSteps.Insert(settler, row, reader.ReadInt64());
        }
    }

    /// <returns>Whether a need of this id can be lethal: the content rejects the others on load.</returns>
    public static bool HasCauseOfDeath(string needId) => CauseFor(needId) is not null;

    private static string CauseOf(NeedDefinition need) => CauseFor(need.TextId)
        ?? throw new ArgumentException($"Need '{need.TextId}' is lethal but has no cause of death.");

    // The causes are a closed set of the life cycle, so a lethal need of a mod has none to give yet.
    private static string? CauseFor(string needId) => needId switch
    {
        "water" => DeathCauses.WaterDeprivation,
        "food" => DeathCauses.FoodDeprivation,
        "warmth" => DeathCauses.HeatDeprivation,
        _ => null,
    };

    // "More than" the lethal hours: the first whole step past them.
    private static long FirstStepPast(Ratio hours, Ratio stepHours)
    {
        var steps = RatioMath.Divide(hours, stepHours);
        return (steps.Numerator / steps.Denominator) + 1;
    }

    private bool IsExhausted(LethalNeed need, ReadOnlySpan<Ratio> levels) =>
        _states.StateOf(need.NeedId, levels[need.NeedId]) == NeedState.Exhausted;

    private bool IsExhaustedOfALethalNeed(ReadOnlySpan<Ratio> levels)
    {
        foreach (var need in _lethal)
        {
            if (IsExhausted(need, levels))
            {
                return true;
            }
        }

        return false;
    }

    // Most settlers have no rows, and removing none from the table still moves the rows after them.
    private void Forget(SettlerId settler)
    {
        if (!_exhaustedSteps.RowsOf(settler).IsEmpty)
        {
            _exhaustedSteps.RemoveParent(settler);
        }
    }

    private Span<long> StepsOf(SettlerId settler)
    {
        if (_exhaustedSteps.RowsOf(settler).IsEmpty)
        {
            for (var row = 0; row < _lethal.Length; row++)
            {
                _exhaustedSteps.Insert(settler, row, 0);
            }
        }

        return _exhaustedSteps.RowsOf(settler);
    }

    private readonly record struct LethalNeed(int NeedId, int CauseCode, long DeathStep);
}
