using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Randomness;
using Xunit;

namespace TheGrass.Simulation.Tests.MapGeneration;

/// <summary>Bands of the valley and terraces, before noise (generacion-del-mapa 008; rules 3 and 4).</summary>
public sealed class ValleyProfileTests
{
    private const double CellM = 2;

    // One unit of height, 0.1 mm (ADR-0009 D9, C-c and F-c).
    private const int Tolerance = 1;

    // Seeds whose perpendiculars are walked: each one computes only the chunks it crosses.
    private const int ProfiledSeeds = 20;

    private static readonly MapGenerationData Data = MapTestData.Base;

    private static readonly double ScarpTangent = Tangent(Data.TechnicalShape.TargetScarpSlopeDeg);

    private static readonly double DrainTangent = Tangent(Data.Valley.MinDrainageSlopeDeg);

    private static readonly Lazy<IReadOnlyList<Section>> Sections = new(CutSections);

    // CA-05a
    [Fact]
    public void Perpendicular_CrossesTheFormsInOrder()
    {
        Assert.All(Sections.Value, section =>
        {
            var ranks = section.Cells.Where(cell => !IsFeature(cell.Form)).Select(Rank).ToList();

            Assert.True(ranks.SequenceEqual(ranks.Order()), $"{section.Name}: {string.Join(' ', ranks.Distinct())}");
        });
    }

    // CA-05b
    [Trait("Category", "Slow")]
    [Fact]
    public void Perpendicular_HasAsManyTerraceLevelsAsTheData()
    {
        var whole = Sections.Value.Where(section => !section.CutByTheEdge).ToList();

        Assert.NotEmpty(whole);
        Assert.All(whole, section => Assert.Equal(
            Enumerable.Range(1, Data.Valley.TerraceLevels),
            section.Cells.Where(cell => cell.Form == ValleyForm.Terrace).Select(cell => cell.Level).Distinct()));
    }

    // CA-05a: from the channel out, every form of the valley is there.
    [Fact]
    public void Perpendicular_AwayFromTheStartCurve_ReachesThePlateau()
    {
        var whole = Sections.Value.Where(section => !section.CutByTheEdge && section.FullFloodplain).ToList();

        Assert.NotEmpty(whole);
        Assert.All(whole, section =>
        {
            var forms = section.Cells.Select(cell => cell.Form).Distinct().ToList();

            Assert.Contains(ValleyForm.DryBed, forms);
            Assert.Contains(ValleyForm.Floodplain, forms);
            Assert.Contains(ValleyForm.Scarp, forms);
            Assert.Contains(ValleyForm.Hillside, forms);
        });
    }

    // CA-05c: the upper edge of each scarp, against the profile at the centre of the cell.
    [Fact]
    public void ScarpTop_OfEachTerrace_IsAtItsHeight()
    {
        var edges = Sections.Value.Where(section => section.FullFloodplain).SelectMany(Edges).ToList();

        Assert.NotEmpty(edges);
        Assert.All(edges, edge => AssertTerraceHeight(edge.Section, edge.Cell));
    }

    // CA-05f: the fall across each terrace, from its inner edge to the edge of its scarp.
    [Fact]
    public void Terrace_FallsAcrossByItsWidthTimesTheDrainageSlope()
    {
        var terraces = Sections.Value.Where(section => section.FullFloodplain && !section.CutByTheEdge)
            .SelectMany(section => section.Cells.Where(cell => cell.Form == ValleyForm.Terrace)
                .GroupBy(cell => cell.Level)
                .Select(level => (Section: section, First: level.First(), Last: level.Last())))
            .ToList();

        Assert.NotEmpty(terraces);
        Assert.All(terraces, terrace =>
        {
            var (section, first, last) = terrace;
            AssertTerraceHeight(section, first);
            AssertTerraceHeight(section, last);

            var fall = (last.Height - first.Height) / 10_000.0;
            Assert.True(fall < Data.Valley.TerraceStepHeightM, section.Name);
            Assert.InRange(
                fall - (section.Skeleton.ElevationAt(last.Abscissa) - section.Skeleton.ElevationAt(first.Abscissa)),
                (Data.Valley.TerraceWidthM - (4 * CellM)) * DrainTangent,
                (Data.Valley.TerraceWidthM + CellM) * DrainTangent);
        });
    }

    // ADR-0009 D2: on the outer bank of the start curve the floodplain narrows to nothing.
    [Fact]
    public void StartCurve_OuterBank_HasNoFloodplain()
    {
        var atApex = Sections.Value.Where(section => section.AtApex).ToList();

        Assert.All(atApex.Where(section => section.Outer), section =>
            Assert.DoesNotContain(section.Cells, cell => cell.Form == ValleyForm.Floodplain));
        Assert.All(atApex.Where(section => !section.Outer), section =>
            Assert.Contains(section.Cells, cell => cell.Form == ValleyForm.Floodplain));
    }

    // Rule 4: the dry bed is flat and the channel lies its depth below it.
    [Fact]
    public void DryBed_IsTheChannelDepthAboveTheChannel()
    {
        Assert.All(Sections.Value, section => Assert.All(
            section.Cells.Where(cell => cell.Form is ValleyForm.Channel or ValleyForm.DryBed),
            cell =>
            {
                var above = cell.Form == ValleyForm.DryBed ? Data.River.ChannelDepthM : 0;
                var expected = section.Skeleton.ElevationAt(cell.Abscissa) + above;

                Assert.InRange(cell.Height, Units(expected) - Tolerance, Units(expected) + Tolerance);
            }));
        Assert.Contains(Sections.Value, section => section.Cells.Any(cell => cell.Form == ValleyForm.Channel));
    }

    // A chunk computed on its own is the one of the whole generation.
    [Trait("Category", "Slow")]
    [Fact]
    public void Chunk_ComputedAlone_IsTheSameAsInTheWholeGeneration()
    {
        var draft = Whole("valle-1");
        var relief = draft.Relief!;
        var alone = new ChunkRelief(draft.Skeleton!, Data, new Silence());
        var side = relief.SideCells / ChunkRelief.ChunkSideCells;

        foreach (var chunk in new[] { 0, side - 1, side * side / 2, (side * side / 2) + 17, (side * side) - 1 }
            .Concat(Enumerable.Range(0, side).Select(i => (i * side) + (side / 3))))
        {
            var cells = alone.Compute(chunk);
            for (var i = 0; i < cells.Heights.Length; i++)
            {
                var cell = ChunkRelief.CellOf(chunk, i, relief.SideCells);

                Assert.Equal(
                    (relief.Heights[cell], relief.Forms[cell], relief.Levels[cell]),
                    (cells.Heights[i], cells.Forms[i], cells.Levels[i]));
            }
        }

        Assert.InRange(relief.Heights.Min(), 0, int.MaxValue);
        Assert.InRange(relief.Heights.Max(), 0, Units(Data.River.MaxHeightM));
    }

    private static MapDraft Whole(string seed)
    {
        var purposes = new MapGenRollPurposes(RollPurposeRegistry.Validate(MapGenRollPurposes.TextIds));
        MapDraft? draft = null;
        var generator = new MapGenerator(
        [
            new SkeletonStep(purposes, MapTestData.BankFlatWidthM),
            new ReliefStep(_ => new Silence(), 1),
            new Probe(seen => draft = seen),
        ]);
        generator.Generate(new MapGenerationRequest(seed, Data.River.MapSizeM, Data), null, CancellationToken.None);
        return draft!;
    }

    // Perpendiculars to the axis on both banks, at the start curve and along the valley.
    private static List<Section> CutSections()
    {
        var sections = new List<Section>();
        foreach (var seed in MapTestData.Seeds.Take(ProfiledSeeds))
        {
            var skeleton = MapTestData.Draft(seed).Skeleton!;
            var relief = new ChunkRelief(skeleton, Data);
            var chunks = new Dictionary<int, ReliefCells>();
            var apex = skeleton.Axis.ApexAbscissa;
            var outerSide = OuterSide(skeleton.Axis);
            foreach (var abscissa in new[] { apex, apex - 1000, apex + 1300, 300, skeleton.Axis.Line.Length - 400 })
            {
                foreach (var side in new[] { 1, -1 })
                {
                    sections.Add(Cut(seed, skeleton, relief, chunks, abscissa, side, side == outerSide));
                }
            }
        }

        return sections;
    }

    private static Section Cut(
        string seed,
        MapSkeleton skeleton,
        ChunkRelief relief,
        Dictionary<int, ReliefCells> chunks,
        double abscissa,
        int side,
        bool outer)
    {
        const double reach = 900;
        var sideCells = (int)(Data.River.MapSizeM / CellM);
        var cells = new List<Cell>();
        var seen = -1;
        var cut = false;
        for (var out_ = 0.0; out_ <= reach; out_ += CellM)
        {
            var point = skeleton.Axis.PointAt(abscissa, side * out_);
            var (column, row) = ((int)Math.Floor(point.X / CellM), (int)Math.Floor(point.Z / CellM));
            if (column < 0 || row < 0 || column >= sideCells || row >= sideCells)
            {
                cut = true;
                break;
            }

            var index = (row * sideCells) + column;
            if (index == seen)
            {
                continue;
            }

            seen = index;
            var chunk = ChunkRelief.ChunkOf(column, row, sideCells);
            if (!chunks.TryGetValue(chunk, out var computed))
            {
                chunks[chunk] = computed = relief.Compute(chunk);
            }

            var at = ChunkRelief.IndexInChunk(column, row);
            var centre = new MapPoint((column + 0.5) * CellM, (row + 0.5) * CellM);
            var (distance, on) = Project(skeleton.Axis.Line, centre);
            cells.Add(new Cell(computed.Heights[at], computed.Forms[at], computed.Levels[at], distance, on));
        }

        var apex = skeleton.Axis.ApexAbscissa;
        var transition = Data.TechnicalShape.FloodplainTransitionM;
        return new Section(
            $"{seed} t={abscissa:F0} side={side}",
            skeleton,
            cells,
            cut,
            AtApex: abscissa == apex,
            outer,
            FullFloodplain: !outer || Math.Abs(abscissa - apex) > transition + 5);
    }

    // The outer bank of the start curve is the one away from the centre of the bend.
    private static int OuterSide(ValleyAxis axis)
    {
        var (a, b, c) = (
            axis.PointAt(axis.ApexAbscissa - 100),
            axis.PointAt(axis.ApexAbscissa),
            axis.PointAt(axis.ApexAbscissa + 100));
        return ((b.X - a.X) * (c.Z - b.Z)) - ((b.Z - a.Z) * (c.X - b.X)) > 0 ? -1 : 1;
    }

    // An oracle of its own: the exact projection over every segment.
    private static (double Distance, double Abscissa) Project(Polyline line, MapPoint point)
    {
        var (best, abscissa) = (double.MaxValue, 0.0);
        for (var i = 0; i + 1 < line.Count; i++)
        {
            var (a, b) = (line[i], line[i + 1]);
            var (dx, dz) = (b.X - a.X, b.Z - a.Z);
            var along = (((point.X - a.X) * dx) + ((point.Z - a.Z) * dz)) / ((dx * dx) + (dz * dz));
            var t = Math.Clamp(along, 0, 1);
            var distance = point.DistanceTo(new MapPoint(a.X + (t * dx), a.Z + (t * dz)));
            if (distance < best)
            {
                (best, abscissa) = (distance, line.ArcLengthAt(i) + (t * (line.ArcLengthAt(i + 1) - line.ArcLengthAt(i))));
            }
        }

        return (best, abscissa);
    }

    // The first cell of each terrace out from the channel: the upper edge of its scarp.
    private static IEnumerable<(Section Section, Cell Cell)> Edges(Section section) =>
        section.Cells.Where(cell => cell.Form == ValleyForm.Terrace)
            .GroupBy(cell => cell.Level)
            .Select(level => (section, level.First()));

    // The specified profile of a terrace with the floodplain at full width (rules 3 and 4).
    private static void AssertTerraceHeight(Section section, Cell cell)
    {
        var valley = Data.Valley;
        var foot = valley.FloodplainHeightAboveChannelM;
        var scarpFrom = (valley.DryBedWidthM / 2) + valley.FloodplainWidthM;
        var (top, scarpTop) = (0.0, 0.0);
        for (var level = 1; level <= cell.Level; level++)
        {
            top = valley.FloodplainHeightAboveChannelM + (level * valley.TerraceStepHeightM);
            scarpTop = scarpFrom + ((top - foot) / ScarpTangent);
            foot = top + (valley.TerraceWidthM * DrainTangent);
            scarpFrom = scarpTop + valley.TerraceWidthM;
        }

        var expected = section.Skeleton.ElevationAt(cell.Abscissa) + top + ((cell.Distance - scarpTop) * DrainTangent);

        Assert.InRange(cell.Height, Units(expected) - Tolerance, Units(expected) + Tolerance);
    }

    // The cells CA-05a leaves out of the order.
    private static bool IsFeature(ValleyForm form) => form is ValleyForm.PondConnection or ValleyForm.Pond
        or ValleyForm.AbandonedMeander or ValleyForm.Wadi or ValleyForm.Outcrop;

    // The channel winds about the axis, so a perpendicular may cross dry bed before it: same rank.
    private static int Rank(Cell cell) => cell.Form switch
    {
        ValleyForm.Channel or ValleyForm.DryBed => 0,
        ValleyForm.Floodplain => 1,
        ValleyForm.Scarp or ValleyForm.Terrace => 1 + cell.Level,
        ValleyForm.Hillside => 10,
        ValleyForm.Plateau => 11,
        _ => throw new InvalidOperationException($"No {cell.Form} without features."),
    };

    private static int Units(double metres) => (int)Math.Floor((metres * 10_000) + 0.5);

    private static double Tangent(double degrees) => Math.Tan(degrees * Math.PI / 180);

    private sealed record Cell(int Height, ValleyForm Form, int Level, double Distance, double Abscissa);

    private sealed record Section(
        string Name,
        MapSkeleton Skeleton,
        List<Cell> Cells,
        bool CutByTheEdge,
        bool AtApex,
        bool Outer,
        bool FullFloodplain);

    // No noise: these tests measure the bare shape of the valley.
    private sealed class Silence : IReliefNoise
    {
        public NoiseSample Sample(int cellX, int cellY) => default;
    }

    private sealed class Probe(Action<MapDraft> see) : IMapGenerationStep
    {
        public MapGenerationPhase Phase => MapGenerationPhase.SettlingWater;

        public void Run(MapDraft draft, CancellationToken cancellation) => see(draft);
    }
}
