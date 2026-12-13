using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace TheGrass.Simulation.Tests.Entities;

/// <summary>CA-E010-1: the close of the day gives the same hash with any number of threads (ADR-0006, D7).</summary>
public sealed class ScaleDeterminismTests
{
    private const int Days = 3;
    private const int Colonists = 1_000;

    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(100_000)]
    [InlineData(1_000_000)]
    public void Close_With1_4And24Threads_GivesTheSameHashes(int plants)
    {
        var oneThread = HashesByDay(plants, threads: 1);

        Assert.Equal(oneThread, HashesByDay(plants, threads: 4));
        Assert.Equal(oneThread, HashesByDay(plants, threads: 24));
        Assert.Equal(Days, oneThread.Distinct().Count());
    }

    // Without births and deaths the criterion above would prove nothing about them.
    [Fact]
    public void Close_OfEachDay_RemovesAndAddsPlantsAndColonists()
    {
        const int plants = 100_000;
        using var world = new SyntheticWorld(plants, Colonists, threads: 4);

        world.RunDays(Days);

        Assert.Equal(plants, world.Plants);
        Assert.Equal(Colonists, world.Colonists);
        Assert.InRange(world.NextPlantId, plants + (plants / 100), plants * 2);
        Assert.True(world.NextColonistId > Colonists + 1, $"next colonist id {world.NextColonistId}");
    }

    private static List<ulong> HashesByDay(int plants, int threads)
    {
        using var world = new SyntheticWorld(plants, Colonists, threads);
        var hashes = new List<ulong>();
        for (var day = 0; day < Days; day++)
        {
            world.RunDays(1);
            hashes.Add(world.Hash());
        }

        return hashes;
    }
}
