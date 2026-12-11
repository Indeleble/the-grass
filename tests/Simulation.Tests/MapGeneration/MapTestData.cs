using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using TheGrass.Content;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Randomness;
using TheGrass.Simulation.Tests.Content;

namespace TheGrass.Simulation.Tests.MapGeneration;

/// <summary>What the tests of the generator share: the base data, the fixed seeds and the draft of a seed.</summary>
internal static class MapTestData
{
    /// <summary>"separacion_nodos_min_m" of logistics, which data/ does not hold yet.</summary>
    public const double BankFlatWidthM = 2;

    public static MapGenerationData Base { get; } = Load();

    /// <summary>The fixed list of 100 seeds of pruebas.md.</summary>
    public static IReadOnlyList<string> Seeds { get; } =
        [.. Enumerable.Range(1, 100).Select(n => "valle-" + n.ToString(CultureInfo.InvariantCulture))];

    /// <summary>Runs the skeleton of a seed and gives back the draft it leaves.</summary>
    public static MapDraft Draft(string seed, MapGenerationData? data = null)
    {
        var probe = new Probe();
        var purposes = new MapGenRollPurposes(RollPurposeRegistry.Validate(MapGenRollPurposes.TextIds));
        var generator = new MapGenerator([new SkeletonStep(purposes, BankFlatWidthM), probe]);
        var values = data ?? Base;
        generator.Generate(
            new MapGenerationRequest(seed, values.River.MapSizeM, values), null, CancellationToken.None);
        return probe.Draft!;
    }

    private static MapGenerationData Load()
    {
        var content = DataFolderTests.LoadBaseGame();
        var table = (IContentTable<MapGenerationData>)content.Tables[MapGenerationBinding.Name];
        return table.Get(table.IdOf(MapGenerationBinding.Name));
    }

    private sealed class Probe : IMapGenerationStep
    {
        public MapDraft? Draft { get; private set; }

        public MapGenerationPhase Phase => MapGenerationPhase.SettlingWater;

        public void Run(MapDraft draft, CancellationToken cancellation) => Draft = draft;
    }
}
