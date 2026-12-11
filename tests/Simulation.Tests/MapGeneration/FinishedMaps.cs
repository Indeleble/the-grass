using System;
using System.Collections.Generic;
using System.Threading;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Randomness;

namespace TheGrass.Simulation.Tests.MapGeneration;

/// <summary>A generation seen before and after the finishing.</summary>
internal sealed record FinishedMap(MapDraft Draft, MapRelief Before, MapRelief After);

/// <summary>Whole maps up to the finishing; they take seconds, so the game noise ones are kept.</summary>
internal static class FinishedMaps
{
    private static readonly Dictionary<string, FinishedMap> Kept = [];

    public static FinishedMap Of(string seed)
    {
        lock (Kept)
        {
            return Kept.TryGetValue(seed, out var map) ? map : Kept[seed] = Finish(seed, null);
        }
    }

    /// <param name="noise">The relief noise; the one of the game if there is none.</param>
    public static FinishedMap Finish(string seed, IReliefNoise? noise)
    {
        var purposes = new MapGenRollPurposes(RollPurposeRegistry.Validate(MapGenRollPurposes.TextIds));
        var data = MapTestData.Base;
        MapDraft? draft = null;
        MapRelief? before = null;
        var generator = new MapGenerator(
        [
            new SkeletonStep(purposes, MapTestData.BankFlatWidthM),
            new ReliefStep(
                d => noise ?? new GradientNoise(
                    new Rolls(new KeyedRandom(d.Seed), purposes.ForNoise), data.River.MapSizeM, data.TechnicalShape),
                Environment.ProcessorCount),
            new Probe(MapGenerationPhase.Relief, d => before = d.Relief),
            new FinishingStep(purposes, MapTestData.BankFlatWidthM),
            new Probe(MapGenerationPhase.SettlingWater, d => draft = d),
        ]);
        generator.Generate(
            new MapGenerationRequest(seed, data.River.MapSizeM, data), null, CancellationToken.None);
        return new FinishedMap(draft!, before!, draft!.Relief!);
    }

    private sealed class Probe(MapGenerationPhase phase, Action<MapDraft> see) : IMapGenerationStep
    {
        public MapGenerationPhase Phase => phase;

        public void Run(MapDraft draft, CancellationToken cancellation) => see(draft);
    }
}
