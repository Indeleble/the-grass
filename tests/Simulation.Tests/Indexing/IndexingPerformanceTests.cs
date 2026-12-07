using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Indexing;
using Xunit;

namespace TheGrass.Simulation.Tests.Indexing;

/// <summary>
/// Costs of the search and of the refresh (story entidades 011). They time the machine, so they are
/// explicit and the normal run leaves them out. Build in Release and run the test executable with
/// <c>-explicit only -class TheGrass.Simulation.Tests.Indexing.IndexingPerformanceTests -showLiveOutput</c>,
/// with <c>DOTNET_TieredCompilation=0</c>.
/// </summary>
public sealed class IndexingPerformanceTests(ITestOutputHelper output)
{
    // The 4 km map of ADR-0015 D1: 125 chunks of 32 m a side.
    private const int ChunksPerSide = 125;
    private const int SideMm = 32_000;
    private const int MapMm = ChunksPerSide * SideMm;
    private const int Searches = 2_000;
    private const int Refreshes = 2_000;
    private const int Seed = 20261207;

    [Theory(Explicit = true)]
    [InlineData(100, 1)]
    [InlineData(10_000, 1)]
    [InlineData(100_000, 1)]
    [InlineData(100_000, 100)]
    [InlineData(100_000, int.MaxValue)]
    public void Search_Cost(int entities, int oneEligibleIn)
    {
        var random = new Random(Seed);
        var index = new ChunkIndex<ItemId>(ChunksPerSide, ChunksPerSide, SideMm);
        var positions = new Dictionary<ItemId, Mm2>();
        for (var value = 1; value <= entities; value++)
        {
            var id = new ItemId(value);
            positions[id] = RandomPosition(random);
            index.Add((positions[id].Z / SideMm * ChunksPerSide) + (positions[id].X / SideMm), id);
        }

        var rejected = positions.Keys
            .Where(id => oneEligibleIn == int.MaxValue || id.Value % oneEligibleIn != 0)
            .ToHashSet();
        var filter = new PositionFilter(positions, rejected);
        var origins = Enumerable.Range(0, Searches).Select(_ => RandomPosition(random)).ToArray();

        var microseconds = origins.Select(origin =>
        {
            var start = Stopwatch.GetTimestamp();
            NearestSearch.TryFindNearest(index, origin, ref filter, out _);
            return Stopwatch.GetElapsedTime(start).TotalMicroseconds;
        }).ToArray();

        Report($"Search, {entities} entities, one eligible in {oneEligibleIn}", microseconds);
    }

    [Theory(Explicit = true)]
    [InlineData(300, 10)]
    [InlineData(3_000, 10)]
    [InlineData(3_000, 1_000)]
    [InlineData(100_000, 100)]
    public void Refresh_Cost(int entries, int marks)
    {
        var random = new Random(Seed);
        var index = new KeyedIndex<RankKey, ItemId>();
        var source = new RankSource([], new List<ItemId>(marks));
        for (var value = 1; value <= entries; value++)
        {
            var id = new ItemId(value);
            source.Ranks[id] = random.Next(10);
            index.MarkDirty(id);
        }

        index.Refresh(ref source);
        var microseconds = new double[Refreshes];
        for (var round = 0; round < Refreshes; round++)
        {
            source.Asked.Clear();
            for (var mark = 0; mark < marks; mark++)
            {
                var id = new ItemId(random.Next(1, entries + 1));
                source.Ranks[id] = random.Next(10);
                index.MarkDirty(id);
            }

            var start = Stopwatch.GetTimestamp();
            index.Refresh(ref source);
            microseconds[round] = Stopwatch.GetElapsedTime(start).TotalMicroseconds;
        }

        Report($"Refresh, {entries} entries, {marks} marks", microseconds);
        Assert.Equal(entries, index.Keys.Length);
    }

    private static Mm2 RandomPosition(Random random) => new(random.Next(MapMm), random.Next(MapMm));

    private void Report(string measure, double[] microseconds)
    {
        Array.Sort(microseconds);
        output.WriteLine(
            $"{measure}: median {microseconds[microseconds.Length / 2]:F1} us, "
            + $"p99 {microseconds[microseconds.Length * 99 / 100]:F1} us");
    }
}
