using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.MapGeneration;
using Xunit;

namespace TheGrass.Simulation.Tests.MapGeneration;

/// <summary>The static water map and the banks (rules 2 and 7; CA-12a to CA-12d).</summary>
public sealed class StaticWaterMapTests(ITestOutputHelper output)
{
    private const double CellM = 2;
    private const double UnitsPerMetre = 10_000;
    private const double WalkM = 0.5;

    private static readonly string[] Seeds = ["valle-1", "valle-2", "valle-3"];

    [Fact]
    public void Water_HoldsTheCellsOfItsFormsAndNothingElse()
    {
        var map = Valley.Of("valle-1");
        var water = map.Water;

        Assert.Equal(map.Cells(ValleyForm.Channel), water.Channel);
        Assert.Equal(map.Cells(ValleyForm.Wadi), water.Wadis);
        Assert.Equal(map.Cells(ValleyForm.AbandonedMeander), water.Meanders);
        Assert.Equal(map.Cells(ValleyForm.Pond, ValleyForm.PondConnection), water.Pond);
        Assert.All([water.Channel, water.Wadis, water.Meanders, water.Pond], Assert.NotEmpty);
    }

    [Fact]
    public void ChannelCells_AreThoseOfTheChannelAndNotOfTheDryBed()
    {
        var map = Valley.Of("valle-1");
        var line = new ValleyProjection(map.Skeleton.Channel.Line);
        var half = ChunkRelief.HalfChannelOf(MapTestData.Base);

        Assert.All(map.Water.Channel, cell =>
        {
            var at = map.CentreOf(cell);
            Assert.True(line.Over(at, 0).Of(at).Distance <= half);
        });
    }

    [Fact]
    public void EntryAndExit_AreTheCellsOfTheChannelOnTheEdge()
    {
        foreach (var seed in Seeds)
        {
            var map = Valley.Of(seed);
            var water = map.Water;
            var side = map.Relief.SideCells;
            var line = map.Skeleton.Channel.Line;
            var onEdge = water.Channel.Where(cell =>
                cell % side == 0 || cell % side == side - 1 || cell / side == 0 || cell / side == side - 1);

            Assert.NotEmpty(water.Entries);
            Assert.NotEmpty(water.Exits);
            Assert.Equal(onEdge, water.Entries.Concat(water.Exits).Order());
            Assert.All(water.Entries, cell => Assert.True(
                map.CentreOf(cell).DistanceTo(line[0]) < map.CentreOf(cell).DistanceTo(line[line.Count - 1])));
            Assert.All(water.Exits, cell => Assert.True(
                map.CentreOf(cell).DistanceTo(line[line.Count - 1]) < map.CentreOf(cell).DistanceTo(line[0])));
        }
    }

    [Fact]
    public void Channel_IsAsWideAsItsParameterWithinACellAndHasGroundOnBothSides()
    {
        foreach (var seed in Seeds)
        {
            var map = Valley.Of(seed);
            var width = MapTestData.Base.River.ChannelWidthM;

            // The tolerance of the grid: a cell, across its diagonal where the channel runs askew.
            Assert.All(map.ChannelSections(), section =>
                Assert.InRange(section.Left + section.Right, width - CellM, width + (CellM * Math.Sqrt(2))));
        }
    }

    [Fact]
    public void Wadis_AreNoWiderThanTheirMaximum()
    {
        foreach (var seed in Seeds)
        {
            var map = Valley.Of(seed);
            var most = MapTestData.Base.Landforms.MaxWadiWidthM + CellM;

            Assert.All(map.Skeleton.Wadis.Streams, stream => Assert.All(
                Sections(stream.Line, 10),
                section => Assert.True(
                    map.Run(section.At, section.Normal, ValleyForm.Wadi, most)
                    + map.Run(section.At, section.Normal.Reverse(), ValleyForm.Wadi, most) <= most)));
        }
    }

    [Fact]
    public void ChannelBanks_AreFlatEnoughToCrossAnywhere()
    {
        foreach (var seed in Seeds)
        {
            Assert.Empty(Valley.Of(seed).SteepChannelBanks().Take(5));
        }
    }

    [Fact]
    public void EveryWadi_HasAReachWhoseBanksAreFlatEnoughToCross()
    {
        foreach (var seed in Seeds)
        {
            var map = Valley.Of(seed);

            Assert.All(map.Skeleton.Wadis.Streams, stream => Assert.True(
                map.LongestFlatReach(stream.Line) >= MapTestData.Base.River.MinCrossingReachM,
                $"{seed}: {map.LongestFlatReach(stream.Line)} m"));
        }
    }

    [Fact(Explicit = true)]
    public void HundredSeeds_HaveCrossableBanks()
    {
        var failures = new List<string>();
        foreach (var seed in MapTestData.Seeds)
        {
            var map = new Valley(FinishedMaps.Finish(seed, null));
            var steep = map.SteepChannelBanks().Count();
            var reach = map.Skeleton.Wadis.Streams.Min(stream => map.LongestFlatReach(stream.Line));
            if (steep > 0 || reach < MapTestData.Base.River.MinCrossingReachM)
            {
                failures.Add($"{seed}: {steep} steep banks, shortest reach {reach} m");
            }
        }

        failures.ForEach(output.WriteLine);
        Assert.Empty(failures);
    }

    // Points of a line every so many metres, each with its unit normal.
    private static IEnumerable<(MapPoint At, Direction Normal)> Sections(Polyline line, double every)
    {
        for (var distance = every; distance < line.Length - every; distance += every)
        {
            var (segment, fraction) = line.Locate(distance);
            var (a, b) = (line[segment], line[segment + 1]);
            var length = a.DistanceTo(b);
            yield return (
                new MapPoint(a.X + ((b.X - a.X) * fraction), a.Z + ((b.Z - a.Z) * fraction)),
                new Direction((a.Z - b.Z) / length, (b.X - a.X) / length));
        }
    }

    private readonly record struct Direction(double X, double Z)
    {
        public Direction Reverse() => new(-X, -Z);

        public MapPoint From(MapPoint at, double distance) => new(at.X + (X * distance), at.Z + (Z * distance));
    }

    private sealed class Valley(FinishedMap map)
    {
        private static readonly Dictionary<string, Valley> Kept = [];

        public MapSkeleton Skeleton { get; } = map.Draft.Skeleton!;

        public MapRelief Relief { get; } = map.After;

        public StaticWaterMap Water => StaticWaterMap.Of(Skeleton, Relief);

        public static Valley Of(string seed) =>
            Kept.TryGetValue(seed, out var valley) ? valley : Kept[seed] = new Valley(FinishedMaps.Of(seed));

        public int[] Cells(params ValleyForm[] forms) =>
            [.. Enumerable.Range(0, Relief.Forms.Length).Where(cell => forms.Contains(Relief.Forms[cell]))];

        public MapPoint CentreOf(int cell) =>
            new(((cell % Relief.SideCells) + 0.5) * CellM, ((cell / Relief.SideCells) + 0.5) * CellM);

        private int? CellAt(MapPoint at)
        {
            var (column, row) = ((int)Math.Floor(at.X / CellM), (int)Math.Floor(at.Z / CellM));
            var side = Relief.SideCells;
            return column < 0 || row < 0 || column >= side || row >= side ? null : (row * side) + column;
        }

        // How far from a point the cells of a form go on in a direction.
        public double Run(MapPoint at, Direction direction, ValleyForm form, double most)
        {
            var run = 0.0;
            while (run <= most && CellAt(direction.From(at, run + (WalkM / 2))) is { } cell && Relief.Forms[cell] == form)
            {
                run += WalkM;
            }

            return run;
        }

        public IEnumerable<(double Left, double Right)> ChannelSections()
        {
            foreach (var (at, normal) in Sections(Skeleton.Channel.Line, 20))
            {
                var left = Run(at, normal, ValleyForm.Channel, 10);
                var right = Run(at, normal.Reverse(), ValleyForm.Channel, 10);

                // Where the connection of the pond leaves the channel, that side is the connection.
                if (!Touches(at, normal, left, ValleyForm.PondConnection)
                    && !Touches(at, normal.Reverse(), right, ValleyForm.PondConnection))
                {
                    yield return (left, right);
                }
            }
        }

        private bool Touches(MapPoint at, Direction direction, double run, ValleyForm form) =>
            CellAt(direction.From(at, run + (WalkM / 2))) is { } cell && Relief.Forms[cell] == form;

        public IEnumerable<string> SteepChannelBanks()
        {
            foreach (var (at, normal) in Sections(Skeleton.Channel.Line, CellM))
            {
                foreach (var direction in new[] { normal, normal.Reverse() })
                {
                    var edge = Run(at, direction, ValleyForm.Channel, 10);
                    // At the mouth of the connection of the pond the bank is the wall of the connection (rule 2).
                    if (!Touches(at, direction, edge, ValleyForm.PondConnection)
                        && !Touches(at, direction, edge + MapTestData.BankFlatWidthM - (WalkM / 2), ValleyForm.PondConnection)
                        && !IsFlatBank(at, direction, edge))
                    {
                        yield return $"({at.X:F0}, {at.Z:F0})";
                    }
                }
            }
        }

        /// <summary>The longest stretch of a wadi whose two banks are flat enough, in metres.</summary>
        public double LongestFlatReach(Polyline line)
        {
            var (longest, current) = (0.0, 0.0);
            foreach (var (at, normal) in Sections(line, CellM))
            {
                var flat = new[] { normal, normal.Reverse() }.All(direction =>
                    IsFlatBank(at, direction, Run(at, direction, ValleyForm.Wadi, 10)));
                current = flat && CellAt(at) is { } cell && Relief.Forms[cell] == ValleyForm.Wadi ? current + CellM : 0;
                longest = Math.Max(longest, current);
            }

            return longest;
        }

        // From the first cell beyond an edge to the one a node spacing further on.
        private bool IsFlatBank(MapPoint at, Direction direction, double edge)
        {
            if (CellAt(direction.From(at, edge + (WalkM / 2))) is not { } near
                || CellAt(direction.From(at, edge + MapTestData.BankFlatWidthM)) is not { } far || near == far)
            {
                return true;
            }

            var radians = MapTestData.Base.River.MaxCrossingBankSlopeDeg * Math.PI / 180;
            var rise = Math.Abs(Relief.Heights[far] - Relief.Heights[near]) / UnitsPerMetre;
            return rise <= CentreOf(near).DistanceTo(CentreOf(far)) * Math.Tan(radians);
        }
    }
}
