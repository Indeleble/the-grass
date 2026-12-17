using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>What the soil system says the earth of a cut carries, in thousandths.</summary>
public readonly record struct SoilValues(long OrganicMatterThousandths, long PhThousandths);

/// <summary>The soil values of the excavated earth; only earth with soil carries them.</summary>
public interface IExcavatedSoil
{
    SoilValues ValuesOf(ReadOnlyMemory<CellThickness> cut, byte substrate);
}

/// <summary>The search of the free cell nearest to a point, ties by the lower cell.</summary>
public interface INearestFreeCell
{
    bool TryFind(long xMm, long zMm, Func<CellIndex, bool> isFree, out CellIndex cell);
}

/// <summary>What keeps an automatic stockpile off a cell and terraforming does not know of (CA-29a, CA-24i).
/// A player may place one on either.</summary>
public interface IAutomaticStockpileGround
{
    bool IsRoadOrWetPile(CellIndex cell);
}

/// <summary>What the excavated materials become in resources.</summary>
/// <param name="Substrates">In the order the substrate numbers of the grid point into, as
/// <paramref name="SubstrateIds"/>.</param>
public sealed record ExcavatedMaterials(
    IContentTable<ResourceDefinition> Resources,
    IReadOnlyList<Substrate> Substrates,
    IReadOnlyList<string> SubstrateIds,
    IExcavatedSoil Soil)
{
    // Text ids of the catalogue of resources, which the behaviour of an excavation names.
    public const string Earth = "earth";
    public const string Stone = "stone";

    public int EarthId => Resources.IdOf(Earth);

    public int StoneId => Resources.IdOf(Stone);
}

/// <summary>What is asked about the ground to make a new stockpile.</summary>
public sealed record SurplusGround(
    INearestFreeCell Search, IAutomaticStockpileGround Ground, IStockpileWater Water);

/// <summary>What a cut took out of the ground.</summary>
public readonly record struct Excavated(
    ReadOnlyMemory<CellThickness> Cut, ImmutableArray<MaterialVolume> Volumes);

/// <summary>What the order of a cut still asks for of what it digs, in cubic centimetres: earth for its fills and
/// stone for its walls.</summary>
public readonly record struct EarthClaim(CommitGroupId Group, SegmentId Cut, long Wanted, long WantedStone);

/// <summary>Where a cut left its material: the edits that close the stockpiles that received it, and what of it was
/// born committed.</summary>
public readonly record struct SurplusDeposit(
    IReadOnlyList<TerrainEdit> Closures, ImmutableArray<EarthSource> Committed);

/// <summary>What an order will need to leave its earth, asked before it is confirmed (D53).</summary>
public interface ISurplusForecast
{
    /// <summary>How many automatic stockpiles each cut of an order would make if it were confirmed now.</summary>
    /// <param name="cuts">The volume of each cut in cubic centimetres, in the order they are worked.</param>
    /// <param name="footprint">The cells of the order: a stockpile on them will not receive.</param>
    IReadOnlyList<int> AutomaticsFor(IReadOnlyList<long> cuts, IReadOnlyList<CellIndex> footprint);
}

/// <summary>Puts what is excavated in the stockpiles, making automatic ones for what fits in none (rule 5).
/// </summary>
public sealed class StockpileSurplus(
    Stockpiles stockpiles, StockpilePlacement placement, ExcavatedMaterials materials, SurplusGround ground)
    : ISurplusForecast
{
    internal ExcavatedMaterials Materials => materials;

    // The storage comes with each call: only command handlers may be given write access.

    /// <summary>Leaves all of it; what the claim asks for is committed as it arrives, without ever being
    /// free.</summary>
    public SurplusDeposit Deposit(in Excavated excavated, IStorageSites storage, in EarthClaim claim)
    {
        ArgumentNullException.ThrowIfNull(storage);

        // Every cell may be at its target already, and then there is no centre to speak of.
        if (excavated.Volumes.IsEmpty)
        {
            return new SurplusDeposit([], []);
        }

        var origin = placement.CentreOf([.. excavated.Cut.ToArray().Select(change => change.Cell)]);
        var filled = new SortedSet<StockpileId>();
        var claiming = new Claiming(claim, materials);
        foreach (var volume in excavated.Volumes)
        {
            foreach (var (target, quantity) in Spread(volume.Volume.CubicCentimetres, origin, storage))
            {
                stockpiles.TryGet(target, out var stockpile);
                var lot = LotOf(volume, excavated.Cut, quantity);
                storage.Enter(stockpile.Site, lot);
                claiming.Take(stockpile.Site, lot, storage);
                filled.Add(target);
            }
        }

        return new SurplusDeposit([.. filled.Select(stockpiles.OccupancyOf)], claiming.Committed);
    }

    /// <summary>Leaves in the stockpiles the material of what is taken down in a cell.</summary>
    /// <returns>The edits that close the stockpiles that received it.</returns>
    public IReadOnlyList<TerrainEdit> Recover(
        string resourceId, long quantity, CellIndex from, IStorageSites storage)
    {
        ArgumentNullException.ThrowIfNull(storage);
        var filled = new SortedSet<StockpileId>();
        foreach (var (target, share) in Spread(quantity, placement.CentreOf([from]), storage))
        {
            stockpiles.TryGet(target, out var stockpile);
            storage.Enter(stockpile.Site, Lot.Create(materials.Resources, resourceId, share));
            filled.Add(target);
        }

        return [.. filled.Select(stockpiles.OccupancyOf)];
    }

    // The stockpiles that take an amount and how much each, the nearest first. Lazy on purpose: the room of the
    // next one is only known once the share before it is in.
    private IEnumerable<(StockpileId Target, long Quantity)> Spread(
        long amount, (long X, long Z) origin, IStorageSites storage)
    {
        var left = amount;
        while (left > 0)
        {
            var (target, room) = TargetFor(origin, storage);
            var quantity = Math.Min(left, room);
            yield return (target, quantity);
            left -= quantity;
        }
    }

    // Commits what arrives until the claim is met.
    private sealed class Claiming(EarthClaim claim, ExcavatedMaterials materials)
    {
        private readonly ImmutableArray<EarthSource>.Builder _committed = ImmutableArray.CreateBuilder<EarthSource>();
        private long _earth = claim.Wanted;
        private long _stone = claim.WantedStone;

        public ImmutableArray<EarthSource> Committed => _committed.ToImmutable();

        public void Take(SiteId site, Lot arrived, IStorageSites storage)
        {
            var isEarth = arrived.Variant.ResourceId == materials.EarthId;
            var kept = Math.Min(arrived.Quantity, isEarth ? _earth : _stone);
            if (kept <= 0)
            {
                return;
            }

            storage.Commit(site, arrived.Variant, claim.Group, kept);
            _committed.Add(new EarthSource(site, arrived.Variant, kept, claim.Cut));
            if (isEarth)
            {
                _earth -= kept;
            }
            else
            {
                _stone -= kept;
            }
        }
    }

    // The same as Deposit does: every one that can receive is filled before a new one is made, so only the
    // total room matters and not where each one is.
    public IReadOnlyList<int> AutomaticsFor(IReadOnlyList<long> cuts, IReadOnlyList<CellIndex> footprint)
    {
        ArgumentNullException.ThrowIfNull(cuts);
        ArgumentNullException.ThrowIfNull(footprint);
        return AutomaticsFor(cuts, RoomOutside(footprint.ToHashSet()), stockpiles.Capacity.CubicCentimetres);
    }

    // Shared with what is published of the stockpiles, which forecasts the same from its own room.
    internal static int[] AutomaticsFor(IReadOnlyList<long> cuts, long free, long capacity)
    {
        var made = new int[cuts.Count];
        for (var at = 0; at < made.Length; at++)
        {
            free -= cuts[at];
            if (free < 0)
            {
                made[at] = checked((int)((-free + capacity - 1) / capacity));
                free += made[at] * capacity;
            }
        }

        return made;
    }

    // Those on the order itself will be under it when its cuts finish.
    private long RoomOutside(HashSet<CellIndex> footprint) =>
        placement.ReceiversNear(default)
            .Where(id => stockpiles.TryGet(id, out var stockpile) && !stockpile.Cells.Any(footprint.Contains))
            .Sum(id => stockpiles.Capacity.CubicCentimetres - stockpiles.ContentOf(id));

    private (StockpileId Id, long Room) TargetFor((long X, long Z) origin, IStorageSites storage)
    {
        foreach (var id in placement.ReceiversNear(origin))
        {
            var room = stockpiles.Capacity.CubicCentimetres - stockpiles.ContentOf(id);
            if (room > 0)
            {
                return (id, room);
            }
        }

        return (MakeAutomatic(origin, storage), stockpiles.Capacity.CubicCentimetres);
    }

    private StockpileId MakeAutomatic((long X, long Z) origin, IStorageSites storage)
    {
        // Earth and stone are never lost, so a map without a single free cell cannot be gone on with.
        if (!ground.Search.TryFind(origin.X, origin.Z, IsFree, out var cell))
        {
            throw new InvalidOperationException("There is no free cell for a stockpile of what is excavated.");
        }

        var id = stockpiles.AddAutomatic(cell, storage.Create());
        stockpiles.EvaluateWater(id, ground.Water);
        return id;
    }

    private bool IsFree(CellIndex cell) =>
        placement.WhyNot([cell]) == ReasonCode.None
        && ground.Water.DepthMm(cell) < stockpiles.VisibleDepthMm
        && !ground.Ground.IsRoadOrWetPile(cell);

    private Lot LotOf(in MaterialVolume volume, ReadOnlyMemory<CellThickness> cut, long quantity)
    {
        if (materials.Substrates[volume.Substrate].IsRock)
        {
            return Lot.Create(materials.Resources, ExcavatedMaterials.Stone, quantity);
        }

        (string, string)[] discrete =
        [
            ("substrate", materials.SubstrateIds[volume.Substrate]),
            ("soil", volume.HasSoil ? "with" : "without"),
        ];
        if (!volume.HasSoil)
        {
            return Lot.Create(materials.Resources, ExcavatedMaterials.Earth, quantity, discrete);
        }

        var soil = materials.Soil.ValuesOf(cut, volume.Substrate);
        return Lot.Create(
            materials.Resources,
            ExcavatedMaterials.Earth,
            quantity,
            discrete,
            [("organic_matter_pct", soil.OrganicMatterThousandths), ("ph", soil.PhThousandths)]);
    }
}
