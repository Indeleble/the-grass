using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>
/// The level of each need of each settler. The rows of the dead are kept, so that their levels stay as they were:
/// only the living are stepped.
/// </summary>
public sealed class NeedLevels(NeedsDefinition needs) : INeedLevelSource, IHashableState
{
    // One row per settler and need, in the order of the need ids; conditions have one too, so that the span of a
    // settler can be indexed by need id.
    private readonly ChildTable<SettlerId, Ratio> _levels = new();

    public string SystemId => "settlers.needs.levels";

    /// <summary>A settler that arrives, founder or newborn, with every need at the initial level.</summary>
    public void Add(SettlerId settler)
    {
        foreach (var need in needs.Needs)
        {
            _levels.Insert(settler, need.Id, needs.InitialLevel);
        }
    }

    /// <returns>The levels by need id, to be read or written in place; empty for a settler never added.</returns>
    public Span<Ratio> LevelsOf(SettlerId settler) => _levels.RowsOf(settler);

    ReadOnlySpan<Ratio> INeedLevelSource.LevelsOf(SettlerId settler) => LevelsOf(settler);

    // A need the data adds to a game that did not have it starts at the initial level.
    internal void Import(ICanonicalReader reader, SavedIdMap savedNeeds)
    {
        var keys = TableImport.ReadChildKeys<SettlerId>(reader);
        foreach (var (settler, saved) in keys)
        {
            _levels.Insert(settler, savedNeeds[saved], SavedNeedsRules.ReadRatio(reader));
        }

        foreach (var need in needs.Needs)
        {
            if (!savedNeeds.Covers(need.Id))
            {
                AddToLoaded(need.Id, keys);
            }
        }
    }

    private void AddToLoaded(int needId, (SettlerId Parent, int Order)[] keys)
    {
        var previous = default(SettlerId);
        foreach (var (settler, _) in keys)
        {
            if (settler != previous)
            {
                _levels.Insert(settler, needId, needs.InitialLevel);
                previous = settler;
            }
        }
    }

    public void WriteState(ICanonicalWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        TableExport.WriteRows(writer, _levels);
        foreach (var level in _levels.Rows)
        {
            writer.Write(level.Numerator);
            writer.Write(level.Denominator);
        }
    }
}
