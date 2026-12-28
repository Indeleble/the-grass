using System;
using System.Linq;
using System.Security.Cryptography;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Tests.Guardado;
using TheGrass.Simulation.Tests.Resources;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

// The hash of the work orders names content as the save does, so a load with other load integers is the same state.
public sealed class WorkOrdersStableHashTests
{
    // Pins the bytes of ExportState (CA-T040-7). Changed on purpose by story 050b, which writes the length of each
    // wall section, by story 050c, which writes the line of each wall, and by story 001 of the terrain smoothing,
    // which writes the excavation shapes of each order.
    private const string PinnedSavedBytes = "4FA4AC7B40EFD2A8F1CED9E06D4A14E2C3CF428749AC5C2D206B88D7A537139C";

    private static readonly string[] Substrates = ["substrate.clay", "substrate.rock"];
    private static readonly string[] WallMaterials = ["stone", "wood"];

    private static WorkOrderSaveContent Base => new(ResourceFixtures.Catalogue(), Substrates, WallMaterials);

    [Fact]
    public void A_save_loads_with_a_resource_that_sorts_before_the_saved_ones()
    {
        var saved = WithReservation(Base, "earth", substrate: 1);
        var modded = Base with { Resources = ResourceFixtures.Catalogue("clay_brick") };

        var (result, loaded) = SaveAndLoad(saved, modded);

        Assert.Equal(LoadStatus.Loaded, result.Status);
        Assert.Equal(Hash(saved), Hash(loaded));
    }

    [Fact]
    public void A_save_loads_with_the_substrates_in_another_byte_order()
    {
        var saved = WithReservation(Base, "earth", substrate: 1);
        var modded = Base with { SubstrateIds = [Substrates[1], Substrates[0]] };

        var (result, loaded) = SaveAndLoad(saved, modded);

        Assert.Equal(LoadStatus.Loaded, result.Status);
        Assert.Equal(Hash(saved), Hash(loaded));
    }

    [Fact]
    public void A_save_loads_with_the_wall_materials_in_another_order()
    {
        var saved = WithWall(Base, material: 0);
        var modded = Base with { WallMaterialResourceIds = ["wood", "stone"] };

        var (result, loaded) = SaveAndLoad(saved, modded);

        Assert.Equal(LoadStatus.Loaded, result.Status);
        var wall = WallOf(loaded);
        Assert.Equal("stone", modded.WallMaterialResourceIds[wall.Material]);
        Assert.Equal(Hash(saved), Hash(loaded));
    }

    [Fact]
    public void Committed_earth_hashes_the_same_with_an_attribute_and_a_value_added_in_front()
    {
        var saved = New(Base);
        var order = saved.Create([Define(SegmentTask.Cut, 1)]);
        var earth = new LotVariant(Base.Resources.IdOf("earth"), [1, 0], [0, 1]);
        saved.Segments.Keep(saved.Segments.Of(order)[0], [new EarthSource(new SiteId(6), earth, 2_500)]);
        var modded = Base with { Resources = WithAttributeAndValueInFront(Base.Resources) };

        var (result, loaded) = SaveAndLoad(saved, modded);

        Assert.Equal(LoadStatus.Loaded, result.Status);
        Assert.Equal(Hash(saved), Hash(loaded));
    }

    [Fact]
    public void Sources_layers_and_walls_hash_the_same_when_every_numeric_order_is_reversed()
    {
        var saved = TwoOfEverything(Base);
        var modded = new WorkOrderSaveContent(
            new ReversedTable(Base.Resources), [Substrates[1], Substrates[0]], ["wood", "stone"]);
        Assert.True(modded.Resources.IdOf("earth") > modded.Resources.IdOf("grain"));

        var (result, loaded) = SaveAndLoad(saved, modded);

        Assert.Equal(LoadStatus.Loaded, result.Status);
        Assert.Equal(Hash(saved), Hash(loaded));
    }

    [Fact]
    public void The_resource_of_a_source_is_part_of_the_hash() =>
        Assert.NotEqual(
            Hash(WithReservation(Base, "stone", substrate: 0)), Hash(WithReservation(Base, "wood", substrate: 0)));

    [Fact]
    public void The_substrate_of_a_layer_is_part_of_the_hash() =>
        Assert.NotEqual(
            Hash(WithReservation(Base, "earth", substrate: 0)), Hash(WithReservation(Base, "earth", substrate: 1)));

    [Fact]
    public void The_material_of_a_wall_is_part_of_the_hash() =>
        Assert.NotEqual(Hash(WithWall(Base, material: 0)), Hash(WithWall(Base, material: 1)));

    [Fact]
    public void The_saved_bytes_have_not_changed()
    {
        var writer = new CanonicalWriter();
        TwoOfEverything(Base).ExportState(writer);

        Assert.Equal(PinnedSavedBytes, Convert.ToHexString(SHA256.HashData(writer.WrittenBytes)));
    }

    [Fact]
    public void Orders_without_content_hash_while_no_row_names_any()
    {
        var orders = new WorkOrders();
        orders.Create([Define(SegmentTask.Cut, 1)]);
        var same = New(Base);
        same.Create([Define(SegmentTask.Cut, 1)]);

        Assert.Equal(Hash(same), Hash(orders));
    }

    [Fact]
    public void Orders_without_content_refuse_to_hash_a_row_that_names_some()
    {
        var orders = new WorkOrders();
        orders.Create([Define(SegmentTask.Wall, 1)], walls: [Planned(0, 1)]);

        Assert.Throws<InvalidOperationException>(() => Hash(orders));
    }

    private static WorkOrders New(WorkOrderSaveContent content) => new(content);

    private static ulong Hash(WorkOrders orders) => new StateHasher([orders]).Compute().Total;

    private static SegmentDefinition Define(SegmentTask task, int cell) => new(
        task, new Duration(1_000 + cell), [new TargetCell(new CellIndex(cell), new Elevation(5_000 + cell))]);

    private static PlannedWall Planned(byte material, int cell) => new(
        StepDirection.North,
        material,
        [new CellIndex(cell)],
        [new PlannedSection(new CellIndex(cell), new Elevation(100), new Elevation(900)) { LengthMm = 2_000 }]);

    private static LotVariant VariantOf(WorkOrderSaveContent content, string resource) => resource switch
    {
        "earth" => new LotVariant(content.Resources.IdOf(resource), [1, 0], [0, 1]),
        "grain" => new LotVariant(content.Resources.IdOf(resource), [], [0]),
        _ => new LotVariant(content.Resources.IdOf(resource), [], []),
    };

    private static WorkOrders WithReservation(WorkOrderSaveContent content, string resource, byte substrate)
    {
        var orders = New(content);
        var order = orders.Create([Define(SegmentTask.Fill, 21)]);
        orders.Segments.Reserve(orders.Segments.Of(order)[0], new EarthReservation(
            [new FillLayer(new CellIndex(21), substrate, true, 300)],
            [new EarthSource(new SiteId(5), VariantOf(content, resource), 4_000)]));
        return orders;
    }

    private static WorkOrders WithWall(WorkOrderSaveContent content, byte material)
    {
        var orders = New(content);
        orders.Create([Define(SegmentTask.Wall, 22)], walls: [Planned(material, 22)]);
        return orders;
    }

    private static WorkOrders TwoOfEverything(WorkOrderSaveContent content)
    {
        var orders = New(content);
        var order = orders.Create(
            [Define(SegmentTask.Fill, 21), Define(SegmentTask.Wall, 22), Define(SegmentTask.Wall, 23)],
            walls: [Planned(0, 22), Planned(1, 23)]);
        orders.Segments.Reserve(orders.Segments.Of(order)[0], new EarthReservation(
            [new FillLayer(new CellIndex(21), 0, true, 300), new FillLayer(new CellIndex(21), 1, false, 200)],
            [
                new EarthSource(new SiteId(5), VariantOf(content, "earth"), 4_000),
                new EarthSource(new SiteId(5), VariantOf(content, "grain"), 1_000),
            ]));
        return orders;
    }

    private static Wall WallOf(WorkOrders orders)
    {
        Assert.True(orders.Walls.TryGet(new WallId(1), out var wall));
        return wall;
    }

    private static (LoadResult Result, WorkOrders Loaded) SaveAndLoad(
        WorkOrders saved, WorkOrderSaveContent content)
    {
        var resolver = new ContentIdResolver(new ContentAliasTable([]));
        resolver.RegisterCodes("resources", content.Resources.IdOf);
        resolver.RegisterCodes("substrates", id => content.SubstrateIds.ToList().IndexOf(id));
        var loaded = New(content);

        var result = WorldLoader.Load(
            SavedGame.Stream(SavedGame.Of(new FakeWorld(saved))), _ => new FakeWorld(loaded).World, resolver);
        return (result, loaded);
    }

    private static ContentTable<ResourceDefinition> WithAttributeAndValueInFront(
        IContentTable<ResourceDefinition> resources) => new(
            Enumerable.Range(0, resources.Count).Select(id =>
            {
                var definition = resources.Get(id);
                if (resources.TextIdOf(id) == "earth")
                {
                    definition = definition with
                    {
                        Attributes =
                        [
                            new ContinuousAttributeDefinition("aeration", 0, 1),
                            .. definition.Attributes.Select(attribute => attribute.Id == "substrate"
                                ? new DiscreteAttributeDefinition("substrate", ["chalk", "clay", "silt"])
                                : attribute),
                        ],
                    };
                }

                return new ContentEntry<ResourceDefinition>(resources.TextIdOf(id), definition, "base");
            }));

    // A content table numbers its ids in ordinal order; this one gives the same content the opposite numbers.
    private sealed class ReversedTable(IContentTable<ResourceDefinition> inner) : IContentTable<ResourceDefinition>
    {
        public int Count => inner.Count;

        public bool Contains(int id) => inner.Contains(id);

        public int IdOf(string textId) => Reverse(inner.IdOf(textId));

        public ResourceDefinition Get(int id) => inner.Get(Reverse(id));

        public string TextIdOf(int id) => inner.TextIdOf(Reverse(id));

        public string OriginOf(int id) => inner.OriginOf(Reverse(id));

        private int Reverse(int id) => inner.Count - 1 - id;
    }
}
