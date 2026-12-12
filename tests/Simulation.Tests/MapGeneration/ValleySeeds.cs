using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Randomness;

namespace TheGrass.Simulation.Tests.MapGeneration;

/// <summary>The fixed seeds of the guarantees and the whole generation of one of them.</summary>
internal static class ValleySeeds
{
    // "espesor_capa_m" of terraforming, which data/ does not hold yet.
    public const double LayerM = 1;

    private static readonly string[] Substrates = ["clay", "gravel", "rock", "sand", "silt"];

    private static readonly Lazy<VegetationCatalogue> Plants = new(StarterVegetationTests.LoadCatalogue);

    /// <summary>The fixed list of 100 seeds of pruebas.md: always the same, in this order.</summary>
    public static IReadOnlyList<string> Fixed => MapTestData.Seeds;

    public static VegetationCatalogue Catalogue => Plants.Value;

    /// <summary>The seeds of the normal suite; the whole list is run by hand.</summary>
    public static IEnumerable<string> Short => Fixed.Take(2);

    /// <summary>
    /// Seeds that have broken a guarantee and stay in the normal suite, since two seeds let most failures through:
    /// CA-12c (13), CA-05d (15, 16, 21, 25 and 54), CA-05b (29 and 68) and CA-12d (57 and 94).
    /// </summary>
    public static IReadOnlyList<string> Hard { get; } =
    [
        "valle-13", "valle-15", "valle-16", "valle-21", "valle-25", "valle-29", "valle-54", "valle-57", "valle-68",
        "valle-94",
    ];

    /// <summary>Every phase of the generator, as the game runs it.</summary>
    public static ValleyContent Generate(string seed, MapGenerationData data)
    {
        var generator = MapGenerator.Create(
            RollPurposeRegistry.Validate(MapGenRollPurposes.TextIds),
            MapTestData.BankFlatWidthM,
            new StrataParameters(Substrates, LayerM),
            Catalogue);
        var request = new MapGenerationRequest(seed, data.River.MapSizeM, data);
        return generator.Generate(request, null, CancellationToken.None).Content!;
    }
}
