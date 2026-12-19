using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>Earth laid on a cell of a fill; the layers of a cell are listed from the bottom up.</summary>
public readonly record struct FillLayer(CellIndex Cell, byte Substrate, bool HasSoil, int Units);

/// <summary>What a fill has reserved of one lot of a storage.</summary>
/// <param name="Cut">The cut that kept it for its order; the default value for earth that was free.</param>
public readonly record struct EarthSource(SiteId Site, LotVariant Variant, long Quantity, SegmentId Cut = default);

/// <summary>The earth reserved for a fill segment: what each cell gets and where it comes from. The default value
/// is a segment without any.</summary>
public readonly record struct EarthReservation(
    ImmutableArray<FillLayer> Layers, ImmutableArray<EarthSource> Sources)
{
    public bool IsNone => Layers.IsDefault;
}

/// <summary>Which earth of which stockpile a fill takes, and which material a wall takes and from where
/// (terraforming, rules 4 and 9).</summary>
public sealed class EarthReservations(
    Stockpiles stockpiles, StockpilePlacement placement, ExcavatedMaterials materials,
    TerraformingParameters parameters)
{
    private const long CubicCentimetresPerUnit = Outcrops.CubicCentimetresPerUnit;

    private readonly int _topLayerUnits =
        (int)Math.Round(parameters.TopLayerThicknessM * Elevation.UnitsPerMetre);

    // An amount of one lot: for earth in units of thickness over a cell, for a wall in the amount of the lot, with
    // no substrate nor soil to tell.
    private readonly record struct Candidate(
        SiteId Site, LotVariant Variant, byte Substrate, bool HasSoil, long Units, SegmentId Cut = default)
    {
        // For earth: what each cut keeps of the lot, in cubic centimetres (the default cut for free earth).
        public ImmutableArray<EarthSource> Pieces { get; init; } = [];

        // Where in the pieces, in cubic centimetres, the units of this candidate start.
        public long Offset { get; init; }
    }

    internal ExcavatedMaterials Materials => materials;

    internal TerraformingParameters Parameters => parameters;

    /// <summary>Reserves the whole fill or nothing, which is null.</summary>
    /// <param name="fill">What each cell still has to rise, by ascending cell.</param>
    /// <param name="group">The order of the fill.</param>
    /// <param name="committed">What the cuts of the order keep, by ascending cut: it goes before the stockpiles.
    /// </param>
    public EarthReservation? Reserve(
        IReadOnlyList<CellThickness> fill, IStorageSites storage, CommitGroupId group,
        IReadOnlyList<EarthSource> committed)
    {
        ArgumentNullException.ThrowIfNull(fill);
        ArgumentNullException.ThrowIfNull(storage);
        ArgumentNullException.ThrowIfNull(committed);
        var soilNeed = fill.Sum(cell => (long)Math.Min(cell.Units, _topLayerUnits));
        var bareNeed = fill.Sum(cell => (long)cell.Units) - soilNeed;
        var candidates = fill.Count == 0
            ? []
            : CandidatesFor(placement.CentreOf([.. fill.Select(cell => cell.Cell)]), storage, committed);
        var soilHave = candidates.Where(one => one.HasSoil).Sum(one => one.Units);
        var bareHave = candidates.Where(one => !one.HasSoil).Sum(one => one.Units);
        if (soilHave + bareHave < soilNeed + bareNeed)
        {
            return null;
        }

        // Each kind serves its own demand first and only then completes the other.
        var soilForTop = Math.Min(soilHave, soilNeed);
        var bareForBottom = Math.Min(bareHave, bareNeed);
        var soil = Draw(candidates.Where(one => one.HasSoil), soilForTop + bareNeed - bareForBottom);
        var bare = Draw(candidates.Where(one => !one.HasSoil), bareForBottom + soilNeed - soilForTop);
        var sources = Merged(soil.Concat(bare).SelectMany(SourcesOf));
        SetAside(sources, storage, group);
        return new EarthReservation(Lay(fill, new Heap(soil), new Heap(bare), soilForTop, bareForBottom), sources);
    }

    /// <summary>The earth a fill could reserve now, in cubic centimetres: whole units of the stockpiles that are
    /// sources (never a wet one), including what the cuts of its order keep in them.</summary>
    public long AvailableEarthCm3(IStorageSites storage, IReadOnlyList<EarthSource> committed)
    {
        ArgumentNullException.ThrowIfNull(storage);
        ArgumentNullException.ThrowIfNull(committed);
        // The origin only orders the sources, so it does not change the sum.
        return CandidatesFor((0, 0), storage, committed).Sum(one => one.Units) * CubicCentimetresPerUnit;
    }

    /// <summary>Reserves the whole material of a wall segment or nothing, which is null. It takes what its order
    /// keeps, then the stockpiles nearest first and only then the other storages of the colony, never a wet
    /// stockpile (rule 9).</summary>
    public EarthReservation? ReserveWall(
        in WallNeed need, IStorageSites storage, CommitGroupId group, IReadOnlyList<EarthSource> committed)
    {
        ArgumentNullException.ThrowIfNull(storage);
        ArgumentNullException.ThrowIfNull(committed);
        var resource = materials.Resources.IdOf(need.ResourceId);
        var drawn = Draw(WallCandidates(need.Cell, resource, storage, committed), need.Quantity);
        if (drawn.Sum(one => one.Units) < need.Quantity)
        {
            return null;
        }

        var sources = drawn.Select(one => new EarthSource(one.Site, one.Variant, one.Units, one.Cut))
            .ToImmutableArray();
        SetAside(sources, storage, group);
        return new EarthReservation([], sources);
    }

    private static void SetAside(ImmutableArray<EarthSource> sources, IStorageSites storage, CommitGroupId group)
    {
        foreach (var source in sources)
        {
            if (source.Cut == default)
            {
                storage.Reserve(source.Site, source.Variant, source.Quantity);
            }
            else
            {
                storage.Reserve(source.Site, source.Variant, source.Quantity, group);
            }
        }
    }

    // In the order of rule 9: what the order keeps, the stockpiles and the other storages of the colony.
    private IEnumerable<Candidate> WallCandidates(
        CellIndex cell, int resource, IStorageSites storage, IReadOnlyList<EarthSource> committed)
    {
        var usable = placement.SourcesNear(placement.CentreOf([cell])).Select(SiteOf).ToList();
        foreach (var kept in committed.Where(kept => kept.Variant.ResourceId == resource && usable.Contains(kept.Site)))
        {
            yield return new Candidate(kept.Site, kept.Variant, 0, false, kept.Quantity, kept.Cut);
        }

        var everyStockpile = stockpiles.Ids.Select(SiteOf).ToHashSet();
        var lots = storage.ReservableLotsOf(resource);
        var inStockpiles = usable.SelectMany(site => lots.Where(lot => lot.Site == site));

        // [PREGUNTA: aplicada la recomendada — the other storages have no position here: by ascending site]
        foreach (var (site, variant) in inStockpiles.Concat(lots.Where(lot => !everyStockpile.Contains(lot.Site))))
        {
            yield return new Candidate(site, variant, 0, false, storage.ReservableAt(site, variant));
        }
    }

    // What the order keeps, then the free earth of the nearest stockpile first; inside one, by substrate. Neither
    // comes from a wet stockpile, which is not a source.
    private List<Candidate> CandidatesFor(
        (long X, long Z) centre, IStorageSites storage, IReadOnlyList<EarthSource> committed)
    {
        var earth = materials.EarthId;
        var sources = placement.SourcesNear(centre)
            .Select(id => (Lots: stockpiles.LotsOf(id), Site: SiteOf(id)))
            .ToList();
        var candidates = KeptCandidates(committed, sources, earth, storage);
        foreach (var (lots, site) in sources)
        {
            candidates.AddRange(lots
                .Where(lot => lot.Variant.ResourceId == earth)
                .Select(lot => CandidateOf(site, lot, storage.ReservableAt(site, lot.Variant)))
                .Where(one => one.Units > 0)
                .OrderBy(one => one.Substrate)
                .ThenBy(one => one.Variant));
        }

        return candidates;
    }

    // What the cuts keep stays in the order of the cuts. The units of a lot are counted on the running sum, not cut
    // by cut, so that two halves make a whole one: a cut gets the units its piece completes. Then, for each lot, the
    // unit that its free rest completes together with the committed rest (the free rest keeps its own place).
    private List<Candidate> KeptCandidates(
        IReadOnlyList<EarthSource> committed,
        List<(IReadOnlyList<Lot> Lots, SiteId Site)> sources,
        int earth,
        IStorageSites storage)
    {
        var kept = committed.Where(one => one.Variant.ResourceId == earth).ToList();
        var candidates = new List<Candidate>();
        var sums = new Dictionary<(SiteId, LotVariant), long>();
        // A map's enumeration order is not a contract: the order of first appearance is kept apart.
        var firstSeen = new List<(SiteId, LotVariant)>();
        foreach (var piece in kept)
        {
            var lot = LotOf(sources, piece);
            if (lot is null)
            {
                continue;
            }

            var key = (piece.Site, piece.Variant);
            if (!sums.ContainsKey(key))
            {
                firstSeen.Add(key);
            }

            var before = sums.GetValueOrDefault(key);
            var after = before + piece.Quantity;
            sums[key] = after;
            var units = (after / CubicCentimetresPerUnit) - (before / CubicCentimetresPerUnit);
            if (units > 0)
            {
                candidates.Add(CandidateOf(piece.Site, lot, 0) with
                {
                    Units = units,
                    Offset = before / CubicCentimetresPerUnit * CubicCentimetresPerUnit,
                    Pieces = [.. kept.Where(one => (one.Site, one.Variant) == key)],
                });
            }
        }

        foreach (var (site, variant) in firstSeen)
        {
            var sum = sums[(site, variant)];
            var free = storage.ReservableAt(site, variant);
            var completed = ((sum + free) / CubicCentimetresPerUnit)
                - (sum / CubicCentimetresPerUnit) - (free / CubicCentimetresPerUnit);
            if (completed > 0)
            {
                var lot = LotOf(sources, new EarthSource(site, variant, 0))!;
                candidates.Add(CandidateOf(site, lot, 0) with
                {
                    Units = completed,
                    Offset = sum / CubicCentimetresPerUnit * CubicCentimetresPerUnit,
                    Pieces =
                    [
                        .. kept.Where(one => (one.Site, one.Variant) == (site, variant)),
                        new EarthSource(site, variant, free),
                    ],
                });
            }
        }

        return candidates;
    }

    private static Lot? LotOf(List<(IReadOnlyList<Lot> Lots, SiteId Site)> sources, EarthSource piece)
    {
        foreach (var (lots, site) in sources.Where(source => source.Site == piece.Site))
        {
            foreach (var lot in lots.Where(lot => lot.Variant == piece.Variant))
            {
                return lot;
            }
        }

        return null;
    }

    // The units drawn of a candidate, in cubic centimetres, taken from its pieces in order after its offset.
    private static IEnumerable<EarthSource> SourcesOf(Candidate drawn)
    {
        var left = drawn.Units * CubicCentimetresPerUnit;
        var skip = drawn.Offset;
        foreach (var piece in drawn.Pieces)
        {
            if (left == 0)
            {
                yield break;
            }

            if (skip >= piece.Quantity)
            {
                skip -= piece.Quantity;
                continue;
            }

            var taken = Math.Min(left, piece.Quantity - skip);
            yield return piece with { Quantity = taken };
            skip = 0;
            left -= taken;
        }
    }

    // Consecutive sources of one lot and one cut are one.
    private static ImmutableArray<EarthSource> Merged(IEnumerable<EarthSource> sources)
    {
        var merged = new List<EarthSource>();
        foreach (var source in sources)
        {
            if (merged.Count > 0 && merged[^1] is var last
                && (last.Site, last.Variant, last.Cut) == (source.Site, source.Variant, source.Cut))
            {
                merged[^1] = last with { Quantity = last.Quantity + source.Quantity };
            }
            else
            {
                merged.Add(source);
            }
        }

        return [.. merged];
    }

    private SiteId SiteOf(StockpileId id)
    {
        stockpiles.TryGet(id, out var stockpile);
        return stockpile.Site;
    }

    private Candidate CandidateOf(SiteId site, Lot lot, long quantity)
    {
        var values = lot.DiscreteValues().ToDictionary(value => value.Attribute, value => value.Value);
        var substrate = materials.SubstrateIds.TakeWhile(id => id != values["substrate"]).Count();
        return new Candidate(
            site,
            lot.Variant,
            checked((byte)substrate),
            values["soil"] == "with",
            quantity / CubicCentimetresPerUnit)
        {
            Pieces = [new EarthSource(site, lot.Variant, quantity)],
        };
    }

    private static List<Candidate> Draw(IEnumerable<Candidate> candidates, long units)
    {
        var drawn = new List<Candidate>();
        foreach (var candidate in candidates)
        {
            if (units == 0)
            {
                break;
            }

            var taken = Math.Min(units, candidate.Units);
            drawn.Add(candidate with { Units = taken });
            units -= taken;
        }

        return drawn;
    }

    // The top of each cell asks for earth with soil and the rest for earth without; soil always goes above.
    private ImmutableArray<FillLayer> Lay(
        IReadOnlyList<CellThickness> fill, Heap soil, Heap bare, long soilForTop, long bareForBottom)
    {
        var layers = ImmutableArray.CreateBuilder<FillLayer>();
        foreach (var (cell, units) in fill)
        {
            var top = Math.Min(units, _topLayerUnits);
            var topSoil = (int)Math.Min(top, soilForTop);
            var bottomBare = (int)Math.Min(units - top, bareForBottom);
            soilForTop -= topSoil;
            bareForBottom -= bottomBare;
            bare.LayOn(cell, bottomBare, layers);
            soil.LayOn(cell, units - top - bottomBare, layers);
            bare.LayOn(cell, top - topSoil, layers);
            soil.LayOn(cell, topSoil, layers);
        }

        return layers.ToImmutable();
    }

    // What was drawn of one kind of earth, laid by substrate.
    private sealed class Heap(IEnumerable<Candidate> drawn)
    {
        private readonly Queue<Candidate> _left = new(drawn.OrderBy(one => one.Substrate));
        private long _usedOfFirst;

        public void LayOn(CellIndex cell, int units, ImmutableArray<FillLayer>.Builder layers)
        {
            while (units > 0)
            {
                var first = _left.Peek();
                var taken = (int)Math.Min(units, first.Units - _usedOfFirst);
                layers.Add(new FillLayer(cell, first.Substrate, first.HasSoil, taken));
                units -= taken;
                _usedOfFirst += taken;
                if (_usedOfFirst == first.Units)
                {
                    _left.Dequeue();
                    _usedOfFirst = 0;
                }
            }
        }
    }
}
