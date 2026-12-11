using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Hashing;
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
    private const int Rounds = 9;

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

    // The figures of the report of story entidades 010, with the columns of the synthetic tables.
    [Theory(Explicit = true)]
    [InlineData(1_000, true)]
    [InlineData(100_000, false)]
    [InlineData(1_000_000, false)]
    public void Measure_Table_BytesAddRemoveCompactAndTraverse(int rows, bool isColonists)
    {
        // The first build of each layout only warms the code up.
        _ = new MeasuredTable(rows, isColonists);
        var before = HeapBytes();
        var table = new MeasuredTable(rows, isColonists);
        var bytes = HeapBytes() - before;

        var add = new List<double>();
        var remove = new List<double>();
        var traverse = new List<double>();
        for (var round = 0; round < Rounds; round++)
        {
            add.Add(Nanoseconds(() => GC.KeepAlive(new MeasuredTable(rows, isColonists))) / rows);
            var removed = 0;
            var spent = Nanoseconds(() => removed = table.RemoveOneInFifty());
            remove.Add(spent / removed);
            table.Fill(rows);
            long sum = 0;
            traverse.Add(Nanoseconds(() => sum = table.Sum()) / rows);
            Assert.True(sum >= 0);
        }

        output.WriteLine($"{rows} rows, {(isColonists ? "colonists" : "plants")}: {(double)bytes / rows:F1} B/row with slack");
        output.WriteLine($"add {Median(add):F1} ns/row (with growth), remove and compact {Median(remove):F1} ns per removed row");
        output.WriteLine($"compaction pass {Median(remove) / 50:F2} ns/row, traversal {Median(traverse):F2} ns/row");
    }

    [Theory(Explicit = true)]
    [InlineData(100_000, 1)]
    [InlineData(100_000, 24)]
    [InlineData(1_000_000, 1)]
    [InlineData(1_000_000, 24)]
    public void Measure_CloseAndExport(int plants, int threads)
    {
        // Plants only: the id list, two int, one long and one double column.
        const int exportedBytesPerRow = 32;
        using var world = new SyntheticWorld(plants, colonists: 0, threads);
        var closes = new List<double>();
        var exports = new List<double>();
        var writer = new CanonicalWriter();
        for (var round = 0; round < Rounds; round++)
        {
            world.RunDays(1);
            closes.Add(world.LastCloseDuration.TotalMilliseconds);
            writer.Reset();
            exports.Add(Nanoseconds(() => world.PlantState.WriteState(writer)) / 1e6);
        }

        var megabytes = plants * (double)exportedBytesPerRow / 1e6;
        output.WriteLine($"{plants} plants, {threads} threads: close median {Median(closes):F2} ms");
        output.WriteLine($"export {Median(exports):F2} ms for {megabytes:F1} MB, {megabytes / Median(exports) * 1_000:F0} MB/s");
    }

    private static double Nanoseconds(Action action)
    {
        var start = Stopwatch.GetTimestamp();
        action();
        return Stopwatch.GetElapsedTime(start).TotalNanoseconds;
    }

    private static long HeapBytes() => GC.GetTotalMemory(forceFullCollection: true);

    private static double Median(IEnumerable<double> values)
    {
        var sorted = values.Order().ToList();
        return sorted[sorted.Count / 2];
    }

    /// <summary>The columns of the synthetic plants, or those of the colonists with their index by id.</summary>
    private sealed class MeasuredTable
    {
        private readonly EntityTable<Id> _table = new();
        private readonly Column<long> _first;

        public MeasuredTable(int rows, bool isColonists)
        {
            if (isColonists)
            {
                _table.AddIdIndex("measure");
                _first = _table.AddColumn<long>("measure");
                _table.AddColumn<long>("measure");
            }
            else
            {
                _table.AddContentRefColumn("measure");
                _table.AddColumn<int>("measure");
                _first = _table.AddColumn<long>("measure");
                _table.AddColumn<double>("measure");
            }

            Fill(rows);
        }

        public void Fill(int rows)
        {
            while (_table.Count < rows)
            {
                _table.Add();
            }
        }

        public int RemoveOneInFifty()
        {
            var removed = 0;
            for (var row = 0; row < _table.Count; row += 50)
            {
                _table.MarkRemoved(row);
                removed++;
            }

            _table.Compact();
            return removed;
        }

        public long Sum()
        {
            var sum = 0L;
            foreach (var value in _first.Rows)
            {
                sum += value;
            }

            return sum;
        }
    }

    private readonly record struct Id(long Value) : IEntityId<Id>
    {
        public static Id FromValue(long value) => new(value);

        public int CompareTo(Id other) => Value.CompareTo(other.Value);
    }
}
