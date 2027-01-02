using System;
using System.IO;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Roads;

/// <summary>When walking makes a path and when it is forgotten (roads rule 7 and F4).</summary>
/// <param name="DecayPerDay">`use_decay_per_day`, per game day: the calendar factor does not scale it.</param>
/// <param name="CreationUse">`path_creation_use`, in thousandths of a traversal.</param>
/// <param name="ErasureUse">`path_erasure_use`, in thousandths of a traversal.</param>
/// <param name="VisibleMinDepthMm">`visible_min_depth_m`, owned by hydrology.</param>
public readonly record struct PathWearRule(Ratio DecayPerDay, long CreationUse, long ErasureUse, int VisibleMinDepthMm)
{
    /// <summary>Use is held as a whole number of thousandths of a traversal.</summary>
    public const int UnitsPerTraversal = 1_000;

    /// <param name="creationUse">In traversals, as data/ holds it.</param>
    /// <param name="erasureUse">In traversals, as data/ holds it.</param>
    public static PathWearRule From(Ratio decayPerDay, double creationUse, double erasureUse, int visibleMinDepthMm) =>
        new(decayPerDay, Units(creationUse), Units(erasureUse), visibleMinDepthMm);

    /// <summary>A path appears above the creation use and is erased below the erasure use.</summary>
    public bool HasPath(long use, bool hadPath) => hadPath ? use >= ErasureUse : use > CreationUse;

    private static long Units(double traversals) =>
        checked((long)Math.Round(traversals * UnitsPerTraversal, MidpointRounding.AwayFromZero));
}

/// <summary>The water on a site, as the wear reads it.</summary>
public interface IWearWater
{
    int DepthMm(CellIndex cell);
}

/// <summary>
/// The wear of the ground, one entry per cell walked on (ADR-0014). It knows nothing of roads: the ground under one
/// wears too, and shows its path when the road is gone.
/// </summary>
public sealed class WearLayer(PathWearRule rule, IWearWater water) : ISavableState
{
    private readonly CellSites<Site> _sites = new();

    public string SystemId => "roads.wear";

    public int SiteCount => _sites.Count;

    public bool HasPath(CellIndex cell) => _sites.TryGet(cell.Value, out var site) && site.HasPath;

    /// <summary>The use as of the last close of day.</summary>
    public long UseThousandths(CellIndex cell) => _sites.TryGet(cell.Value, out var site) ? site.Use : 0;

    /// <summary>A settler has entered the cell. It counts at the close of the day, unless water shows on it.
    /// </summary>
    public void AddTraversal(CellIndex cell)
    {
        if (water.DepthMm(cell) >= rule.VisibleMinDepthMm)
        {
            return;
        }

        var site = SiteAt(cell);
        _sites.Set(site with { Traversals = checked(site.Traversals + 1) });
    }

    /// <summary>Puts a site as it was held, without counting anything.</summary>
    public void Restore(CellIndex cell, long useThousandths, bool hasPath) =>
        _sites.Set(SiteAt(cell) with { Use = useThousandths, HasPath = hasPath });

    /// <summary>
    /// The daily change of F4: the use is partly forgotten, then the traversals of the day are added. A site with
    /// nothing left leaves the layer. It does not depend on the order of the sites and allocates nothing.
    /// </summary>
    public void CloseDay() =>
        _sites.Sweep(this, static (wear, site) => wear.AtDayClose(site), static site => site.Use != 0);

    public void WriteState(ICanonicalWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        var sorted = _sites.InCellOrder();
        writer.WriteCount(sorted.Length);
        foreach (var site in sorted)
        {
            writer.Write(site.Cell);
            writer.Write(site.Use);
            writer.Write(site.Traversals);
            writer.Write(site.HasPath);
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
        _sites.ReplaceAll(sites);
    }

    // The rows are filled by the import: nothing is left to rebuild.
    public void RebuildDerived(ILoadContext context)
    {
    }

    private static Site[] ReadSites(ICanonicalReader reader)
    {
        var sites = new Site[reader.ReadCount()];
        var previous = -1;
        for (var row = 0; row < sites.Length; row++)
        {
            var site = new Site(reader.ReadInt32(), reader.ReadInt64(), reader.ReadInt32(), reader.ReadBoolean());
            if (site.Cell <= previous || site.Use < 0 || site.Traversals < 0)
            {
                throw new InvalidDataException(
                    $"The wear cannot be loaded: the site of cell {site.Cell} is out of order or negative.");
            }

            sites[row] = site;
            previous = site.Cell;
        }

        return sites;
    }

    private Site AtDayClose(Site site)
    {
        var use = checked(site.Use - Forgotten(site.Use)
            + ((long)site.Traversals * PathWearRule.UnitsPerTraversal));

        return new(site.Cell, use, 0, rule.HasPath(use, site.HasPath));
    }

    // To the nearest, halves up, and at least one unit: a small use would otherwise stay for ever.
    private long Forgotten(long use)
    {
        if (use == 0)
        {
            return 0;
        }

        var share = (Int128)use * rule.DecayPerDay.Numerator;
        var nearest = (share + (rule.DecayPerDay.Denominator / 2)) / rule.DecayPerDay.Denominator;

        return Math.Max(1, checked((long)nearest));
    }

    // The site of a cell nobody has walked on is empty, and is not held until it is set.
    private Site SiteAt(CellIndex cell) =>
        _sites.TryGet(cell.Value, out var site) ? site : new(cell.Value, 0, 0, false);

    private readonly record struct Site(int Cell, long Use, int Traversals, bool HasPath) : ICellSite;
}
