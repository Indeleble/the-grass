using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace TheGrass.Simulation.Tests.Entities;

/// <summary>Alone, so that no other test allocates while the memory of the soak is read.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class SoakAlone
{
    public const string Name = "soak";
}

/// <summary>
/// CA-E010-2: many days with births and deaths over and over, run on the inline runner as SimCli does. The long run
/// also reads the cost, which depends on the machine, so it is explicit: build in Release and run the test
/// executable with <c>-explicit only -class TheGrass.Simulation.Tests.Entities.ScaleSoakTests -showLiveOutput</c>.
/// </summary>
[Collection(SoakAlone.Name)]
public sealed class ScaleSoakTests(ITestOutputHelper output)
{
    private const int Colonists = 1_000;
    private const int Threads = 4;
    private const int WarmUpDays = 20;

    // Room for what the runtime keeps of its own; a leak of one row per birth is far above it.
    private const long MemoryToleranceBytes = 512 * 1024;

    // Medians of a hundred closes: above this, the cost is growing and not just noisy.
    private const double MaximumCostDrift = 1.25;
    private const int CostSampleDays = 100;

    [Fact]
    public void Soak_ManyDaysOfBirthsAndDeaths_DoesNotGrowInMemory()
    {
        const int plants = 10_000;
        using var world = new SyntheticWorld(plants, Colonists, Threads);
        world.RunDays(WarmUpDays);
        var before = HeapBytes();

        world.RunDays(300);

        var grown = HeapBytes() - before;
        Assert.True(world.NextPlantId > plants * 5L, $"next plant id {world.NextPlantId}");
        Assert.True(grown <= MemoryToleranceBytes, $"the heap grew {grown} bytes");
        Assert.Equal((plants, Colonists), (world.Plants, world.Colonists));
    }

    [Fact]
    public void Soak_SameDaysTwice_GivesTheSameHash()
    {
        using var first = new SyntheticWorld(10_000, Colonists, Threads);
        using var second = new SyntheticWorld(10_000, Colonists, Threads);

        first.RunDays(100);
        second.RunDays(100);

        Assert.Equal(first.Hash(), second.Hash());
    }

    [Fact(Explicit = true)]
    public void Soak_AThousandDaysAtDesignScale_KeepsMemoryAndCostFlat()
    {
        const int plants = 100_000;
        const int days = 1_000;
        using var world = new SyntheticWorld(plants, Colonists, Threads);
        world.RunDays(WarmUpDays);
        var before = HeapBytes();
        var closes = new List<double>(days);

        for (var day = 0; day < days; day++)
        {
            world.RunDays(1);
            closes.Add(world.LastCloseDuration.TotalMilliseconds);
        }

        var grown = HeapBytes() - before;
        var first = Median(closes.Take(CostSampleDays));
        var last = Median(closes.TakeLast(CostSampleDays));
        output.WriteLine($"{days} days, {plants} plants, {Colonists} colonists, {Threads} threads");
        output.WriteLine($"next plant id {world.NextPlantId}, next colonist id {world.NextColonistId}, hash {world.Hash():x16}");
        output.WriteLine($"heap before {before} B, grown {grown} B");
        output.WriteLine($"close median: first {CostSampleDays} days {first:F3} ms, last {last:F3} ms, max {closes.Max():F3} ms");
        Assert.True(grown <= MemoryToleranceBytes, $"the heap grew {grown} bytes");
        Assert.True(last <= first * MaximumCostDrift, $"the close went from {first:F3} to {last:F3} ms");
    }

    private static long HeapBytes() => GC.GetTotalMemory(forceFullCollection: true);

    private static double Median(IEnumerable<double> values)
    {
        var sorted = values.Order().ToList();
        return sorted[sorted.Count / 2];
    }
}
