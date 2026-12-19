using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Routing;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story caminos 021b: saving of the wear, the mud, the water of the sites and the two steps of the route grid.
public sealed class RoadStatesSavingTests
{
    private const int Size = 20;
    private const int SectorSide = 8;
    private const int MaxWadeableMm = 500;
    private const int HysteresisMm = 50;

    private static readonly int[] UsedWearCells = [3, 7, 40];
    private static readonly Ratio One = new(1, 1);
    private static readonly Ratio Half = new(1, 2);
    private static readonly RouteGridRule GridRule = new(new(577_350, 1_000_000), Half, Half, SectorSide);

    // CA-C021b-1
    [Fact]
    public void Wear_RoundTrip_KeepsTheUseTheTraversalsOfTheDayAndTheHash()
    {
        var wear = UsedWear();
        var loaded = EmptyWear();
        loaded.AddTraversal(new(999));

        Load(loaded, Hashed(wear));

        Assert.Equal(wear.SiteCount, loaded.SiteCount);
        Assert.All(UsedWearCells, cell =>
        {
            Assert.Equal(wear.UseThousandths(new(cell)), loaded.UseThousandths(new(cell)));
            Assert.Equal(wear.HasPath(new(cell)), loaded.HasPath(new(cell)));
        });
        Assert.Equal(Hashed(wear), Hashed(loaded));
    }

    // CA-C021b-2
    [Fact]
    public void Mud_RoundTrip_KeepsTheMuddyCellsAndTheDaysLeft()
    {
        var (mud, excess) = UsedMud();
        var loaded = EmptyMud(new Excess());

        Load(loaded, Hashed(mud));

        Assert.Equal(Hashed(mud), Hashed(loaded));
        excess.Cells = [];
        mud.CloseDay();
        loaded.CloseDay();
        Assert.False(loaded.IsMuddy(new(5)));
        Assert.True(loaded.IsMuddy(new(9)));
        Assert.Equal(mud.SiteCount, loaded.SiteCount);
    }

    // CA-C021b-3
    [Fact]
    public void SiteWater_RoundTrip_KeepsTheHysteresis()
    {
        var water = new Depths { [11] = 600, [12] = 600 };
        var state = new SiteWaterState();
        RunWater(state, water, 1);

        // Between the two thresholds: 11 stays blocked, and 13, never blocked, stays open.
        water[11] = 480;
        water[13] = 480;
        var loaded = new SiteWaterState();
        Load(loaded, Hashed(state));
        RunWater(loaded, water, 2);

        Assert.True(loaded.IsImpassable(new(11)));
        Assert.True(loaded.IsImpassable(new(12)));
        Assert.False(loaded.IsImpassable(new(13)));
        Assert.Equal(2, loaded.Count);
    }

    [Fact]
    public void SiteWater_Import_PublishesNoChange()
    {
        var state = new SiteWaterState();
        RunWater(state, new Depths { [11] = 600 }, 1);
        var target = new SiteWaterState();
        RunWater(target, new Depths { [30] = 600 }, 1);

        Load(target, Hashed(state));

        Assert.Equal(Hashed(state), Hashed(target));
        Assert.Empty(target.ChangedThisStep.ToArray());
    }

    // CA-C021b-4
    [Fact]
    public void Passability_RoundTrip_KeepsBothChangeSteps()
    {
        var (passability, _, cells) = UsedPassability();
        var loaded = NewPassability(new RouteGrid(Size, Size, GridRule, cells));

        Load(loaded, Hashed(passability));

        Assert.Equal(12, loaded.RouteGridStep);
        Assert.Equal(8, loaded.DailyChangeStep);
    }

    [Fact]
    public void Passability_RebuildDerived_GivesTheIncrementalGridAndZones()
    {
        var cells = new Cells();
        var target = new RouteGrid(Size, Size, GridRule, cells);
        var loaded = NewPassability(target);
        var (passability, grid, _) = UsedPassability(cells);
        Assert.NotEqual(grid.Cells.ToArray(), target.Cells.ToArray());

        Load(loaded, Hashed(passability));

        Assert.Equal(grid.Cells.ToArray(), target.Cells.ToArray());
        Assert.All(Enumerable.Range(0, Size * Size), node =>
        {
            Assert.Equal(passability.ZoneOf(new(node)), loaded.ZoneOf(new(node)));
            Assert.Equal(
                passability.IsMainland(passability.ZoneOf(new(node))), loaded.IsMainland(loaded.ZoneOf(new(node))));
        });
    }

    [Fact]
    public void Passability_RebuildDerived_PublishesNoChange()
    {
        var (passability, _, cells) = UsedPassability();
        var loaded = NewPassability(new RouteGrid(Size, Size, GridRule, cells));
        cells.Muddy.Add((1, 1));
        loaded.Update(3, [new CellIndex(Size + 1)]);
        Assert.NotEmpty(loaded.NodesChangedThisStep.ToArray());

        Load(loaded, Hashed(passability));

        Assert.Empty(loaded.NodesChangedThisStep.ToArray());
        Assert.Empty(loaded.StepsClosedThisStep.ToArray());
        Assert.Empty(loaded.StepsOpenedThisStep.ToArray());
        Assert.All(loaded.SectorsChangedThisStep.ToArray(), word => Assert.Equal(0UL, word));
        Assert.Equal(0, loaded.SectorsRelabelledThisStep);
    }

    // CA-C021b-5
    [Fact]
    public void Wear_ClosingADayAfterLoading_GivesTheSameHash()
    {
        var wear = UsedWear();
        var loaded = EmptyWear();
        Load(loaded, Hashed(wear));

        wear.CloseDay();
        loaded.CloseDay();

        Assert.NotEqual(0, loaded.SiteCount);
        Assert.Equal(Hashed(wear), Hashed(loaded));
    }

    [Fact]
    public void Mud_ClosingADayAfterLoading_GivesTheSameHash()
    {
        var (mud, excess) = UsedMud();
        var loaded = EmptyMud(excess);
        Load(loaded, Hashed(mud));

        excess.Cells = [new(new(20), 5_000)];
        mud.CloseDay();
        loaded.CloseDay();

        Assert.NotEqual(0, loaded.SiteCount);
        Assert.Equal(Hashed(mud), Hashed(loaded));
    }

    [Fact]
    public void SiteWater_ReadingAfterLoading_GivesTheSameHash()
    {
        var water = new Depths { [11] = 600, [12] = 600 };
        var state = new SiteWaterState();
        RunWater(state, water, 1);
        var loaded = new SiteWaterState();
        Load(loaded, Hashed(state));

        water[11] = 480;
        water[12] = 450;
        RunWater(state, water, 2);
        RunWater(loaded, water, 2);

        Assert.Equal(1, loaded.Count);
        Assert.Equal(Hashed(state), Hashed(loaded));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Passability_ClosingADayAfterLoading_GivesTheSameHash(bool hasNewMud)
    {
        var cells = new Cells();
        var target = new RouteGrid(Size, Size, GridRule, cells);
        var loaded = NewPassability(target);
        var (passability, _, _) = UsedPassability(cells);
        Load(loaded, Hashed(passability));

        if (hasNewMud)
        {
            cells.Muddy.Add((15, 15));
        }

        passability.ApplyDailyCosts(step: 1_440);
        loaded.ApplyDailyCosts(step: 1_440);

        Assert.Equal(hasNewMud ? 1_441 : 8, loaded.DailyChangeStep);
        Assert.Equal(Hashed(passability), Hashed(loaded));
    }

    [Fact]
    public void TruncatedSection_AtAnyLength_IsRejected()
    {
        foreach (var (state, fresh) in AllFour())
        {
            var bytes = Hashed(state);
            for (var length = 0; length < bytes.Length; length++)
            {
                var cut = bytes[..length];
                Assert.Throws<InvalidDataException>(() => Load(fresh(), cut));
            }
        }
    }

    [Fact]
    public void RejectedSection_ChangesNothing()
    {
        foreach (var (state, fresh) in AllFour())
        {
            var target = fresh();
            var before = Hashed(target);

            Assert.Throws<InvalidDataException>(() => Load(target, Hashed(state)[..^1]));

            Assert.Equal(before, Hashed(target));
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void UnreadableVersion_IsRejected(int version)
    {
        foreach (var (state, fresh) in AllFour())
        {
            var target = Savable(fresh());

            Assert.Throws<InvalidDataException>(
                () => target.ImportState(new CanonicalReader(Hashed(state)), version, new NoContext()));
        }
    }

    [Fact]
    public void ExportAndSnapshot_AreTheBytesOfTheHash()
    {
        foreach (var (state, _) in AllFour())
        {
            var exported = new CanonicalWriter();
            var captured = new CanonicalWriter();

            Savable(state).ExportState(exported);
            Savable(state).CaptureForSave(new SnapshotArena()).WriteState(captured);

            Assert.Equal(Hashed(state), exported.WrittenBytes.ToArray());
            Assert.Equal(Hashed(state), captured.WrittenBytes.ToArray());
        }
    }

    // Sections that read in full and say what the system never writes.
    [Theory]
    [MemberData(nameof(ImpossibleSections))]
    public void ImpossibleSection_IsRejected(string systemId, Action<CanonicalWriter> write)
    {
        var fresh = AllFour().Single(pair => pair.State.SystemId == systemId).Fresh;
        var writer = new CanonicalWriter();
        write(writer);
        var bytes = writer.WrittenBytes.ToArray();

        Assert.Throws<InvalidDataException>(() => Load(fresh(), bytes));
    }

    public static TheoryData<string, Action<CanonicalWriter>> ImpossibleSections => new()
    {
        { "roads.wear", writer => WriteWear(writer, (7, 1, 0), (3, 1, 0)) },
        { "roads.wear", writer => WriteWear(writer, (3, 1, 0), (3, 1, 0)) },
        { "roads.wear", writer => WriteWear(writer, (-1, 1, 0)) },
        { "roads.wear", writer => WriteWear(writer, (3, -1, 0)) },
        { "roads.wear", writer => WriteWear(writer, (3, 1, -1)) },
        { "roads.mud", writer => WriteMud(writer, (9, 2), (5, 2)) },
        { "roads.mud", writer => WriteMud(writer, (5, 2), (5, 2)) },
        { "roads.mud", writer => WriteMud(writer, (-1, 2)) },
        { "roads.mud", writer => WriteMud(writer, (5, 0)) },
        { "roads.site_water", writer => WriteCells(writer, 12, 11) },
        { "roads.site_water", writer => WriteCells(writer, 11, 11) },
        { "roads.site_water", writer => WriteCells(writer, -1) },
        { "roads.passability", writer => WriteSteps(writer, -1, -1) },
        { "roads.passability", writer => WriteSteps(writer, 5, -1) },
        { "roads.passability", writer => WriteSteps(writer, 5, 6) },
    };

    private static void WriteWear(CanonicalWriter writer, params (int Cell, long Use, int Traversals)[] sites)
    {
        writer.WriteCount(sites.Length);
        foreach (var (cell, use, traversals) in sites)
        {
            writer.Write(cell);
            writer.Write(use);
            writer.Write(traversals);
            writer.Write(false);
        }
    }

    private static void WriteMud(CanonicalWriter writer, params (int Cell, int DaysLeft)[] sites)
    {
        writer.WriteCount(sites.Length);
        foreach (var (cell, daysLeft) in sites)
        {
            writer.Write(cell);
            writer.Write(daysLeft);
        }
    }

    private static void WriteCells(CanonicalWriter writer, params int[] cells)
    {
        writer.WriteCount(cells.Length);
        foreach (var cell in cells)
        {
            writer.Write(cell);
        }
    }

    private static void WriteSteps(CanonicalWriter writer, long routeGridStep, long dailyChangeStep)
    {
        writer.Write(routeGridStep);
        writer.Write(dailyChangeStep);
    }

    private static List<(IHashableState State, Func<IHashableState> Fresh)> AllFour()
    {
        var siteWater = new SiteWaterState();
        RunWater(siteWater, new Depths { [11] = 600, [12] = 600 }, 1);
        var (passability, _, cells) = UsedPassability();

        return
        [
            (UsedWear(), EmptyWear),
            (UsedMud().State, () => EmptyMud(new Excess())),
            (siteWater, () => new SiteWaterState()),
            (passability, () => NewPassability(new RouteGrid(Size, Size, GridRule, cells))),
        ];
    }

    private static WearLayer EmptyWear() => new(PathWearRule.From(new Ratio(1, 20), 2, 1, 50), new Depths());

    // A path, a site with use and traversals of the day, and a site with traversals only.
    private static WearLayer UsedWear()
    {
        var wear = EmptyWear();
        wear.Restore(new(40), 5_000, hasPath: true);
        wear.Restore(new(3), 1_500, hasPath: false);
        wear.AddTraversal(new(3));
        wear.AddTraversal(new(7));
        wear.AddTraversal(new(7));
        return wear;
    }

    private static MudState EmptyMud(Excess excess) => new(MudRule.From(2, 2), new DirtRoads(), excess);

    // Cell 5 has a day left and cell 9 has two.
    private static (MudState State, Excess Excess) UsedMud()
    {
        var excess = new Excess { Cells = [new(new(5), 5_000)] };
        var mud = EmptyMud(excess);
        mud.CloseDay();
        excess.Cells = [new(new(9), 5_000)];
        mud.CloseDay();
        return (mud, excess);
    }

    private static Passability NewPassability(RouteGrid grid) => new(grid, new StepCost(new ToblerTable(), 1_000));

    // Built over flat ground and then changed cell by cell: a closed column cuts the map in two, mud and water
    // change costs, a day closes at step 7 and the grid changes again at step 12.
    private static (Passability State, RouteGrid Grid, Cells Cells) UsedPassability(Cells? given = null)
    {
        var cells = given ?? new Cells();
        var grid = new RouteGrid(Size, Size, GridRule, cells);
        var passability = NewPassability(grid);
        var dirty = new List<CellIndex>();
        for (var z = 0; z < Size; z++)
        {
            cells.Closed.Add((6, z));
            dirty.Add(new((z * Size) + 6));
        }

        cells.Wading.Add((17, 18));
        dirty.Add(new((18 * Size) + 17));
        passability.Update(5, dirty.ToArray());
        cells.Muddy.Add((2, 2));
        passability.ApplyDailyCosts(step: 7);
        cells.Heights[(12, 9)] = 4_000;
        passability.Update(12, [new CellIndex((9 * Size) + 12)]);
        return (passability, grid, cells);
    }

    private static void RunWater(SiteWaterState state, Depths water, long step) =>
        new SiteWaterProcess(state, water, new RoadWadingRule(10, MaxWadeableMm, new Ratio(2, 5)), HysteresisMm, 1)
            .Run(new StepContext(step, 60, default, default, step, One, ClosesDay: false));

    private static ISavableState Savable(IHashableState state) => Assert.IsAssignableFrom<ISavableState>(state);

    private static byte[] Hashed(IHashableState state)
    {
        var writer = new CanonicalWriter();
        state.WriteState(writer);
        return writer.WrittenBytes.ToArray();
    }

    private static void Load(IHashableState target, byte[] bytes)
    {
        var savable = Savable(target);
        savable.ImportState(new CanonicalReader(bytes), 1, new NoContext());
        savable.RebuildDerived(new NoContext());
    }

    private sealed class NoContext : ILoadContext
    {
        public SaveHeader Header => throw new NotSupportedException("This test gives no header.");

        public int[] ResolveContentIds(string table, IReadOnlyList<string> savedTextIds) =>
            throw new NotSupportedException("These states name no content.");
    }

    private sealed class Depths : Dictionary<int, int>, IWaterDepthPort, IWearWater
    {
        public ReadOnlySpan<CellDepth> CellsDeeperThan(int depthMm) =>
            this.Where(pair => pair.Value > depthMm).OrderBy(pair => pair.Key)
                .Select(pair => new CellDepth(new(pair.Key), pair.Value)).ToArray();

        public int DepthMm(CellIndex cell) => this.GetValueOrDefault(cell.Value);
    }

    private sealed class Excess : IDayExcess
    {
        public CellExcess[] Cells { get; set; } = [];

        public ReadOnlySpan<CellExcess> OfClosingDay() => Cells;
    }

    private sealed class DirtRoads : IMudGround
    {
        public MudGround At(CellIndex cell) => new(IsDirtRoad: true, IsMudSubstrate: false, IsFootbridge: false);
    }

    private sealed class Cells : IRouteCellSource
    {
        public Dictionary<(int X, int Z), int> Heights { get; } = [];

        public HashSet<(int X, int Z)> Closed { get; } = [];

        public HashSet<(int X, int Z)> Wading { get; } = [];

        public HashSet<(int X, int Z)> Muddy { get; } = [];

        public bool HasEastWall(int x, int z) => false;

        public bool HasSouthWall(int x, int z) => false;

        public CellOccupancy Occupancy(int x, int z) =>
            Closed.Contains((x, z)) ? CellOccupancy.NoWalking : CellOccupancy.None;

        public bool IsWaterImpassable(int x, int z) => false;

        public bool IsWading(int x, int z) => Wading.Contains((x, z));

        public int WalkedHeightTenthMm(int x, int z) => Heights.GetValueOrDefault((x, z));

        public bool IsBuiltRoad(int x, int z) => false;

        public bool IsSameBuiltRoad(int x, int z, int otherX, int otherZ) => false;

        public bool IsMuddy(int x, int z) => Muddy.Contains((x, z));

        public Ratio SurfaceFactor(int x, int z) => One;

        public Ratio VegetationFactor(int x, int z) => One;
    }
}
