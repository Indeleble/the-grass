using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.MapGeneration;
using Xunit;

namespace TheGrass.Simulation.Tests.MapGeneration;

/// <summary>Side wadis and abandoned meanders (generacion-del-mapa 010; rule 4 and F2).</summary>
public sealed class LandformTests
{
    private const double CellM = 2;
    private const double UnitsPerMetre = 10_000;
    private const int WalkedSeeds = 20;

    private static readonly MapGenerationData Data = MapTestData.Base;

    private static readonly Lazy<IReadOnlyList<Valley>> Valleys =
        new(() => [.. MapTestData.Seeds.Take(WalkedSeeds).Select(s => new Valley(s, Data))]);

    private static double HalfWadi => Data.Landforms.MaxWadiWidthM / 2;

    // CA-12h: as many wadis as the data asks for.
    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(12)]
    public void Wadis_AreAsManyAsTheData(int wanted)
    {
        var data = Data with { Landforms = Data.Landforms with { SideWadis = wanted } };

        Assert.All(MapTestData.Seeds, seed =>
            Assert.Equal(wanted, MapTestData.Draft(seed, data).Skeleton!.Wadis.Streams.Count));
    }

    // CA-12h: none comes near the start flat and its blend.
    [Fact]
    public void Wadis_KeepAwayFromTheStartFlat()
    {
        var keep = Data.Start.StartFlatRadiusM + Data.Start.FinishingBlendWidthM
            + Data.Landforms.MinWadiToStartFlatDistanceM;

        Assert.All(MapTestData.Seeds, seed =>
        {
            var skeleton = MapTestData.Draft(seed).Skeleton!;
            Assert.All(skeleton.Wadis.Streams, wadi => Assert.All(
                Vertices(wadi.Line),
                at => Assert.True(at.DistanceTo(skeleton.Start.Centre) - HalfWadi >= keep, seed)));
        });
    }

    // CA-04c: every pair of the axis falls the minimum gradient, down to the channel across the dry bed.
    [Fact]
    public void Wadis_FallWithoutStoppingDownToTheBed()
    {
        Assert.All(Valleys.Value, valley => Assert.All(valley.Skeleton.Wadis.Streams, wadi =>
        {
            var line = wadi.Line;
            var heights = Vertices(line).Select((at, i) => valley.Bed(wadi, i)).ToList();
            for (var i = 0; i + 1 < line.Count; i++)
            {
                var run = line[i].DistanceTo(line[i + 1]);
                Assert.True(
                    heights[i] - heights[i + 1] >= Units(Data.Landforms.MinWadiGradient * run) - 1,
                    $"{valley.Seed}: vertex {i} falls {heights[i] - heights[i + 1]}");
            }

            var forms = Vertices(line).Select(at => valley.At(at).Form).ToList();
            Assert.Equal(ValleyForm.Channel, forms[^1]);
            Assert.All(forms, form => Assert.True(
                form is ValleyForm.Wadi or ValleyForm.Channel, $"{valley.Seed}: {form} on the axis"));
            Assert.Contains(
                Vertices(line),
                at => valley.At(new MapPoint(at.X + (2 * CellM), at.Z)).Form == ValleyForm.DryBed
                    || valley.At(new MapPoint(at.X, at.Z + (2 * CellM))).Form == ValleyForm.DryBed);
        }));
    }

    // CA-04c: no hole along the axis where the wadi crosses flats. In valle-58 the axis passes 1.26 m from the
    // centre of a cell of the floodplain, farther than the flat floor reaches.
    [Fact]
    public void WadiAxis_OverTheFlats_HasNoHole()
    {
        var valley = new Valley("valle-58", Data);

        Assert.All(valley.Skeleton.Wadis.Streams, wadi => Assert.All(
            Vertices(wadi.Line), at => Assert.True(
                valley.At(at).Form is ValleyForm.Wadi or ValleyForm.Channel, $"{valley.At(at).Form} at {at}")));
    }

    // CA-04c: the terrain follows the bed of the axis.
    [Fact]
    public void WadiCells_OnTheAxis_AreAtItsBed()
    {
        var half = CellM / Math.Sqrt(2);
        var tolerance = Units(Data.Landforms.WadiDepthM * half / HalfWadi);

        Assert.All(Valleys.Value, valley => Assert.All(valley.Skeleton.Wadis.Streams, wadi => Assert.All(
            Enumerable.Range(0, wadi.Line.Count - 1).Where(i => valley.At(wadi.Line[i]).Form == ValleyForm.Wadi),
            i => Assert.InRange(
                valley.At(wadi.Line[i]).Height - valley.BedBeside(wadi, wadi.Line[i]), -tolerance, tolerance))));
    }

    // CA-07e: where the ground falls faster than the wadi must, the bed lies the depth under its sides.
    [Trait("Category", "Slow")]
    [Fact]
    public void Wadi_OnATerrace_IsItsDepthUnderTheSides()
    {
        var measured = 0;
        Assert.All(Valleys.Value, valley => Assert.All(valley.Skeleton.Wadis.Streams, wadi =>
        {
            for (var i = 3; i + 3 < wadi.Line.Count; i++)
            {
                // Away from the edges of the terrace, where the cells of a scarp and of a terrace meet.
                if (new[] { i - 2, i, i + 2 }.SelectMany(v => Sides(valley, wadi.Line, v))
                    .Any(cell => cell.Form != ValleyForm.Terrace))
                {
                    continue;
                }

                var sides = Sides(valley, wadi.Line, i).ToList();
                var depth = ((sides[0].Height + sides[1].Height) / 2) - valley.Bed(wadi, i);
                Assert.InRange(
                    depth, Units(Data.Landforms.WadiDepthM - 0.03), Units(Data.Landforms.WadiDepthM + 0.03));
                measured++;
            }
        }));

        Assert.True(measured > 100, $"only {measured} sections");
    }

    // CA-07c: exactly the meanders of the data, besides the pond.
    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(5)]
    public void Meanders_AreAsManyAsTheData_ClosedAndAwayFromTheChannel(int wanted)
    {
        var data = Data with { Landforms = Data.Landforms with { AbandonedMeanders = wanted } };

        Assert.All(MapTestData.Seeds.Take(WalkedSeeds), seed =>
        {
            var valley = new Valley(seed, data);
            var arcs = valley.Skeleton.Meanders.Arcs;
            Assert.Equal(wanted, arcs.Count);
            Assert.All(arcs, arc =>
            {
                foreach (var (at, cell) in valley.Around(arc.Centre, data.Landforms.MeanderRadiusM + 10)
                    .Where(c => c.Cell.Form == ValleyForm.AbandonedMeander))
                {
                    foreach (var beside in Beside(at).Select(valley.At))
                    {
                        Assert.NotEqual(ValleyForm.Channel, beside.Form);

                        // The way out, if any, is over the bank of the channel.
                        if (beside.Form != ValleyForm.AbandonedMeander)
                        {
                            Assert.True(
                                beside.Height - valley.Ground(at) >= Units(data.River.ChannelDepthM), seed);
                        }
                    }
                }
            });
        });
    }

    // CA-07d: the arc and its width, within the tolerance of the grid.
    [Fact]
    public void Meander_IsAnArcOfItsRadiusAndWidth()
    {
        var (radius, half) = (Data.Landforms.MeanderRadiusM, Data.Landforms.MeanderWidthM / 2);
        var slack = CellM / Math.Sqrt(2);
        var floor = Units(Data.Valley.FloodplainHeightAboveChannelM - Data.Landforms.MeanderDepthM);

        Assert.All(Valleys.Value, valley => Assert.All(valley.Skeleton.Meanders.Arcs, arc =>
        {
            Assert.All(Vertices(arc.Line), at =>
            {
                Assert.InRange(at.DistanceTo(arc.Centre), radius - slack, radius + slack);
                Assert.Equal(ValleyForm.AbandonedMeander, valley.At(at).Form);
            });
            Assert.All(
                valley.Around(arc.Centre, radius + 10).Where(c => c.Cell.Form == ValleyForm.AbandonedMeander),
                c =>
                {
                    Assert.InRange(c.At.DistanceTo(arc.Centre), radius - half - slack, radius + half + slack);
                    Assert.InRange(c.Cell.Height - valley.Ground(c.At) - floor, -1, 1);
                });
        }));
    }

    // CA-05d and CA-12f: down a scarp the bed of a wadi falls as the scarp does, and the wall climbs square to that
    // fall, so both slopes add up to no more than the ground may have, on every stretch (historia 024).
    [Fact]
    public void WadiWalls_OverAScarp_AreNoSteeperThanTheGroundMayBe()
    {
        var skeleton = MapTestData.Draft(MapTestData.Seeds[0]).Skeleton!;
        var most = Math.Tan(Data.Valley.MaxNaturalSlopeDeg * Math.PI / 180);
        var (steepest, worst) = (0.0, 0.0);

        foreach (var wadi in skeleton.Wadis.Streams)
        {
            var (head, mouth) = (wadi.Line[0], wadi.Line[wadi.Line.Count - 1]);
            var length = head.DistanceTo(mouth);
            var (x, z) = ((mouth.X - head.X) / length, (mouth.Z - head.Z) / length);
            var step = length / (wadi.Line.Count - 1);
            for (var i = 0; i + 1 < wadi.Line.Count; i++)
            {
                // Two points of the wall, at 2 and 3.5 m square to the middle of the stretch, under high ground.
                var along = (i + 0.5) * step;
                double Height(double aside) => skeleton.Wadis.Carve(
                    new ProfileSample(1_000, ValleyForm.Terrace, 1),
                    new MapPoint(head.X + (x * along) - (z * aside), head.Z + (z * along) + (x * aside)),
                    0).Height;

                var fall = (wadi.Beds[i] - wadi.Beds[i + 1]) / step;
                var wall = (Height(3.5) - Height(2)) / 1.5;
                steepest = Math.Max(steepest, fall);

                Assert.True(wall > 0, $"no wall: {wall}");
                worst = Math.Max(worst, Math.Sqrt((wall * wall) + (fall * fall)));
            }
        }

        Assert.InRange(worst, 0, most + 1e-9);

        // The case is there: somewhere a wadi goes down a scarp.
        var scarp = Math.Tan(Data.TechnicalShape.TargetScarpSlopeDeg * Math.PI / 180);
        Assert.True(steepest >= 0.9 * scarp, $"steepest bed {steepest}");
    }

    // CA-12d and CA-04b: at a mouth, a cell of dry bed and its neighbour in the wadi differ by what the wadi is
    // under the dry bed and by what the valley falls between them, and the two together are a bank (historia 025).
    [Theory]
    [InlineData(0.0005)]
    [InlineData(0.005)]
    public void WadiMouth_LeavesRoomForTheFallOfTheValley(double gradient)
    {
        var data = Data with { River = Data.River with { MinChannelGradient = gradient } };
        var bank = CellM * Math.Tan(data.River.MaxCrossingBankSlopeDeg * Math.PI / 180);

        Assert.All(MapTestData.Seeds.Take(WalkedSeeds), seed =>
        {
            var skeleton = MapTestData.Draft(seed, data).Skeleton!;
            var fall = CellM * (skeleton.ElevationAt(0) - skeleton.ElevationAt(1));

            Assert.All(skeleton.Wadis.Streams, wadi => Assert.InRange(
                data.River.ChannelDepthM - wadi.Beds[^1] + fall, 0, bank));
        });
    }

    // The two cells at the surface, square to the wadi at a vertex.
    private static IEnumerable<Cell> Sides(Valley valley, Polyline line, int vertex)
    {
        var (a, b, at) = (line[vertex - 1], line[vertex + 1], line[vertex]);
        var (x, z) = ((b.X - a.X) / a.DistanceTo(b), (b.Z - a.Z) / a.DistanceTo(b));
        var aside = HalfWadi + CellM;
        yield return valley.At(new MapPoint(at.X - (z * aside), at.Z + (x * aside)));
        yield return valley.At(new MapPoint(at.X + (z * aside), at.Z - (x * aside)));
    }

    private static IEnumerable<MapPoint> Vertices(Polyline line) => Enumerable.Range(0, line.Count).Select(i => line[i]);

    private static IEnumerable<MapPoint> Beside(MapPoint at) =>
    [
        new(at.X - CellM, at.Z), new(at.X + CellM, at.Z), new(at.X, at.Z - CellM), new(at.X, at.Z + CellM),
    ];

    private static int Units(double metres) => (int)Math.Floor((metres * UnitsPerMetre) + 0.5);

    private sealed record Cell(int Height, ValleyForm Form);

    private sealed class Valley
    {
        private readonly MapGenerationData _data;
        private readonly ChunkRelief _relief;
        private readonly ValleyProjection.Window _axis;
        private readonly Dictionary<int, ReliefCells> _chunks = [];

        public Valley(string seed, MapGenerationData data)
        {
            Seed = seed;
            _data = data;
            Skeleton = MapTestData.Draft(seed, data).Skeleton!;
            _relief = new ChunkRelief(Skeleton, data);
            var middle = data.River.MapSizeM / 2.0;
            _axis = new ValleyProjection(Skeleton.Axis.Line).Over(new MapPoint(middle, middle), 2 * middle);
        }

        public string Seed { get; }

        public MapSkeleton Skeleton { get; }

        public int Ground(MapPoint at) => Units(Skeleton.ElevationAt(_axis.Of(Centre(at)).Abscissa));

        public int Bed(DryStream wadi, int vertex) =>
            Units(Skeleton.ElevationAt(_axis.Of(wadi.Line[vertex]).Abscissa) + wadi.Beds[vertex]);

        // The bed where the centre of the cell of a point falls on the axis of the wadi: down a scarp the bed falls
        // a third of a metre between a point and the centre of its cell.
        public int BedBeside(DryStream wadi, MapPoint point)
        {
            var centre = Centre(point);
            var (_, fraction) = Polyline.ToSegment(centre, wadi.Line[0], wadi.Line[wadi.Line.Count - 1]);
            var (segment, between) = wadi.Line.Locate(fraction * wadi.Line.Length);
            var bed = wadi.Beds[segment] + ((wadi.Beds[segment + 1] - wadi.Beds[segment]) * between);
            return Units(Skeleton.ElevationAt(_axis.Of(centre).Abscissa) + bed);
        }

        public Cell At(MapPoint point)
        {
            var side = ChunkRelief.SideCellsOf(_data);
            var (column, row) = ((int)(point.X / CellM), (int)(point.Z / CellM));
            var chunk = ChunkRelief.ChunkOf(column, row, side);
            if (!_chunks.TryGetValue(chunk, out var cells))
            {
                _chunks[chunk] = cells = _relief.Compute(chunk);
            }

            var index = ChunkRelief.IndexInChunk(column, row);
            return new Cell(cells.Heights[index], cells.Forms[index]);
        }

        public IEnumerable<(MapPoint At, Cell Cell)> Around(MapPoint centre, double reach)
        {
            for (var z = Centre(centre).Z - reach; z <= centre.Z + reach; z += CellM)
            {
                for (var x = Centre(centre).X - reach; x <= centre.X + reach; x += CellM)
                {
                    var at = Centre(new MapPoint(x, z));
                    yield return (at, At(at));
                }
            }
        }

        private static MapPoint Centre(MapPoint point) =>
            new((Math.Floor(point.X / CellM) + 0.5) * CellM, (Math.Floor(point.Z / CellM) + 0.5) * CellM);
    }
}
