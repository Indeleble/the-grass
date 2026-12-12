using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Resources;

/// <summary>
/// The state of resources, the only owner of the amounts of every site. Resources are written as text ids, once each,
/// and lots refer to them by their place in that list, so the bytes do not depend on the load integers.
/// </summary>
public sealed class ResourceState(IContentTable<ResourceDefinition> resources, IResourceAudit audit) : ISavableState
{
    private const string ResourceTable = "resources";

    public ResourceState(IContentTable<ResourceDefinition> resources)
        : this(resources, new ConservationAudit(resources))
    {
    }

    public string SystemId => ResourceTable;

    // 2: a pile says its cell.
    public int StateVersion => 2;

    private StockQueries? _stock;

    public ResourceSites Sites { get; } = new(audit);

    public StockQueries Stock => _stock ??= new(Sites.Stock);

    /// <summary>The lot a command describes; null if there can be no such lot.</summary>
    internal Lot? LotOf(LotVariant variant, long quantity, ImmutableArray<Int128> sums) =>
        Lot.TryFromVariant(resources, variant, quantity, sums);

    public void WriteState(ICanonicalWriter writer) => Write(writer, resources, Sites.NextId, Sites.Copy());

    // Lots never change, so copying the lists of them is a copy of the state.
    public ISaveSnapshot CaptureForSave(ISnapshotArena arena) => new Snapshot(resources, Sites.NextId, Sites.Copy());

    public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context)
    {
        // A pile of version 1 has no cell to be put back in, and no game was ever saved with it.
        this.ThrowIfUnreadable(savedStateVersion, oldestReadable: 2);
        var nextId = reader.ReadInt64();
        var textIds = ReadResourceTextIds(reader);
        var resourceIds = context.ResolveContentIds(ResourceTable, textIds);
        RequireEveryResource(textIds, resourceIds);
        var sites = ReadSites(reader, resourceIds, nextId);

        // Last, so that a load that fails changes nothing.
        Sites.Replace(nextId, sites);
    }

    public void RebuildDerived(ILoadContext context) => Sites.RebuildStock();

    private static void Write(
        ICanonicalWriter writer,
        IContentTable<ResourceDefinition> resources,
        long nextId,
        ImmutableArray<SiteContents> sites)
    {
        // Load integers follow the ordinal order of the text ids, so sorting them sorts the texts.
        var referenced = sites.SelectMany(site => site.Lots).Select(lot => lot.Variant.ResourceId)
            .Distinct().Order().ToList();

        writer.Write(nextId);
        writer.WriteCount(referenced.Count);
        referenced.ForEach(id => writer.Write(resources.TextIdOf(id)));
        writer.WriteCount(sites.Length);
        foreach (var site in sites)
        {
            WriteSite(writer, site, referenced);
        }
    }

    private static void WriteSite(ICanonicalWriter writer, SiteContents site, List<int> referenced)
    {
        writer.Write(site.Id.Value);
        writer.Write((byte)site.Kind);
        writer.Write(site.IsAvailable);
        if (site.Kind == SiteKind.Pile)
        {
            writer.Write(site.Cell.Value);
        }

        writer.WriteCount(site.Lots.Length);
        foreach (var lot in site.Lots)
        {
            writer.Write(referenced.BinarySearch(lot.Variant.ResourceId));
            writer.Write(lot.Quantity);
            WriteAttributes(writer, lot);
        }

        WriteHolds(writer, site);
    }

    // A hold names its lot by the place the lot takes in the site.
    private static void WriteHolds(ICanonicalWriter writer, SiteContents site)
    {
        writer.WriteCount(site.Holds.Length);
        var at = 0;
        foreach (var hold in site.Holds)
        {
            while (site.Lots[at].Variant != hold.Variant)
            {
                at++;
            }

            writer.Write(at);
            writer.Write(hold.Reserved);
            WriteAmounts(writer, hold.Committed);
            WriteAmounts(writer, hold.FromCommitted);
        }
    }

    private static void WriteAmounts(ICanonicalWriter writer, ImmutableArray<GroupAmount> amounts)
    {
        writer.WriteCount(amounts.Length);
        foreach (var amount in amounts)
        {
            writer.Write(amount.Group.Value);
            writer.Write(amount.Quantity);
        }
    }

    private static void WriteAttributes(ICanonicalWriter writer, Lot lot)
    {
        writer.WriteCount(lot.Variant.Discrete.Length);
        foreach (var (attribute, value) in lot.DiscreteValues())
        {
            writer.Write(attribute);
            writer.Write(value);
        }

        writer.WriteCount(lot.Variant.Continuous.Length);
        foreach (var (attribute, sum) in lot.ContinuousSums())
        {
            writer.Write(attribute);
            writer.Write(sum);
        }
    }

    private static string[] ReadResourceTextIds(ICanonicalReader reader)
    {
        var textIds = new string[reader.ReadCount()];
        for (var i = 0; i < textIds.Length; i++)
        {
            textIds[i] = reader.ReadString();
        }

        return textIds;
    }

    // The load rejects a missing id (ADR-0012 D11); no lot can be read without its resource.
    private void RequireEveryResource(string[] textIds, int[] resourceIds)
    {
        var missing = textIds.Where((_, index) => resourceIds[index] == ContentRefColumn.None).ToArray();
        Require(missing.Length == 0, $"this game has no resource '{string.Join("', '", missing)}'");
    }

    private List<SiteContents> ReadSites(ICanonicalReader reader, int[] resourceIds, long nextId)
    {
        var count = reader.ReadCount();
        var sites = new List<SiteContents>(count);
        var previous = 0L;

        // Only asked, never iterated.
        var pileCells = new HashSet<CellIndex>();
        for (var i = 0; i < count; i++)
        {
            var id = reader.ReadInt64();
            var kind = (SiteKind)reader.ReadByte();
            Require(id > previous && id < nextId && Enum.IsDefined(kind), "a site has a wrong id or kind");
            var isAvailable = reader.ReadBoolean();
            Require(isAvailable || kind == SiteKind.Storage, "only a storage can be unavailable");
            var cell = kind == SiteKind.Pile ? ReadPileCell(reader, pileCells) : default;
            var lots = ReadLots(reader, resourceIds);
            Require(kind != SiteKind.Pile || !lots.IsEmpty, "a pile has nothing in it");
            var holds = ReadHolds(reader, lots);
            Require(
                holds.IsEmpty || kind is SiteKind.Storage or SiteKind.Transit,
                "only a storage or a load can set amounts aside");
            sites.Add(new SiteContents(new SiteId(id), kind, isAvailable, lots, holds, cell));
            previous = id;
        }

        return sites;
    }

    private CellIndex ReadPileCell(ICanonicalReader reader, HashSet<CellIndex> taken)
    {
        var value = reader.ReadInt32();
        Require(value >= 0, "a pile is in no cell");
        var cell = new CellIndex(value);
        Require(taken.Add(cell), "two piles are in one cell");
        return cell;
    }

    private ImmutableArray<Hold> ReadHolds(ICanonicalReader reader, ImmutableArray<Lot> lots)
    {
        var count = reader.ReadCount();
        var holds = ImmutableArray.CreateBuilder<Hold>(count);
        var previous = -1;
        for (var i = 0; i < count; i++)
        {
            var at = reader.ReadInt32();
            Require(at > previous && at < lots.Length, "an amount is set aside of no lot");
            var hold = ReadHold(reader, lots[at].Variant);
            var setAside = hold.Reserved + SumOf(hold.Committed);
            Require(!hold.IsEmpty && setAside <= lots[at].Quantity, "more is set aside than there is");
            holds.Add(hold);
            previous = at;
        }

        return holds.ToImmutable();
    }

    private Hold ReadHold(ICanonicalReader reader, LotVariant variant)
    {
        var reserved = reader.ReadInt64();
        var hold = new Hold(variant, reserved, ReadAmounts(reader), ReadAmounts(reader));
        Require(reserved >= 0 && SumOf(hold.FromCommitted) <= reserved, "a reserved amount is wrong");
        return hold;
    }

    // Wider than what is saved: amounts of a corrupt file must not wrap round and pass as small ones.
    private static Int128 SumOf(ImmutableArray<GroupAmount> amounts) =>
        amounts.Aggregate(Int128.Zero, (sum, amount) => sum + amount.Quantity);

    private ImmutableArray<GroupAmount> ReadAmounts(ICanonicalReader reader)
    {
        var count = reader.ReadCount();
        var amounts = ImmutableArray.CreateBuilder<GroupAmount>(count);
        for (var i = 0; i < count; i++)
        {
            var amount = new GroupAmount(new CommitGroupId(reader.ReadInt64()), reader.ReadInt64());
            Require(
                amount.Quantity > 0 && (i == 0 || amounts[i - 1].Group.Value < amount.Group.Value),
                "the amounts of a lot by group are wrong");
            amounts.Add(amount);
        }

        return amounts.ToImmutable();
    }

    private ImmutableArray<Lot> ReadLots(ICanonicalReader reader, int[] resourceIds)
    {
        var count = reader.ReadCount();
        var lots = ImmutableArray.CreateBuilder<Lot>(count);
        for (var i = 0; i < count; i++)
        {
            var lot = ReadLot(reader, resourceIds);
            Require(i == 0 || lots[i - 1].Variant < lot.Variant, "the lots of a site are out of order");
            lots.Add(lot);
        }

        return lots.ToImmutable();
    }

    private Lot ReadLot(ICanonicalReader reader, int[] resourceIds)
    {
        var resource = reader.ReadInt32();
        var quantity = reader.ReadInt64();
        Require(resource >= 0 && resource < resourceIds.Length, "a lot names a resource that is not listed");

        var discrete = new (string, string)[reader.ReadCount()];
        for (var i = 0; i < discrete.Length; i++)
        {
            discrete[i] = (reader.ReadString(), reader.ReadString());
        }

        var continuous = new (string, Int128)[reader.ReadCount()];
        for (var i = 0; i < continuous.Length; i++)
        {
            continuous[i] = (reader.ReadString(), reader.ReadInt128());
        }

        try
        {
            return Lot.FromSums(resources, resourceIds[resource], quantity, discrete, continuous);
        }
        catch (ArgumentException error)
        {
            throw Corrupt(error.Message, error);
        }
    }

    private void Require(bool condition, string problem)
    {
        if (!condition)
        {
            throw Corrupt(problem);
        }
    }

    private InvalidDataException Corrupt(string problem, Exception? inner = null) =>
        new($"System '{SystemId}' cannot load its state: {problem}.", inner);

    private sealed class Snapshot(
        IContentTable<ResourceDefinition> resources, long nextId, ImmutableArray<SiteContents> sites) : ISaveSnapshot
    {
        public void WriteState(ICanonicalWriter writer) => Write(writer, resources, nextId, sites);
    }
}
