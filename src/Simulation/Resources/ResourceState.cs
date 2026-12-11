using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;

namespace TheGrass.Simulation.Resources;

/// <summary>
/// The state of resources, the only owner of the amounts of every site. Resources are written as text ids, once each,
/// and lots refer to them by their place in that list, so the bytes do not depend on the load integers.
/// </summary>
public sealed class ResourceState(IContentTable<ResourceDefinition> resources) : ISavableState
{
    private const string ResourceTable = "resources";

    public string SystemId => ResourceTable;

    public int StateVersion => 1;

    public ResourceSites Sites { get; } = new();

    public StockQueries Stock { get; } = new();

    public void WriteState(ICanonicalWriter writer) => Write(writer, resources, Sites.NextId, Sites.Copy());

    // Lots never change, so copying the lists of them is a copy of the state.
    public ISaveSnapshot CaptureForSave(ISnapshotArena arena) => new Snapshot(resources, Sites.NextId, Sites.Copy());

    public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context)
    {
        this.ThrowIfUnreadable(savedStateVersion, oldestReadable: 1);
        var nextId = reader.ReadInt64();
        var resourceIds = context.ResolveContentIds(ResourceTable, ReadResourceTextIds(reader));
        var sites = ReadSites(reader, resourceIds, nextId);

        // Last, so that a load that fails changes nothing.
        Sites.Replace(nextId, sites);
    }

    // Nothing is derived yet.
    public void RebuildDerived(ILoadContext context)
    {
    }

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
        writer.WriteCount(site.Lots.Length);
        foreach (var lot in site.Lots)
        {
            writer.Write(referenced.BinarySearch(lot.Variant.ResourceId));
            writer.Write(lot.Quantity);
            WriteAttributes(writer, lot);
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

    private List<SiteContents> ReadSites(ICanonicalReader reader, int[] resourceIds, long nextId)
    {
        var count = reader.ReadCount();
        var sites = new List<SiteContents>(count);
        var previous = 0L;
        for (var i = 0; i < count; i++)
        {
            var id = reader.ReadInt64();
            var kind = (SiteKind)reader.ReadByte();
            Require(id > previous && id < nextId && Enum.IsDefined(kind), "a site has a wrong id or kind");
            sites.Add(new SiteContents(new SiteId(id), kind, ReadLots(reader, resourceIds)));
            previous = id;
        }

        return sites;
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
