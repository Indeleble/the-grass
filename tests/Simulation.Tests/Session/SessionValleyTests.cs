using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Tests.MapGeneration;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>The valley from the content alone (montaje 022).</summary>
public sealed class SessionValleyTests
{
    private const string Seed = "valle-1";

    private static readonly Lazy<Recorded> First = new(() => Generate(Seed));

    // CA-MON022-1 and 2: the values written by hand in ValleySeeds are those the content gives.
    [Trait("Category", "Slow")]
    [Fact]
    public void Valley_IsThatOfTheSameDataMountedByHand()
    {
        var byHand = ValleySeeds.Generate(Seed, MapTestData.Base);
        var valley = First.Value.Valley;

        Assert.Equal(ValleyHash.Of(byHand), valley.Map.ValleyHash);
        var expected = TerrainHandOff.Of(byHand);
        Assert.Equal(expected.Shape, valley.Terrain.Shape);
        Assert.Equal(expected.SubstrateIds, valley.Terrain.SubstrateIds);
        Assert.Equal(expected.Surface.ToArray(), valley.Terrain.Surface.ToArray());
        Assert.Equal(expected.BottomTop.ToArray(), valley.Terrain.BottomTop.ToArray());
        Assert.Equal(expected.TopLayerSubstrate.ToArray(), valley.Terrain.TopLayerSubstrate.ToArray());
        Assert.Equal(expected.FillStrata, valley.Terrain.FillStrata);
    }

    // CA-MON022-2.
    [Trait("Category", "Slow")]
    [Fact]
    public void SameSeed_SameHash_AndAnotherSeed_Another()
    {
        var hash = First.Value.Valley.Map.ValleyHash;

        Assert.Equal(hash, Generate(Seed).Valley.Map.ValleyHash);
        Assert.NotEqual(hash, Generate("valle-2").Valley.Map.ValleyHash);
    }

    // CA-MON022-3.
    [Trait("Category", "Slow")]
    [Fact]
    public void Generation_ReportsItsProgressUpToReady()
    {
        var reports = First.Value.Reports;

        Assert.Equal(MapGenerationPhase.Skeleton, reports[0].Phase);
        Assert.Equal(MapGenerationPhase.Ready, reports[^1].Phase);
    }

    [Fact]
    public void Generation_HeedsCancellation()
    {
        using var source = new CancellationTokenSource();
        source.Cancel();

        Assert.ThrowsAny<OperationCanceledException>(
            () => SessionValley.Generate(Request(Seed), null, source.Token));
    }

    [Fact]
    public void ASizeThatIsNotOffered_IsRejected()
    {
        var request = Request(Seed) with { MapSizeM = MapTestData.Base.River.MapSizeM + 1 };

        Assert.Throws<ArgumentException>(() => SessionValley.Generate(request, null, CancellationToken.None));
    }

    // CA-MON022-4.
    [Fact]
    public void TheTerrain_MountsAWorldThatRunsAStep()
    {
        var session = GameSession.Build(SessionFixture.Request(Seed) with { Terrain = First.Value.Valley.Terrain });

        SessionFixture.Run(session, 1);

        Assert.Equal(1, session.World.StepCount);
    }

    private static ValleyRequest Request(string seed) => new(
        SessionFixture.Content, seed, MapTestData.Base.River.MapSizeM, GameSession.ValidatePurposes());

    private static Recorded Generate(string seed)
    {
        var progress = new Recorder();
        var valley = SessionValley.Generate(Request(seed), progress, CancellationToken.None);
        return new Recorded(valley, progress.Reports);
    }

    private sealed record Recorded(SessionValley Valley, IReadOnlyList<MapGenerationProgress> Reports);

    // Progress<T> would post its reports to another thread.
    private sealed class Recorder : IProgress<MapGenerationProgress>
    {
        public List<MapGenerationProgress> Reports { get; } = [];

        public void Report(MapGenerationProgress value) => Reports.Add(value);
    }
}
