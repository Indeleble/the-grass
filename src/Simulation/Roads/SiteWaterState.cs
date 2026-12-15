using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Roads;

/// <summary>The sites, outside footbridges, that the water holds impassable (roads rule 8). It is saved: it
/// cannot be worked out from the water of the moment, because of the hysteresis.</summary>
public sealed class SiteWaterState : IHashableState
{
    /// <summary>Note of a plan: water too deep to cross on a section of the plan today. Parameters: the section
    /// of the plan and the depth in mm. It is data, not a reason.</summary>
    public const string ImpassableNowNote = "impassable_now";

    // Ascending, so that exporting and listing need no sort.
    private readonly SortedSet<int> _impassable = [];
    private readonly List<CellIndex> _changed = [];

    public string SystemId => "roads.site_water";

    public int Count => _impassable.Count;

    /// <summary>The sites that went from one band to the other in the reading of this step, ascending. Empty
    /// in the steps without a reading or without a change.</summary>
    public ReadOnlySpan<CellIndex> ChangedThisStep => CollectionsMarshal.AsSpan(_changed);

    public bool IsImpassable(CellIndex cell) => _impassable.Contains(cell.Value);

    public void WriteState(ICanonicalWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteCount(_impassable.Count);
        foreach (var cell in _impassable)
        {
            writer.Write(cell);
        }
    }

    internal void BeginStep() => _changed.Clear();

    /// <summary>The sites that are impassable now, ascending; a copy, because the caller changes them.</summary>
    internal CellIndex[] Impassable() => [.. _impassable.Select(cell => new CellIndex(cell))];

    internal void Block(CellIndex cell)
    {
        if (_impassable.Add(cell.Value))
        {
            _changed.Add(cell);
        }
    }

    internal void Reopen(CellIndex cell)
    {
        if (_impassable.Remove(cell.Value))
        {
            _changed.Add(cell);
        }
    }
}
