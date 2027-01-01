using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.World.Terraforming;
using Xunit;
using State = TheGrass.Simulation.Roads.RoadSectionState;

namespace TheGrass.Simulation.Tests.Roads;

public sealed class RoadNetworkSavingTests
{
    private const int ChunksPerSide = 4;
    private const int ChunkSideMm = 64_000;
    private const int WidthMm = 3_000;

    private static readonly RoadTypes Types = new("dirt_road", "gravel_road");

    [Fact]
    public void SystemId_IsThatOfTheNetwork()
    {
        ISavableState network = Empty();

        Assert.Equal("roads.network", network.SystemId);
    }

    [Fact]
    public void Hash_IsTheBytesOfTheTypedExport()
    {
        var (network, _) = Scene();
        var expected = new CanonicalWriter();
        network.WriteState(expected, Types);

        Assert.Equal(expected.WrittenBytes.ToArray(), Hashed(network));
    }

    [Fact]
    public void ExportAndSnapshot_AreTheBytesOfTheHash()
    {
        var (network, _) = Scene();
        var exported = new CanonicalWriter();
        var captured = new CanonicalWriter();

        ((ISavableState)network).ExportState(exported);
        ((ISavableState)network).CaptureForSave(new SnapshotArena()).WriteState(captured);

        Assert.NotEmpty(exported.WrittenBytes.ToArray());
        Assert.Equal(Hashed(network), exported.WrittenBytes.ToArray());
        Assert.Equal(Hashed(network), captured.WrittenBytes.ToArray());
    }

    [Fact]
    public void RoundTrip_GivesTheSameSections()
    {
        var (network, sections) = Scene();

        var loaded = Loaded(network);

        Assert.Equal(network.SectionIds, loaded.SectionIds);
        foreach (var id in sections)
        {
            var (before, after) = (network.Section(id), loaded.Section(id));
            Assert.Equal(before with { Stroke = after.Stroke }, after);
            Assert.Equal(before.Stroke.Points.ToArray(), after.Stroke.Points.ToArray());
            Assert.Equal(before.Stroke.Primitives.ToArray(), after.Stroke.Primitives.ToArray());
            Assert.Equal(network.WorkOrderOf(id), loaded.WorkOrderOf(id));
            Assert.Equal(network.ReplacementOf(id), loaded.ReplacementOf(id));
        }
    }

    [Fact]
    public void RoundTrip_GivesTheSameNodes()
    {
        var (network, sections) = Scene();

        var loaded = Loaded(network);

        Assert.Equal(network.SectionIds, loaded.SectionIds);
        foreach (var section in sections.Select(network.Section))
        {
            Assert.Equal(network.Node(section.Start), loaded.Node(section.Start));
            Assert.Equal(network.Node(section.End), loaded.Node(section.End));
        }
    }

    [Theory]
    [InlineData(false, State.ConfirmedNotStarted)]
    [InlineData(true, State.UnderConstruction)]
    public void RoundTrip_ABlockedSectionReturnsWhereItCameFrom(bool start, State origin)
    {
        var network = Empty();
        var section = AddStraight(network, network.AddRoad(), 1_000);
        if (start)
        {
            network.Transition(section, State.UnderConstruction);
        }

        network.Transition(section, State.Blocked);

        var loaded = Loaded(network);

        Assert.Equal([section], loaded.SectionIds);
        loaded.Transition(section, origin);
        Assert.Equal(origin, loaded.Section(section).Condition.State);
    }

    [Fact]
    public void RoundTrip_TheRoadsKeepTheirSections()
    {
        var (network, _) = Scene();
        var road = network.Section(network.SectionIds[0]).Road;

        var loaded = Loaded(network);

        Assert.Equal(network.SectionsOf(road).ToArray(), loaded.SectionsOf(road).ToArray());
    }

    [Fact]
    public void RebuildDerived_GivesTheSameAxes()
    {
        var (network, sections) = Scene();

        var loaded = Loaded(network);

        Assert.Equal(network.SectionIds, loaded.SectionIds);
        foreach (var id in sections)
        {
            Assert.Equal(network.Axis(id).ToArray(), loaded.Axis(id).ToArray());
        }
    }

    [Fact]
    public void RebuildDerived_GivesTheSameChunks()
    {
        var (network, _) = Scene();

        var loaded = Loaded(network);

        Assert.Equal(Chunks(network), Chunks(loaded));
    }

    [Fact]
    public void RebuildDerived_OverANetworkInUse_KeepsNothingOfIt()
    {
        var (network, _) = Scene();
        var target = Empty();
        AddStraight(target, target.AddRoad(), 250_000);

        Load(target, Hashed(network));

        Assert.Equal(Chunks(network), Chunks(target));
        Assert.Equal(Hashed(network), Hashed(target));
    }

    [Fact]
    public void AfterLoading_TheNextIdsAreThoseWithoutSaving()
    {
        var (network, _) = Scene();

        var loaded = Loaded(network);

        Assert.Equal(NextIds(network), NextIds(loaded));
    }

    [Fact]
    public void MissingRoadType_IsRecordedByTheResolverAndRefusesTheSection()
    {
        var (network, _) = Scene();
        var context = new ResolvingLoadContext(new RoadTypes("dirt_road"));

        Assert.Throws<InvalidDataException>(
            () => ((ISavableState)Empty()).ImportState(new CanonicalReader(Hashed(network)), 2, context));

        Assert.Equal(
            [new MissingContentId("roads.network", "road_types", "gravel_road")], context.Resolver.Missing);
    }

    [Fact]
    public void RenamedRoadType_LoadsUnderItsNewName()
    {
        var (network, sections) = Scene();
        var renamed = new RoadTypes("dirt_road", "stone_road");
        var target = RoadNetwork.Create(ChunksPerSide, ChunksPerSide, ChunkSideMm, renamed, RoadRulesOfData.Rules);
        var context = new ResolvingLoadContext(
            renamed, new ContentAlias("road_types", "gravel_road", "stone_road"));

        ((ISavableState)target).ImportState(new CanonicalReader(Hashed(network)), 2, context);

        Assert.Equal(network.SectionIds, target.SectionIds);
        Assert.Equal(1, target.Section(sections[1]).TypeId);
    }

    [Fact]
    public void TruncatedSection_AtAnyLength_IsRejected()
    {
        var (network, _) = Scene();
        var bytes = Hashed(network);

        Assert.NotEmpty(bytes);
        for (var length = 0; length < bytes.Length; length++)
        {
            var cut = bytes[..length];
            Assert.Throws<InvalidDataException>(() => Load(Empty(), cut));
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void UnreadableVersion_IsRejected(int version)
    {
        var (network, _) = Scene();
        var target = Empty();

        Assert.Throws<InvalidDataException>(() => target.ImportState(
            new CanonicalReader(Hashed(network)), version, new ResolvingLoadContext(Types)));
    }

    [Fact]
    public void RejectedSection_ChangesNothing()
    {
        var (network, _) = Scene();
        var bytes = Hashed(network);
        var target = Empty();
        AddStraight(target, target.AddRoad(), 250_000);
        var before = Hashed(target);

        Assert.NotEmpty(bytes);
        Assert.Throws<InvalidDataException>(() => Load(target, bytes[..^1]));

        Assert.Equal(before, Hashed(target));
    }

    // A section in every state, a blocked one of each kind, a cut one under replacement, an arc with anchors and
    // heights, and a work order; the second section is the only one of the second type.
    private static (RoadNetwork Network, IReadOnlyList<RoadSectionId> Sections) Scene()
    {
        var network = Empty();
        var road = network.AddRoad();
        var sections = new List<RoadSectionId>
        {
            AddStraight(network, road, 1_000),
            AddArc(network, network.AddRoad(), typeId: 1),
        };
        network.RememberWorkOrder(sections[0], new WorkOrderId(7));

        State[][] paths =
        [
            [State.UnderConstruction],
            [State.Blocked],
            [State.UnderConstruction, State.Blocked],
            [State.UnderConstruction, State.Built],
            [State.UnderConstruction, State.Built, State.Cut],
            [State.UnderConstruction, State.Built, State.Dismantling],
            [State.Cancelled],
            [State.UnderConstruction, State.Built, State.Dismantled],
        ];
        for (var i = 0; i < paths.Length; i++)
        {
            var id = AddStraight(network, road, 20_000 + (i * 10_000));
            Array.ForEach(paths[i], state => network.Transition(id, state));
            sections.Add(id);
        }

        sections.AddRange(ReplacedPair(network, road));
        sections.AddRange(SplitPair(network, road));
        network.SetWaterCut(sections[7], true);

        return (network, sections);
    }

    // One being replaced while cut, its replacement still to come, and one already replaced.
    private static RoadSectionId[] ReplacedPair(RoadNetwork network, RoadId road)
    {
        var replaced = AddStraight(network, road, 110_000);
        network.Transition(replaced, State.UnderConstruction);
        network.Transition(replaced, State.Built);
        var done = AddStraight(network, road, 112_000);
        network.Replace(replaced, done);
        network.Transition(done, State.UnderConstruction);
        network.Transition(done, State.Built);

        var waiting = AddStraight(network, road, 120_000);
        network.Transition(waiting, State.UnderConstruction);
        network.Transition(waiting, State.Built);
        network.Transition(waiting, State.Cut);
        var replacement = AddStraight(network, road, 130_000);
        network.Replace(waiting, replacement);

        return [replaced, done, waiting, replacement];
    }

    private static RoadSectionId[] SplitPair(RoadNetwork network, RoadId road)
    {
        var whole = AddStraight(network, road, 140_000);
        var section = network.Section(whole);
        var parts = network.Split(whole, [
            new(road, section.Start, section.End, 0, WidthMm, section.PlanMode, section.ProfileMode, section.Stroke),
        ]);

        return [whole, parts[0]];
    }

    // CA-H057-4: a save from before story 057 holds the parts of a stroke that turned back as they were split then,
    // with the vertex of the way back out of place; it loads as it was saved, byte for byte, and nothing redoes it.
    [Fact]
    public void ASaveWithAStrokeSplitBeforeStory057_LoadsAsItWasSaved()
    {
        var network = Empty();
        var road = network.AddRoad();
        Mm2[] points = [new(80_000, 100_000), new(100_000, 100_000), new(110_000, 100_000), new(104_000, 100_000), new(104_000, 120_000)];
        var (start, end) = (network.AddNode(points[0], 0), network.AddNode(points[^1], 0));
        var split = network.AddSection(Draft(road, start, end, points));
        network.Transition(split, State.UnderConstruction);
        network.Transition(split, State.Built);
        var cut = network.AddNode(new(107_000, 100_000), 0);
        network.Split(split,
        [
            Draft(road, start, cut, [points[0], points[1], points[3], new(107_000, 100_000)]),
            Draft(road, cut, end, [new(107_000, 100_000), points[2], points[4]]),
        ]);

        var loaded = Loaded(network);

        Assert.Equal(Hashed(network), Hashed(loaded));
        Assert.All(network.SectionIds, id => Assert.Equal(network.Axis(id).ToArray(), loaded.Axis(id).ToArray()));
    }

    private static RoadSectionDraft Draft(RoadId road, RoadNodeId start, RoadNodeId end, Mm2[] points) => new(
        road, start, end, 0, WidthMm, RoadPlanMode.Straight, RoadProfileMode.FollowTerrain,
        new Stroke([.. points.Select(point => new StrokePoint(point))], new Primitive[points.Length - 1]));

    private static RoadNetwork Empty() =>
        RoadNetwork.Create(ChunksPerSide, ChunksPerSide, ChunkSideMm, Types, RoadRulesOfData.Rules);

    private static byte[] Hashed(RoadNetwork network)
    {
        var writer = new CanonicalWriter();
        ((IHashableState)network).WriteState(writer);
        return writer.WrittenBytes.ToArray();
    }

    private static RoadNetwork Loaded(RoadNetwork network)
    {
        var loaded = Empty();
        Load(loaded, Hashed(network));
        return loaded;
    }

    private static void Load(RoadNetwork target, byte[] bytes)
    {
        var context = new ResolvingLoadContext(Types);
        target.ImportState(new CanonicalReader(bytes), 2, context);
        target.RebuildDerived(context);
    }

    private static List<string> Chunks(RoadNetwork network) =>
        [.. Enumerable.Range(0, ChunksPerSide * ChunksPerSide)
            .Select(chunk => string.Join(',', network.SectionsInChunk(chunk).Select(id => id.Value)))];

    private static (long Road, long Node, long Section) NextIds(RoadNetwork network)
    {
        var road = network.AddRoad();
        var node = network.AddNode(new Mm2(1_000, 240_000), 0);
        var section = AddStraight(network, road, 245_000);
        return (road.Value, node.Value, section.Value);
    }

    private static RoadSectionId AddStraight(RoadNetwork network, RoadId road, int z)
    {
        var (start, end) = (new Mm2(1_000, z), new Mm2(90_000, z));
        return network.AddSection(new(
            road, network.AddNode(start, 15), network.AddNode(end, 25), 0, WidthMm,
            RoadPlanMode.Straight, RoadProfileMode.FollowTerrain,
            new Stroke([new(start), new(end)], [new Primitive(0)])));
    }

    private static RoadSectionId AddArc(RoadNetwork network, RoadId road, int typeId)
    {
        var (start, end) = (new Mm2(130_000, 120_000), new Mm2(190_000, 120_000));
        var from = network.AddNode(start, -5);
        var to = network.AddNode(end, 40);
        var stroke = new Stroke(
            [new(start, new Anchor(AnchorKind.Node, from.Value), -5), new(end, new Anchor(AnchorKind.Segment, 1), 40)],
            [new Primitive(10_000)]);
        return network.AddSection(new(
            road, from, to, typeId, WidthMm, RoadPlanMode.Curve, RoadProfileMode.FixedGrade, stroke));
    }

    private sealed class ResolvingLoadContext : ILoadContext
    {
        public ResolvingLoadContext(RoadTypes types, params ContentAlias[] aliases)
        {
            Resolver = new ContentIdResolver(new ContentAliasTable(aliases));
            Resolver.Register("road_types", types);
        }

        public ContentIdResolver Resolver { get; }

        public SaveHeader Header => throw new NotSupportedException("This test gives no header.");

        public int[] ResolveContentIds(string table, IReadOnlyList<string> savedTextIds) =>
            Resolver.Resolve("roads.network", table, savedTextIds);
    }

    private sealed class RoadTypes(params string[] textIds) : IContentTable<int>
    {
        public int Count => textIds.Length;

        public bool Contains(int id) => id >= 0 && id < textIds.Length;

        public int IdOf(string textId) => Array.IndexOf(textIds, textId);

        public int Get(int id) => id;

        public string TextIdOf(int id) => textIds[id];

        public string OriginOf(int id) => "base";
    }
}
