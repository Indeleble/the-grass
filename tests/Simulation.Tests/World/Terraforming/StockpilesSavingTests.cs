using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Tests.Resources;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

public sealed class StockpilesSavingTests
{
    // Taken from WriteState before Stockpiles could be saved (CA-T022b-6).
    private const ulong HashBeforeSaving = 10_902_988_585_318_746_898;

    private const int Base = 1_000;
    private const int Rise = 300;
    private static readonly Volume PerUnit = new(1_000_000);

    [Fact]
    public void Stockpiles_come_back_as_they_were_with_the_same_hash()
    {
        var stockpiles = New();
        var (plain, wet, automatic) = OneOfEachKind(stockpiles);

        var loaded = Reload(stockpiles);

        Assert.Equal([plain, wet, automatic], loaded.Ids);
        foreach (var id in stockpiles.Ids)
        {
            Assert.True(stockpiles.TryGet(id, out var saved));
            Assert.True(loaded.TryGet(id, out var found));
            Assert.Equal(saved.Cells.ToArray(), found.Cells.ToArray());
            Assert.Equal(saved.Site, found.Site);
            Assert.Equal(saved.IsPrepared, found.IsPrepared);
            Assert.Equal(saved.IsWet, found.IsWet);
            Assert.Equal(saved.IsAutomatic, found.IsAutomatic);
        }

        Assert.Equal(Hash(stockpiles), Hash(loaded));
    }

    // CA-H013-1 and CA-H013-3: the section keeps its version 1; only the stockpiles that hold something close cells.
    [Fact]
    public void A_load_closes_again_the_cells_of_the_stockpiles_that_hold_something_and_no_others()
    {
        var catalogue = ResourceFixtures.Catalogue();
        var resources = new ResourceState(catalogue);
        var storage = new StorageSites(resources);
        var stockpiles = New(resources, new RecordedClosures());
        var full = storage.Create();
        stockpiles.Add([new CellIndex(12), new CellIndex(11)], full);
        stockpiles.Add([new CellIndex(40)], storage.Create());
        storage.Enter(full, Lot.Create(catalogue, "stone", 10));
        var closures = new RecordedClosures();

        var loaded = New(resources, closures);
        Import(loaded, Export(stockpiles));

        Assert.Equal(1, loaded.StateVersion);
        Assert.Equal([new CellIndex(11), new CellIndex(12)], closures.Closed);
    }

    // Revision of CA-H013-1: a stockpile whose site the save of resources lacks is a damaged save.
    [Fact]
    public void A_load_of_a_stockpile_whose_site_is_not_there_is_rejected_as_damaged()
    {
        var stockpiles = New();
        stockpiles.Add([new CellIndex(12)], new SiteId(99));

        Assert.Throws<InvalidDataException>(() => Import(New(), Export(stockpiles)));
    }

    [Fact]
    public void The_next_stockpile_gets_the_id_it_would_have_got()
    {
        var stockpiles = New();
        var (_, _, last) = OneOfEachKind(stockpiles);
        stockpiles.Remove(last);

        var loaded = Reload(stockpiles);

        var expected = stockpiles.Add([new CellIndex(90)], new SiteId(9));
        Assert.Equal(new StockpileId(4), expected);
        Assert.Equal(expected, loaded.Add([new CellIndex(90)], new SiteId(9)));
    }

    [Fact]
    public void The_copy_for_a_background_save_of_stockpiles_writes_the_bytes_of_the_export()
    {
        var stockpiles = New();
        var (plain, _, _) = OneOfEachKind(stockpiles);
        var expected = Export(stockpiles);

        var snapshot = stockpiles.CaptureForSave(new SnapshotArena());
        stockpiles.MarkPrepared(plain);
        stockpiles.Add([new CellIndex(90)], new SiteId(9));

        Assert.NotEmpty(expected);
        Assert.Equal(expected, Export(snapshot));
    }

    [Fact]
    public void A_truncated_section_of_stockpiles_is_rejected_wherever_it_is_cut_and_changes_nothing()
    {
        var stockpiles = New();
        OneOfEachKind(stockpiles);
        var saved = Export(stockpiles);
        var target = New();
        var empty = Hash(target);

        Assert.Throws<InvalidDataException>(() => Import(target, []));
        for (var length = 1; length < saved.Length; length++)
        {
            Assert.Throws<InvalidDataException>(() => Import(target, saved[..length]));
        }

        Assert.Equal(empty, Hash(target));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void A_section_of_stockpiles_of_an_unknown_version_is_rejected(int version)
    {
        var stockpiles = New();
        var saved = Export(stockpiles);

        Assert.Throws<InvalidDataException>(
            () => stockpiles.ImportState(new CanonicalReader(saved), version, new Context()));
    }

    [Fact]
    public void The_hash_of_stockpiles_has_not_changed()
    {
        var stockpiles = New();
        OneOfEachKind(stockpiles);

        Assert.Equal(HashBeforeSaving, Hash(stockpiles));
    }

    [Fact]
    public void Outcrops_have_their_own_section()
    {
        ISavableState outcrops = Generated();

        Assert.Equal("world.terraforming.outcrops", outcrops.SystemId);
    }

    [Fact]
    public void Outcrops_come_back_with_their_live_volume_and_the_spent_one_stays_spent()
    {
        var outcrops = PartlyCut();

        var loaded = Generated();
        Import(loaded, Export(outcrops));

        Assert.Equal(new Volume(200_000_000), loaded.VolumeOf("outcrop-b"));
        Assert.Null(loaded.VolumeOf("outcrop-a"));
        Assert.Equal(["outcrop-b"], loaded.Ids);
        Assert.Equal(Hash(outcrops), Hash(loaded));
    }

    [Fact]
    public void A_load_replaces_what_the_instance_had_cut()
    {
        var saved = Export(Generated());
        var loaded = PartlyCut();

        Import(loaded, saved);

        Assert.Equal(new Volume(300_000_000), loaded.VolumeOf("outcrop-a"));
        Assert.Equal(new Volume(300_000_000), loaded.VolumeOf("outcrop-b"));
    }

    [Fact]
    public void The_section_of_outcrops_has_ids_and_volumes_and_neither_cells_nor_bases()
    {
        var expected = new CanonicalWriter();
        expected.WriteCount(2);
        expected.Write("outcrop-b");
        expected.Write(true);
        expected.Write(200_000_000L);
        expected.Write("outcrop-a");
        expected.Write(false);

        Assert.Equal(expected.WrittenBytes.ToArray(), Export(PartlyCut()));
    }

    [Fact]
    public void After_a_load_the_base_is_the_one_of_generation()
    {
        var loaded = Make(baseOfA: 7_000);

        Import(loaded, Export(PartlyCut()));

        Assert.Null(loaded.VolumeOf("outcrop-a"));
        Assert.Equal(new Elevation(7_000), loaded.BaseOf(new CellIndex(8)));
    }

    [Fact]
    public void A_section_naming_an_outcrop_generation_has_not_is_rejected_and_changes_nothing()
    {
        var saved = OutcropSection(("outcrop-b", 100), ("outcrop-z", 100));
        var target = Generated();
        var before = Hash(target);

        Assert.Throws<InvalidDataException>(() => Import(target, saved));

        Assert.Equal(before, Hash(target));
    }

    [Fact]
    public void A_section_lacking_an_outcrop_of_generation_is_rejected()
    {
        var saved = OutcropSection(("outcrop-b", 100));

        Assert.Throws<InvalidDataException>(() => Import(Generated(), saved));
    }

    [Fact]
    public void A_negative_volume_is_rejected()
    {
        var saved = OutcropSection(("outcrop-b", -1), ("outcrop-a", 100));

        Assert.Throws<InvalidDataException>(() => Import(Generated(), saved));
    }

    [Fact]
    public void Outcrops_are_hashed_in_the_order_of_generation()
    {
        var expected = new CanonicalWriter();
        expected.WriteCount(2);
        expected.Write("outcrop-b");
        expected.Write(true);
        expected.Write(300_000_000L);
        expected.Write("outcrop-a");
        expected.Write(true);
        expected.Write(300_000_000L);

        var writer = new CanonicalWriter();
        Generated().WriteState(writer);

        Assert.Equal(expected.WrittenBytes.ToArray(), writer.WrittenBytes.ToArray());
    }

    [Fact]
    public void The_copy_for_a_background_save_of_outcrops_writes_the_bytes_of_the_export()
    {
        var outcrops = PartlyCut();
        var expected = Export(outcrops);

        var snapshot = outcrops.CaptureForSave(new SnapshotArena());
        outcrops.Cut(new CellIndex(7), new Elevation(Base + Rise), new Elevation(Base), PerUnit);

        Assert.NotEmpty(expected);
        Assert.Equal(expected, Export(snapshot));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void A_section_of_outcrops_of_an_unknown_version_is_rejected(int version)
    {
        var outcrops = Generated();
        var saved = OutcropSection(("outcrop-b", 100), ("outcrop-a", 100));

        Assert.Throws<InvalidDataException>(
            () => outcrops.ImportState(new CanonicalReader(saved), version, new Context()));
    }

    // Those of the saved stockpiles and of the loaded ones, as in a game, where resources load their sites.
    private readonly ResourceState _resources = WithSites(7);

    // Ids from 1: OneOfEachKind uses 5 to 7, those the hash of CA-T022b-6 was taken with.
    private static ResourceState WithSites(int count)
    {
        var resources = new ResourceState(ResourceFixtures.Catalogue());
        for (var i = 0; i < count; i++)
        {
            new StorageSites(resources).Create();
        }

        return resources;
    }

    private Stockpiles New() => New(_resources, new RecordedClosures());

    private static Stockpiles New(ResourceState resources, RecordedClosures closures) => new(
        resources.Sites,
        closures,
        TerraformingSamples.Parameters,
        visibleMinDepthM: 0.05);

    private static (StockpileId Plain, StockpileId Wet, StockpileId Automatic) OneOfEachKind(Stockpiles stockpiles)
    {
        var plain = stockpiles.Add([new CellIndex(12), new CellIndex(11)], new SiteId(5));
        var wet = stockpiles.Add([new CellIndex(40)], new SiteId(6));
        stockpiles.MarkPrepared(wet);
        stockpiles.EvaluateWater(wet, new DeepWater());
        var automatic = stockpiles.AddAutomatic(new CellIndex(60), new SiteId(7));
        return (plain, wet, automatic);
    }

    // Generated in the order b, a, so that the order of generation is not the alphabetical one.
    private static LiveOutcrops Generated() => Make(baseOfA: Base);

    private static LiveOutcrops Make(int baseOfA) => new([
        new InitialOutcrop("outcrop-b", [new InitialOutcropCell(new CellIndex(7), Base)], new Volume(300_000_000)),
        new InitialOutcrop("outcrop-a", [new InitialOutcropCell(new CellIndex(8), baseOfA)], new Volume(300_000_000)),
    ]);

    private static LiveOutcrops PartlyCut()
    {
        var outcrops = Generated();
        outcrops.Cut(new CellIndex(7), new Elevation(Base + Rise), new Elevation(Base + 200), PerUnit);
        outcrops.Cut(new CellIndex(8), new Elevation(Base + Rise), new Elevation(Base), PerUnit);
        return outcrops;
    }

    private static byte[] OutcropSection(params (string Id, long CubicCentimetres)[] outcrops)
    {
        var writer = new CanonicalWriter();
        writer.WriteCount(outcrops.Length);
        foreach (var (id, volume) in outcrops)
        {
            writer.Write(id);
            writer.Write(true);
            writer.Write(volume);
        }

        return writer.WrittenBytes.ToArray();
    }

    private static byte[] Export(ISavableState state)
    {
        var writer = new CanonicalWriter();
        state.ExportState(writer);
        return writer.WrittenBytes.ToArray();
    }

    private static byte[] Export(ISaveSnapshot snapshot)
    {
        var writer = new CanonicalWriter();
        snapshot.ExportState(writer);
        return writer.WrittenBytes.ToArray();
    }

    private static void Import(ISavableState state, byte[] saved)
    {
        var context = new Context();
        state.ImportState(new CanonicalReader(saved), state.StateVersion, context);
        state.RebuildDerived(context);
    }

    private Stockpiles Reload(Stockpiles stockpiles)
    {
        var loaded = New();
        Import(loaded, Export(stockpiles));
        return loaded;
    }

    private static ulong Hash(IHashableState state) => new StateHasher([state]).Compute().Total;

    private sealed class DeepWater : IStockpileWater
    {
        public int DepthMm(CellIndex cell) => 10_000;
    }

    // Neither section names content, so nothing is resolved.
    private sealed class Context : ILoadContext
    {
        public SaveHeader Header => throw new NotSupportedException("This test gives no header.");

        public int[] ResolveContentIds(string table, IReadOnlyList<string> savedTextIds) =>
            throw new NotSupportedException("These sections name no content.");
    }
}
