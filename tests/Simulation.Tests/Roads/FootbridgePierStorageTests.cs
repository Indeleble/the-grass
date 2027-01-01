using System;
using System.IO;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

/// <summary>The network keeps, hashes and saves the pillars of its footbridges (story caminos-029c-1).</summary>
public sealed class FootbridgePierStorageTests
{
    private const int ChunksPerSide = 4;
    private const int ChunkSideMm = 64_000;

    // 256 m of map in cells of 2 m.
    private const int Cells = 128 * 128;

    private static readonly RoadTypes Types = new("dirt_road", "footbridge");

    // Not in the order of their distances: the network gives them back as they were given.
    private static readonly FootbridgePier[] Piers =
    [
        new(0, new Mm2(1_000, 10_000), new CellIndex(640)),
        new(890_000, new Mm2(90_000, 10_000), new CellIndex(685)),
        new(400_000, new Mm2(41_000, 10_000), new CellIndex(660)),
    ];

    [Fact]
    public void PiersOf_ASectionNeverGivenAny_IsEmpty()
    {
        var (network, section) = OneSection();

        Assert.Empty(network.PiersOf(section).ToArray());
    }

    [Fact]
    public void PiersOf_GivesThemBackInTheOrderTheyWereGiven()
    {
        var (network, section) = OneSection();

        network.RememberPiers(section, Piers);

        Assert.Equal(Piers, network.PiersOf(section).ToArray());
    }

    [Fact]
    public void PiersOf_DoesNotFollowLaterChangesOfTheCallersArray()
    {
        var (network, section) = OneSection();
        FootbridgePier[] given = [Piers[0]];

        network.RememberPiers(section, given);
        given[0] = Piers[1];

        Assert.Equal([Piers[0]], network.PiersOf(section).ToArray());
    }

    [Fact]
    public void RememberPiers_GrowsTheRevision()
    {
        var (network, section) = OneSection();
        var before = network.Revision;

        network.RememberPiers(section, Piers);

        Assert.True(network.Revision > before);
    }

    [Fact]
    public void PiersOf_FollowTheirSectionWhenAnEarlierOneIsRemoved()
    {
        var (network, first) = OneSection();
        var second = AddStraight(network, 20_000);
        network.RememberPiers(second, Piers);

        network.RemoveSection(first);
        var third = AddStraight(network, 30_000);

        Assert.Equal(Piers, network.PiersOf(second).ToArray());
        Assert.Empty(network.PiersOf(third).ToArray());
    }

    [Theory]
    [InlineData(0, 256_001, 10_000, 0)]
    [InlineData(0, 1_000, -1, 0)]
    [InlineData(0, 1_000, 10_000, Cells)]
    [InlineData(-1, 1_000, 10_000, 0)]
    public void RememberPiers_ThatWouldNotLoad_IsRejectedAndChangesNothing(long distance, int x, int z, int cell)
    {
        var (network, section) = OneSection();
        var before = Hashed(network);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => network.RememberPiers(section, [Piers[0], new(distance, new Mm2(x, z), new CellIndex(cell))]));

        Assert.Equal(before, Hashed(network));
    }

    [Theory]
    [InlineData(1, 41_000, 660)]
    [InlineData(0, 41_001, 660)]
    [InlineData(0, 41_000, 661)]
    public void Hash_NetworksThatDifferInOnePier_Differ(long moreDistance, int x, int cell)
    {
        var (one, oneSection) = OneSection();
        var (other, otherSection) = OneSection();

        one.RememberPiers(oneSection, [Piers[0], Piers[2]]);
        other.RememberPiers(
            otherSection,
            [Piers[0], new(Piers[2].DistanceTenthMm + moreDistance, new Mm2(x, 10_000), new CellIndex(cell))]);

        Assert.NotEqual(Hashed(one), Hashed(other));
    }

    [Fact]
    public void StateVersion_IsTwo()
    {
        ISavableState network = Empty();

        Assert.Equal(2, network.StateVersion);
    }

    [Fact]
    public void RoundTrip_KeepsThePiers()
    {
        var (network, section) = OneSection();
        var other = AddStraight(network, 20_000);
        network.RememberPiers(section, Piers);

        var loaded = Loaded(Hashed(network), version: 2);

        Assert.Equal(Piers, loaded.PiersOf(section).ToArray());
        Assert.Empty(loaded.PiersOf(other).ToArray());
        Assert.Equal(Hashed(network), Hashed(loaded));
    }

    // Version 1 ends each section before the count of its pillars.
    [Fact]
    public void ASaveOfVersion1_LoadsWithoutPiers()
    {
        var (network, section) = OneSection();
        var noPiers = new CanonicalWriter();
        noPiers.WriteCount(0);
        var saved = Hashed(network)[..^noPiers.WrittenBytes.Length];
        var target = Empty();
        var replaced = AddStraight(target, 10_000);
        target.RememberPiers(replaced, Piers);

        Load(target, saved, version: 1);

        Assert.Equal(replaced, section);
        Assert.Empty(target.PiersOf(section).ToArray());
        Assert.Equal(Hashed(network), Hashed(target));
    }

    // Written by a network of twice the side, where the pillar is inside the map.
    [Theory]
    [InlineData(300_000, 0)]
    [InlineData(1_000, Cells)]
    public void ASaveWithAPierOutsideTheMap_IsRejectedAndChangesNothing(int x, int cell)
    {
        var larger = Empty(ChunksPerSide * 2);
        var section = AddStraight(larger, 10_000);
        larger.RememberPiers(section, [new(0, new Mm2(x, 10_000), new CellIndex(cell))]);
        var target = Empty();
        AddStraight(target, 200_000);
        var before = Hashed(target);

        Assert.Throws<InvalidDataException>(() => Load(target, Hashed(larger), version: 2));

        Assert.Equal(before, Hashed(target));
    }

    private static (RoadNetwork Network, RoadSectionId Section) OneSection()
    {
        var network = Empty();

        return (network, AddStraight(network, 10_000));
    }

    private static RoadSectionId AddStraight(RoadNetwork network, int z)
    {
        var (start, end) = (new Mm2(1_000, z), new Mm2(90_000, z));

        return network.AddSection(new(
            network.AddRoad(), network.AddNode(start, 15), network.AddNode(end, 25), 1, 2_000,
            RoadPlanMode.Straight, RoadProfileMode.FixedGrade,
            new Stroke([new(start), new(end)], [new Primitive(0)])));
    }

    private static RoadNetwork Empty(int chunksPerSide = ChunksPerSide) =>
        RoadNetwork.Create(chunksPerSide, chunksPerSide, ChunkSideMm, Types, RoadRulesOfData.Rules);

    private static byte[] Hashed(RoadNetwork network)
    {
        var writer = new CanonicalWriter();
        ((IHashableState)network).WriteState(writer);

        return writer.WrittenBytes.ToArray();
    }

    private static RoadNetwork Loaded(byte[] bytes, int version)
    {
        var network = Empty();
        Load(network, bytes, version);

        return network;
    }

    private static void Load(RoadNetwork target, byte[] bytes, int version)
    {
        var context = new LoadContext();
        ((ISavableState)target).ImportState(new CanonicalReader(bytes), version, context);
        ((ISavableState)target).RebuildDerived(context);
    }

    private sealed class LoadContext : ILoadContext
    {
        public SaveHeader Header => throw new NotSupportedException("This test gives no header.");

        public int[] ResolveContentIds(string table, System.Collections.Generic.IReadOnlyList<string> savedTextIds)
        {
            var resolver = new ContentIdResolver(new ContentAliasTable([]));
            resolver.Register("road_types", Types);

            return resolver.Resolve("roads.network", table, savedTextIds);
        }
    }

    internal sealed class RoadTypes(params string[] textIds) : IContentTable<int>
    {
        public int Count => textIds.Length;

        public bool Contains(int id) => id >= 0 && id < textIds.Length;

        public int IdOf(string textId) => Array.IndexOf(textIds, textId);

        public int Get(int id) => id;

        public string TextIdOf(int id) => textIds[id];

        public string OriginOf(int id) => "base";
    }
}
