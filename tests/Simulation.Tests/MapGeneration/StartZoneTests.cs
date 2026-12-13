using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.MapGeneration;
using Xunit;

namespace TheGrass.Simulation.Tests.MapGeneration;

/// <summary>Start point, flat, pond and outcrop site (generacion-del-mapa 009; rule 3, F3 and F4).</summary>
public sealed class StartZoneTests
{
    private const double CellM = 2;
    private const double UnitsPerMetre = 10_000;

    private static readonly MapGenerationData Data = MapTestData.Base;

    private static readonly Lazy<IReadOnlyList<Zone>> Zones = new(() => [.. MapTestData.Seeds.Select(s => Zone.Of(s, Data))]);

    // CA-05e: the axis point nearest to the centre is in a curve and the start is on its outer bank.
    [Fact]
    public void StartPoint_IsOnTheOuterBankOfACurve()
    {
        Assert.All(Zones.Value, zone =>
        {
            var line = zone.Skeleton.Axis.Line;
            var centre = Centre(Data);
            var nearest = Enumerable.Range(0, line.Count).MinBy(i => line[i].DistanceTo(centre));
            // The radius at the vertex itself: the curvature of the two halves part a few metres away.
            var (a, b, c) = (line[nearest - 1], line[nearest], line[nearest + 1]);
            var cross = Cross(a, b, c);
            var radius = a.DistanceTo(b) * b.DistanceTo(c) * c.DistanceTo(a) / (2 * Math.Abs(cross));
            var start = zone.Project(zone.Skeleton.Start.Centre);

            Assert.True(
                radius <= 1.02 * Data.TechnicalShape.MaxStartCurveRadiusM, $"{zone.Seed}: radius {radius:F0}");
            Assert.True(start.Positive != cross > 0, $"{zone.Seed}: the start is on the inner bank");
        });
    }

    // CA-05e: no floodplain before the first scarp, which is no wider than escarpe_lecho.
    [Fact]
    public void StartPerpendicular_GoesFromTheDryBedToTheScarp()
    {
        var valley = Data.Valley;
        var widestScarp = (valley.FloodplainHeightAboveChannelM + valley.TerraceStepHeightM - Data.River.ChannelDepthM)
            / Tangent(valley.MinScarpSlopeDeg);

        Assert.All(Zones.Value, zone =>
        {
            var start = zone.Project(zone.Skeleton.Start.Centre);
            var outer = start.Positive ? 1 : -1;
            var forms = new List<(ValleyForm Form, double Distance)>();
            for (var d = (valley.DryBedWidthM / 2) + CellM; d < start.Distance; d += CellM)
            {
                var (column, row) = CellOf(zone.Skeleton.Axis.PointAt(start.Abscissa, outer * d));
                forms.Add((zone.At(column, row).Form, d));
            }

            Assert.DoesNotContain(forms, f => f.Form == ValleyForm.Floodplain);
            var scarp = forms.Where(f => f.Form == ValleyForm.Scarp).ToList();
            Assert.NotEmpty(scarp);
            Assert.True(scarp[^1].Distance - scarp[0].Distance <= widestScarp + CellM, zone.Seed);
        });
    }

    // CA-05e and CA-09b: how far from the axis and from the centre of the map.
    [Fact]
    public void StartPoint_IsWithinItsDistances()
    {
        var (valley, start) = (Data.Valley, Data.Start);
        var fit = start.StartFlatRadiusM + start.FinishingBlendWidthM;
        var bed = (valley.DryBedWidthM / 2)
            + ((valley.FloodplainHeightAboveChannelM + valley.TerraceStepHeightM - Data.River.ChannelDepthM)
            / Tangent(valley.MinScarpSlopeDeg));

        Assert.All(Zones.Value, zone =>
        {
            var projected = zone.Project(zone.Skeleton.Start.Centre);
            var centreSide = zone.Project(Centre(Data)).Positive == projected.Positive;
            var widest = centreSide ? bed + valley.TerraceWidthM - fit : bed + fit;

            // Positions are measured with half a cell diagonal (ADR-0009 D9).
            Assert.True(
                projected.Distance <= widest + (CellM / Math.Sqrt(2)), $"{zone.Seed}: {projected.Distance:F1}");
            Assert.True(
                zone.Skeleton.Start.Centre.DistanceTo(Centre(Data)) <= start.MaxStartToCentreDistanceM, zone.Seed);
        });
    }

    // CA-14: the exact distance, then the row, then the column.
    [Fact]
    public void Nearest_BreaksTiesByRowThenColumn()
    {
        Assert.Equal((49, 49), StartPoint.Nearest([(50, 50), (49, 50), (50, 49), (49, 49)], 100));
        Assert.Equal((50, 49), StartPoint.Nearest([(49, 50), (50, 49), (50, 50)], 100));
        Assert.Equal((52, 50), StartPoint.Nearest([(40, 40), (52, 50), (50, 55)], 100));
    }

    // CA-10a: F3.
    [Fact]
    public void Bench_IsTheMarginOverTheChannel()
    {
        Assert.All(Zones.Value, zone =>
        {
            var lowest = zone.Disc(Data.Start.StartFlatRadiusM).Min(cell => cell.Height);
            var abscissa = zone.Project(zone.Skeleton.Start.Centre).Abscissa;
            var channel = Units(zone.Skeleton.ElevationAt(abscissa));

            Assert.True(StartBench.IsDry(lowest, channel, Data.Start.MinStartTerraceHeightM), zone.Seed);
        });
    }

    // CA-10b: heights in multiples of 0.25 m, the lowest exactly at the margin.
    [Theory]
    [InlineData(10.0, 7.0, 3.0, true)]
    [InlineData(9.75, 7.0, 3.0, false)]
    [InlineData(10.25, 7.0, 3.0, true)]
    public void IsDry_AcceptsTheBoundary(double lowestM, double channelM, double marginM, bool dry)
    {
        Assert.Equal(dry, StartBench.IsDry(Units(lowestM), Units(channelM), marginM));
    }

    [Fact]
    public void Bench_CoversItsRadius()
    {
        var bench = new StartBench(new MapPoint(100, 100), 60);

        Assert.True(bench.Covers(new MapPoint(160, 100)));
        Assert.False(bench.Covers(new MapPoint(161, 100)));
    }

    // CA-07a: the pond lies in the dry bed or the floodplain and is within reach of the start.
    [Fact]
    public void Pond_IsReachableAndSurroundedByTheValleyBottom()
    {
        Assert.All(Zones.Value, zone =>
        {
            var pond = zone.PondCells();
            Assert.NotEmpty(pond);

            var nearest = pond.Min(c => Middle(c.Column, c.Row).DistanceTo(zone.Skeleton.Start.Centre));
            Assert.True(nearest <= Data.Start.MaxPondToStartDistanceM, $"{zone.Seed}: {nearest:F0} m");

            var around = pond.SelectMany(c => Neighbours(c.Column, c.Row))
                .Select(n => zone.At(n.Column, n.Row))
                .Where(c => c.Form is not (ValleyForm.Pond or ValleyForm.PondConnection))
                .Select(c => c.Form)
                .Distinct();
            Assert.All(around, form => Assert.True(
                form is ValleyForm.Channel or ValleyForm.DryBed or ValleyForm.Floodplain or ValleyForm.Scarp,
                $"{zone.Seed}: {form} beside the pond"));
        });
    }

    // CA-07b: the floor is the depth under the channel bed, and the connection is as the channel.
    [Trait("Category", "Slow")]
    [Fact]
    public void Pond_IsDeeperThanTheChannelAndJoinedToIt()
    {
        Assert.All(Zones.Value, zone =>
        {
            var pond = zone.PondCells();
            var floor = pond.Min(c => c.Height - zone.GroundAt(c.Column, c.Row));
            Assert.InRange(floor, -Units(Data.Landforms.PondDepthM) - 1, -Units(Data.Landforms.PondDepthM) + 1);

            var seen = pond.Select(c => (c.Column, c.Row)).ToHashSet();
            var open = new Stack<(int Column, int Row)>(seen);
            var connection = new List<(int Column, int Row)>();
            var joined = false;
            while (open.Count > 0)
            {
                var (column, row) = open.Pop();
                foreach (var next in Neighbours(column, row))
                {
                    var form = zone.At(next.Column, next.Row).Form;
                    joined |= form == ValleyForm.Channel;
                    if (form == ValleyForm.PondConnection && seen.Add(next))
                    {
                        connection.Add(next);
                        open.Push(next);
                    }
                }
            }

            Assert.True(joined, $"{zone.Seed}: the pond does not reach the channel");
            Assert.NotEmpty(connection);
            Assert.All(connection, c => Assert.InRange(
                zone.At(c.Column, c.Row).Height - zone.GroundAt(c.Column, c.Row), -1, 1));
        });
    }

    // CA-09c: radii of 30 and 150 m, with the rest of the data compatible.
    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(30, 250, 600, 800)]
    [InlineData(150, 400, 700, 900)]
    public void ExtremeRadius_StillFitsInTheTerrace(
        double radius, double terraceWidth, double toCentre, double toOutcrop)
    {
        var data = Data with
        {
            Start = Data.Start with { StartFlatRadiusM = radius, MaxStartToCentreDistanceM = toCentre },
            Valley = Data.Valley with { TerraceWidthM = terraceWidth },
            Outcrops = Data.Outcrops with { MaxOutcropToStartDistanceM = toOutcrop },
        };
        var fit = radius + data.Start.FinishingBlendWidthM;

        Assert.All(MapTestData.Seeds.Take(20), seed =>
        {
            var zone = Zone.Of(seed, data);

            Assert.All(zone.Disc(fit), cell => Assert.Equal((ValleyForm.Terrace, 1), (cell.Form, (int)cell.Level)));
            Assert.True(zone.Skeleton.Start.Centre.DistanceTo(Centre(data)) <= toCentre, seed);
            Assert.True(
                zone.Skeleton.Start.OutcropSite.DistanceTo(zone.Skeleton.Start.Centre) <= toOutcrop, seed);
            Assert.Equal(radius, zone.Skeleton.Bench.RadiusM);
            var steepest = Tangent(data.Start.MaxStartSlopeDeg) * CellM * UnitsPerMetre;
            Assert.All(zone.DiscCells(radius), c => Assert.True(
                Math.Abs(zone.At(c.Column + 1, c.Row).Height - zone.At(c.Column, c.Row).Height) <= steepest, seed));
        });
    }

    // Rule 3: the start outcrop goes on the nearest hillside, within its distance.
    [Fact]
    public void OutcropSite_IsOnAHillsideWithinReach()
    {
        Assert.All(Zones.Value, zone =>
        {
            var site = zone.Skeleton.Start.OutcropSite;
            var (column, row) = CellOf(site);

            Assert.Equal(ValleyForm.Hillside, zone.At(column, row).Form);
            Assert.True(
                site.DistanceTo(zone.Skeleton.Start.Centre) <= Data.Outcrops.MaxOutcropToStartDistanceM, zone.Seed);
        });
    }

    private static MapPoint Centre(MapGenerationData data) => new(data.River.MapSizeM / 2.0, data.River.MapSizeM / 2.0);

    private static (int Column, int Row) CellOf(MapPoint at) => ((int)(at.X / CellM), (int)(at.Z / CellM));

    private static MapPoint Middle(int column, int row) => new((column + 0.5) * CellM, (row + 0.5) * CellM);

    private static IEnumerable<(int Column, int Row)> Neighbours(int column, int row) =>
        [(column - 1, row), (column + 1, row), (column, row - 1), (column, row + 1)];

    private static double Cross(MapPoint a, MapPoint b, MapPoint c) =>
        ((b.X - a.X) * (c.Z - b.Z)) - ((b.Z - a.Z) * (c.X - b.X));

    private static int Units(double metres) => (int)Math.Floor((metres * UnitsPerMetre) + 0.5);

    private static double Tangent(double degrees) => Math.Tan(degrees * Math.PI / 180);

    private sealed record Cell(int Height, ValleyForm Form, byte Level);

    private sealed record Placed(int Column, int Row, int Height, ValleyForm Form);

    private sealed class Zone
    {
        private readonly MapGenerationData _data;
        private readonly ChunkRelief _relief;
        private readonly ValleyProjection.Window _axis;
        private readonly Dictionary<int, ReliefCells> _chunks = [];

        private Zone(string seed, MapGenerationData data)
        {
            Seed = seed;
            _data = data;
            Skeleton = MapTestData.Draft(seed, data).Skeleton!;
            _relief = new ChunkRelief(Skeleton, data);
            _axis = new ValleyProjection(Skeleton.Axis.Line).Over(Centre(data), data.River.MapSizeM);
        }

        public string Seed { get; }

        public MapSkeleton Skeleton { get; }

        public static Zone Of(string seed, MapGenerationData data) => new(seed, data);

        public Projection Project(MapPoint point) => _axis.Of(point);

        public int GroundAt(int column, int row) =>
            Units(Skeleton.ElevationAt(Project(Middle(column, row)).Abscissa));

        public Cell At(int column, int row)
        {
            var side = ChunkRelief.SideCellsOf(_data);
            var chunk = ChunkRelief.ChunkOf(column, row, side);
            if (!_chunks.TryGetValue(chunk, out var cells))
            {
                _chunks[chunk] = cells = _relief.Compute(chunk);
            }

            var index = ChunkRelief.IndexInChunk(column, row);
            return new Cell(cells.Heights[index], cells.Forms[index], cells.Levels[index]);
        }

        public IEnumerable<(int Column, int Row)> DiscCells(double radiusM)
        {
            var start = Skeleton.Start;
            var reach = (int)(radiusM / CellM) + 1;
            for (var row = start.Row - reach; row <= start.Row + reach; row++)
            {
                for (var column = start.Column - reach; column <= start.Column + reach; column++)
                {
                    if (Middle(column, row).DistanceTo(start.Centre) <= radiusM)
                    {
                        yield return (column, row);
                    }
                }
            }
        }

        public IEnumerable<Cell> Disc(double radiusM) => DiscCells(radiusM).Select(c => At(c.Column, c.Row));

        // The pond lies within 200 m of the vertex of the start curve.
        public List<Placed> PondCells()
        {
            var (column, row) = CellOf(Skeleton.Axis.PointAt(Skeleton.Axis.ApexAbscissa));
            const int reach = 110;
            var pond = new List<Placed>();
            for (var r = row - reach; r <= row + reach; r++)
            {
                for (var c = column - reach; c <= column + reach; c++)
                {
                    var cell = At(c, r);
                    if (cell.Form == ValleyForm.Pond)
                    {
                        pond.Add(new Placed(c, r, cell.Height, cell.Form));
                    }
                }
            }

            return pond;
        }
    }
}
