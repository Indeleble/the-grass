using System;
using System.Collections.Generic;
using System.IO;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Roads;

/// <summary>When a site turns to mud and for how long (roads rule 8 and F1).</summary>
/// <param name="ExcessThresholdUm">`mud_excess_mm`, in micrometres.</param>
/// <param name="DryingDays">`mud_drying_days_world`, in game days: the calendar factor does not scale them.</param>
public readonly record struct MudRule(int ExcessThresholdUm, int DryingDays)
{
    private const int MicrometresPerMm = 1_000;

    /// <param name="excessMm">In millimetres, as data/ holds it.</param>
    public static MudRule From(double excessMm, int dryingDays) =>
        new(checked((int)Math.Round(excessMm * MicrometresPerMm, MidpointRounding.AwayFromZero)), dryingDays);
}

/// <summary>The water a cell could not absorb on a day (hydrology F2).</summary>
public readonly record struct CellExcess(CellIndex Cell, int Micrometres);

/// <summary>The excess of the day that closes, not of the one before (ADR-0013 D2).</summary>
public interface IDayExcess
{
    /// <summary>Only the cells with excess, in any order.</summary>
    ReadOnlySpan<CellExcess> OfClosingDay();
}

/// <summary>What the mud rule asks of a cell.</summary>
/// <param name="IsMudSubstrate">Silt or clay.</param>
public readonly record struct MudGround(bool IsDirtRoad, bool IsMudSubstrate, bool IsFootbridge);

public interface IMudGround
{
    MudGround At(CellIndex cell);
}

/// <summary>The muddy sites and the days each one still needs to dry (roads rule 8).</summary>
public sealed class MudState(MudRule rule, IMudGround ground, IDayExcess excess) : ISavableState
{
    private readonly List<Site> _sites = [];

    // Cell to row in _sites; only looked up, never iterated.
    private readonly Dictionary<int, int> _rows = [];

    public string SystemId => "roads.mud";

    public int SiteCount => _sites.Count;

    public bool IsMuddy(CellIndex cell) => _rows.ContainsKey(cell.Value);

    /// <summary>
    /// The daily change: every muddy site dries by a day, and those the water of this day exceeds start again. It
    /// costs the muddy sites plus the cells with excess, and does not depend on their order.
    /// </summary>
    public void CloseDay()
    {
        DryOneDay();
        foreach (var (cell, micrometres) in excess.OfClosingDay())
        {
            if (micrometres > rule.ExcessThresholdUm && TurnsToMud(ground.At(cell)))
            {
                Soak(cell.Value);
            }
        }
    }

    public void WriteState(ICanonicalWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        var sorted = _sites.ToArray();
        Array.Sort(sorted, static (left, right) => left.Cell.CompareTo(right.Cell));
        writer.WriteCount(sorted.Length);
        foreach (var site in sorted)
        {
            writer.Write(site.Cell);
            writer.Write(site.DaysLeft);
        }
    }

    public int StateVersion => 1;

    public ISaveSnapshot CaptureForSave(ISnapshotArena arena) => ByteSnapshot.Of(this, arena);

    public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context)
    {
        ArgumentNullException.ThrowIfNull(reader);
        this.ThrowIfUnreadable(savedStateVersion, oldestReadable: 1);
        var sites = ReadSites(reader);

        // Last, so that a load that fails changes nothing.
        _sites.Clear();
        _rows.Clear();
        foreach (var site in sites)
        {
            _rows.Add(site.Cell, _sites.Count);
            _sites.Add(site);
        }
    }

    // The rows are filled by the import: nothing is left to rebuild.
    public void RebuildDerived(ILoadContext context)
    {
    }

    // A site with no days left has already left the state.
    private static Site[] ReadSites(ICanonicalReader reader)
    {
        var sites = new Site[reader.ReadCount()];
        var previous = -1;
        for (var row = 0; row < sites.Length; row++)
        {
            var site = new Site(reader.ReadInt32(), reader.ReadInt32());
            if (site.Cell <= previous || site.DaysLeft <= 0)
            {
                throw new InvalidDataException(
                    $"The mud cannot be loaded: the site of cell {site.Cell} is out of order or has no days left.");
            }

            sites[row] = site;
            previous = site.Cell;
        }

        return sites;
    }

    private static bool TurnsToMud(MudGround ground) =>
        !ground.IsFootbridge && (ground.IsDirtRoad || ground.IsMudSubstrate);

    private void DryOneDay()
    {
        var kept = 0;
        for (var row = 0; row < _sites.Count; row++)
        {
            var site = _sites[row] with { DaysLeft = _sites[row].DaysLeft - 1 };
            if (site.DaysLeft <= 0)
            {
                _rows.Remove(site.Cell);
                continue;
            }

            _sites[kept] = site;
            _rows[site.Cell] = kept;
            kept++;
        }

        _sites.RemoveRange(kept, _sites.Count - kept);
    }

    private void Soak(int cell)
    {
        var site = new Site(cell, rule.DryingDays);
        if (_rows.TryGetValue(cell, out var row))
        {
            _sites[row] = site;
            return;
        }

        _rows.Add(cell, _sites.Count);
        _sites.Add(site);
    }

    private readonly record struct Site(int Cell, int DaysLeft);
}
