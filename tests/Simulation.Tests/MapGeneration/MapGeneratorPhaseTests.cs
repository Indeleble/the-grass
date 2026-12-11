using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using TheGrass.Content;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Tests.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.MapGeneration;

/// <summary>Request, phases, progress and cancellation of the generator (generacion-del-mapa 006).</summary>
public sealed class MapGeneratorPhaseTests
{
    private static readonly MapGenerationData Data = LoadData();

    private static readonly MapGenerationPhase[] AllPhasesInOrder =
    [
        MapGenerationPhase.NotStarted,
        MapGenerationPhase.Skeleton,
        MapGenerationPhase.Relief,
        MapGenerationPhase.Finishing,
        MapGenerationPhase.StrataAndVegetation,
        MapGenerationPhase.SettlingWater,
        MapGenerationPhase.Ready,
    ];

    // CA-18a
    [Fact]
    public void Run_UntilTheEnd_GoesThroughEveryPhaseInOrder()
    {
        var generation = new ValleyGeneration(new MapGenerator([]));
        var seen = new List<MapGenerationPhase> { generation.Phase };
        var progress = new Recorder(_ => seen.Add(generation.Phase));

        generation.Run(RequestFor("valle-1"), progress, CancellationToken.None);

        Assert.Equal(AllPhasesInOrder, seen.Distinct());
        Assert.Equal(MapGenerationPhase.Ready, generation.Phase);
        Assert.NotNull(generation.Map);
    }

    // CA-18a: the steps run by phase, whatever the order they were given in.
    [Fact]
    public void Generate_StepsOfSeveralPhases_RunInPhaseOrder()
    {
        var ran = new List<string>();
        var generator = new MapGenerator(
        [
            new Step(MapGenerationPhase.SettlingWater, _ => ran.Add("water")),
            new Step(MapGenerationPhase.Relief, _ => ran.Add("bands")),
            new Step(MapGenerationPhase.Skeleton, _ => ran.Add("river")),
            new Step(MapGenerationPhase.Relief, _ => ran.Add("noise")),
        ]);

        generator.Generate(RequestFor("valle-1"), null, CancellationToken.None);

        Assert.Equal(["river", "bands", "noise", "water"], ran);
    }

    [Fact]
    public void Generate_Progress_CountsTheStepsOfEachPhase()
    {
        var reports = new List<MapGenerationProgress>();
        var generator = new MapGenerator(
        [
            new Step(MapGenerationPhase.Relief, _ => { }),
            new Step(MapGenerationPhase.Relief, _ => { }),
        ]);

        generator.Generate(RequestFor("valle-1"), new Recorder(reports.Add), CancellationToken.None);

        Assert.Equal(
            [(0, 2), (1, 2), (2, 2)],
            reports.Where(r => r.Phase == MapGenerationPhase.Relief).Select(r => (r.Done, r.Total)));
        Assert.Equal(
            [(0, 1), (1, 1)],
            reports.Where(r => r.Phase == MapGenerationPhase.Skeleton).Select(r => (r.Done, r.Total)));
    }

    // CA-18c
    [Fact]
    public void Run_CancelledDuringRelief_IsCancelledWithoutData()
    {
        using var source = new CancellationTokenSource();
        var later = new List<string>();
        var generation = new ValleyGeneration(new MapGenerator(
        [
            new Step(MapGenerationPhase.Relief, _ => source.Cancel()),
            new Step(MapGenerationPhase.Relief, _ => later.Add("noise")),
            new Step(MapGenerationPhase.Finishing, _ => later.Add("drainage")),
        ]));

        Assert.Throws<OperationCanceledException>(
            () => generation.Run(RequestFor("valle-1"), null, source.Token));

        Assert.Equal(MapGenerationPhase.Cancelled, generation.Phase);
        Assert.Null(generation.Map);
        Assert.Empty(later);
    }

    [Fact]
    public void Generate_AlreadyCancelled_RunsNoStep()
    {
        var ran = new List<string>();
        var generator = new MapGenerator([new Step(MapGenerationPhase.Skeleton, _ => ran.Add("river"))]);

        Assert.Throws<OperationCanceledException>(
            () => generator.Generate(RequestFor("valle-1"), null, new CancellationToken(canceled: true)));

        Assert.Empty(ran);
    }

    // CA-18b
    [Fact]
    public void Run_OverAReadyValley_IsRejectedAndTheValleyDoesNotChange()
    {
        var generation = new ValleyGeneration(new MapGenerator([]));
        var first = generation.Run(RequestFor("valle-1"), null, CancellationToken.None);

        Assert.Throws<InvalidOperationException>(
            () => generation.Run(RequestFor("valle-2"), null, CancellationToken.None));

        Assert.Same(first, generation.Map);
        Assert.Equal(MapGenerationPhase.Ready, generation.Phase);
    }

    [Fact]
    public void Run_AfterCancelling_IsRejected()
    {
        var generation = new ValleyGeneration(new MapGenerator([]));
        Assert.Throws<OperationCanceledException>(
            () => generation.Run(RequestFor("valle-1"), null, new CancellationToken(canceled: true)));

        Assert.Throws<InvalidOperationException>(
            () => generation.Run(RequestFor("valle-1"), null, CancellationToken.None));
    }

    // CA-16
    [Theory]
    [InlineData(3999)]
    [InlineData(4001)]
    [InlineData(0)]
    [InlineData(8000)]
    public void Generate_ASizeTheMvpDoesNotOffer_IsRejected(int mapSizeM)
    {
        var generator = new MapGenerator([]);
        var request = new MapGenerationRequest("valle-1", mapSizeM, Data);

        var error = Assert.Throws<ArgumentException>(
            () => generator.Generate(request, null, CancellationToken.None));

        Assert.Contains(mapSizeM.ToString(System.Globalization.CultureInfo.InvariantCulture), error.Message);
    }

    // The simulation does not admit an empty seed (specification, "Casos límite").
    [Fact]
    public void Generate_AnEmptySeed_IsRejected()
    {
        var generator = new MapGenerator([]);

        Assert.Throws<ArgumentException>(
            () => generator.Generate(RequestFor(""), null, CancellationToken.None));
    }

    // CA-15b
    [Theory]
    [InlineData("valle-1", "Valle-1")]
    [InlineData("valle-1", "valle 1")]
    [InlineData("valle-1", " valle-1")]
    public void Generate_DifferentTexts_GiveDifferentSeeds(string one, string other)
    {
        Assert.NotEqual(SeedOf(one), SeedOf(other));
    }

    // CA-01 for the seed, and the seed is the one of ADR-0005.
    [Fact]
    public void Generate_TheSameText_GivesTheSeedOfThatText()
    {
        Assert.Equal(WorldSeed.FromText("valle-1"), SeedOf("valle-1"));
        Assert.Equal(SeedOf("valle-1"), SeedOf("valle-1"));
    }

    // A long seed is neither rejected nor cut short.
    [Fact]
    public void Generate_ASeedLongerThan64Characters_IsNotCutShort()
    {
        var long64 = new string('a', 64);

        Assert.NotEqual(SeedOf(long64 + "b"), SeedOf(long64 + "c"));
        Assert.NotEqual(SeedOf(long64), SeedOf(long64 + "b"));
    }

    private static WorldSeed SeedOf(string text) =>
        new MapGenerator([]).Generate(RequestFor(text), null, CancellationToken.None).Seed;

    private static MapGenerationRequest RequestFor(string seed) => new(seed, Data.River.MapSizeM, Data);

    private static MapGenerationData LoadData()
    {
        var content = DataFolderTests.LoadBaseGame();
        var table = (IContentTable<MapGenerationData>)content.Tables[MapGenerationBinding.Name];
        return table.Get(table.IdOf(MapGenerationBinding.Name));
    }

    private sealed class Step(MapGenerationPhase phase, Action<MapDraft> run) : IMapGenerationStep
    {
        public MapGenerationPhase Phase => phase;

        public void Run(MapDraft draft, CancellationToken cancellation) => run(draft);
    }

    // System.Progress posts to another thread; the order of the reports matters here.
    private sealed class Recorder(Action<MapGenerationProgress> report) : IProgress<MapGenerationProgress>
    {
        public void Report(MapGenerationProgress value) => report(value);
    }
}
