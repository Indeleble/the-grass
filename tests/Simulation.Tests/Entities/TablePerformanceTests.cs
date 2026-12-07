using System;
using System.Diagnostics;
using System.Linq;
using TheGrass.Simulation.Entities;
using Xunit;

namespace TheGrass.Simulation.Tests.Entities;

/// <summary>
/// Costs of the tables (ADR-0006, validation criterion 8). They time the machine, so they are explicit and
/// the normal run leaves them out. Build in Release and run the test executable with
/// <c>-explicit only -class TheGrass.Simulation.Tests.Entities.TablePerformanceTests -showLiveOutput</c>,
/// with <c>DOTNET_TieredCompilation=0</c> for figures comparable with those of the stories.
/// </summary>
public sealed class TablePerformanceTests(ITestOutputHelper output)
{
    private const string OwnerSystemId = "test.performance";

    // One marked row out of ten, as in the measure of story entidades 002.
    private const int MarkedEvery = 10;
    private const int RowsPerOwner = 10;

    private const int Rounds = 5;
    private const int RowsCompactedPerRound = 20_000_000;
    private const int MinimumCompactions = 50;
    private const int RowsReadPerRound = 100_000_000;
    private const int AppendedRows = 100_000;
    private const int AppendPasses = 200;

    // From the acceptance criteria of the story.
    private const double MaximumAppendOverhead = 0.10;

    public enum Indices
    {
        None,
        Id,
        Owner,
        Both,
    }

    // Rows of story entidades 002 against every set of indices.
    public static readonly TheoryData<int, Indices> Tables = new MatrixTheoryData<int, Indices>(
        [1_000, 100_000, 1_000_000], [Indices.None, Indices.Id, Indices.Owner, Indices.Both]);

    [Theory(Explicit = true)]
    [MemberData(nameof(Tables))]
    public void Compact_CostPerRow(int rows, Indices indices)
    {
        var table = new MeasuredTable(rows, indices);
        var compactions = Math.Max(MinimumCompactions, RowsCompactedPerRound / rows);
        table.TimeCompactions(compactions);

        var nsPerRow = Enumerable.Range(0, Rounds)
            .Select(_ => Nanoseconds(table.TimeCompactions(compactions)) / ((double)compactions * rows))
            .ToArray();

        Report($"Compact, {rows} rows, indices {indices}", nsPerRow);
        Assert.Equal(rows, table.Count);
    }

    [Theory(Explicit = true)]
    [MemberData(nameof(Tables))]
    public void IdAt_CostPerRow(int rows, Indices indices)
    {
        var table = new MeasuredTable(rows, indices);
        var passes = RowsReadPerRound / rows;
        var expected = table.SumThroughIds(passes);
        Assert.Equal(expected, table.SumThroughIdAt(passes));

        var throughIdAt = new double[Rounds];
        var throughSpan = new double[Rounds];
        for (var round = 0; round < Rounds; round++)
        {
            throughIdAt[round] = NanosecondsPerItem((long)passes * rows, () => table.SumThroughIdAt(passes), expected);
            throughSpan[round] = NanosecondsPerItem((long)passes * rows, () => table.SumThroughIds(passes), expected);
        }

        Report($"IdAt, {rows} rows, indices {indices}", throughIdAt);
        Report($"Ids span, {rows} rows, indices {indices}", throughSpan);
    }

    [Fact(Explicit = true)]
    public void Append_OfIds_CostsAtMostATenthMoreThanWritingTheRowDirectly() =>
        AssertAppendOverhead(new Id(7));

    [Fact(Explicit = true)]
    public void Append_OfMarks_CostsAtMostATenthMoreThanWritingTheRowDirectly() =>
        AssertAppendOverhead(true);

    // The capacity is there before timing, so that only the path of an append is measured; the figures
    // with growth are reported beside it.
    private void AssertAppendOverhead<T>(T value)
        where T : struct
    {
        var storage = new ColumnStorage<T>();
        var baseline = new DirectAppendStorage<T>();
        TimeAppends(storage, value);
        TimeAppends(baseline, value);

        var real = new double[Rounds];
        var direct = new double[Rounds];
        for (var round = 0; round < Rounds; round++)
        {
            real[round] = Nanoseconds(TimeAppends(storage, value)) / ((double)AppendPasses * AppendedRows);
            direct[round] = Nanoseconds(TimeAppends(baseline, value)) / ((double)AppendPasses * AppendedRows);
        }

        var overhead = (Median(real) / Median(direct)) - 1;
        Report($"Append of {typeof(T).Name}", real);
        Report($"Direct append of {typeof(T).Name}", direct);
        ReportGrowingAppends(value);
        output.WriteLine($"Overhead of Append over the direct write: {overhead:P1}");
#if DEBUG
        Assert.Skip("The threshold only means something in Release.");
#else
        Assert.True(overhead <= MaximumAppendOverhead, $"Append costs {overhead:P1} more than a direct write.");
#endif
    }

    private void ReportGrowingAppends<T>(T value)
        where T : struct
    {
        var real = new double[Rounds];
        var direct = new double[Rounds];
        for (var round = 0; round < Rounds; round++)
        {
            real[round] = NanosecondsPerGrowingAppend(() => Fill(new ColumnStorage<T>(), value));
            direct[round] = NanosecondsPerGrowingAppend(() => Fill(new DirectAppendStorage<T>(), value));
        }

        Report($"Append of {typeof(T).Name} with growth", real);
        Report($"Direct append of {typeof(T).Name} with growth", direct);
    }

    // Collected first, so that neither side pays for the garbage of the other.
    private static double NanosecondsPerGrowingAppend(Action fill)
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        var start = Stopwatch.GetTimestamp();
        fill();
        return Nanoseconds(Stopwatch.GetTimestamp() - start) / AppendedRows;
    }

    private static long TimeAppends<T>(ColumnStorage<T> storage, T value)
        where T : struct
    {
        long ticks = 0;
        for (var pass = 0; pass < AppendPasses; pass++)
        {
            storage.RemoveRange(0, storage.Count);
            var start = Stopwatch.GetTimestamp();
            Fill(storage, value);
            ticks += Stopwatch.GetTimestamp() - start;
        }

        Assert.Equal(AppendedRows, storage.Count);
        return ticks;
    }

    private static long TimeAppends<T>(DirectAppendStorage<T> storage, T value)
        where T : struct
    {
        long ticks = 0;
        for (var pass = 0; pass < AppendPasses; pass++)
        {
            storage.Clear();
            var start = Stopwatch.GetTimestamp();
            Fill(storage, value);
            ticks += Stopwatch.GetTimestamp() - start;
        }

        Assert.Equal(AppendedRows, storage.Count);
        return ticks;
    }

    private static void Fill<T>(ColumnStorage<T> storage, T value)
        where T : struct
    {
        for (var row = 0; row < AppendedRows; row++)
        {
            storage.Append(value);
        }
    }

    private static void Fill<T>(DirectAppendStorage<T> storage, T value)
        where T : struct
    {
        for (var row = 0; row < AppendedRows; row++)
        {
            storage.Append(value);
        }
    }

    private static double NanosecondsPerItem(long items, Func<long> sum, long expected)
    {
        var start = Stopwatch.GetTimestamp();
        var result = sum();
        var ticks = Stopwatch.GetTimestamp() - start;
        Assert.Equal(expected, result);
        return Nanoseconds(ticks) / items;
    }

    private static double Nanoseconds(long ticks) => ticks * (1e9 / Stopwatch.Frequency);

    private static double Median(double[] values) => values.Order().ElementAt(values.Length / 2);

    private void Report(string what, double[] nsPerRow) =>
        output.WriteLine($"{what}: median {Median(nsPerRow):F2} ns/row (min {nsPerRow.Min():F2}, max {nsPerRow.Max():F2})");

    /// <summary>
    /// The append as it was before it went through <c>InsertAt</c>, with the same fields, row width and
    /// checks, so that the path is the only difference with the real one.
    /// </summary>
    private sealed class DirectAppendStorage<T>(int width = 1)
        where T : struct
    {
        private const int InitialCapacityRows = 4;

        private T[] _values = [];

        private int Width { get; } = width;

        public int Count { get; private set; }

        public void Append(T value)
        {
            ReserveRow();
            Count++;
            RowAt(Count - 1).Fill(value);
        }

        public void Clear() => Count = 0;

        private void ReserveRow()
        {
            if (Count * Width == _values.Length)
            {
                var capacityRows = Math.Max(InitialCapacityRows, checked(Count * 2));
                Array.Resize(ref _values, checked(capacityRows * Width));
            }
        }

        private Span<T> RowAt(int row)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(row);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(row, Count);
            return _values.AsSpan(row * Width, Width);
        }
    }

    /// <summary>A table of ids, with the indices asked for, that keeps its number of rows.</summary>
    private sealed class MeasuredTable
    {
        private readonly EntityTable<Id> _table = new();
        private readonly OwnerIndex<Id, Id>? _owners;
        private readonly int _rows;

        public MeasuredTable(int rows, Indices indices)
        {
            _rows = rows;
            if (indices is Indices.Id or Indices.Both)
            {
                _table.AddIdIndex(OwnerSystemId);
            }

            if (indices is Indices.Owner or Indices.Both)
            {
                _owners = _table.AddOwnerIndex<Id>(OwnerSystemId);
            }

            Refill();
        }

        public int Count => _table.Count;

        /// <summary>Ticks spent inside <c>Compact</c> alone; marking and refilling are not timed.</summary>
        public long TimeCompactions(int compactions)
        {
            long ticks = 0;
            for (var compaction = 0; compaction < compactions; compaction++)
            {
                for (var row = 0; row < _rows; row += MarkedEvery)
                {
                    _table.MarkRemoved(row);
                }

                var start = Stopwatch.GetTimestamp();
                _table.Compact();
                ticks += Stopwatch.GetTimestamp() - start;
                Refill();
            }

            return ticks;
        }

        public long SumThroughIdAt(int passes)
        {
            long sum = 0;
            for (var pass = 0; pass < passes; pass++)
            {
                for (var row = 0; row < _table.Count; row++)
                {
                    sum += _table.IdAt(row).Value;
                }
            }

            return sum;
        }

        public long SumThroughIds(int passes)
        {
            long sum = 0;
            for (var pass = 0; pass < passes; pass++)
            {
                foreach (var id in _table.Ids)
                {
                    sum += id.Value;
                }
            }

            return sum;
        }

        // A fixed set of owners, so that each keeps about the same number of rows over time.
        private void Refill()
        {
            var ownerCount = Math.Max(1, _rows / RowsPerOwner);
            while (_table.Count < _rows)
            {
                var id = _table.Add();
                _owners?.SetOwner(_table.Count - 1, new Id((id.Value % ownerCount) + 1));
            }
        }
    }

    private readonly record struct Id : IEntityId<Id>
    {
        public Id(long value) => Value = EntityIdValue.Checked(value);

        public long Value { get; }

        public static Id FromValue(long value) => new(value);

        public int CompareTo(Id other) => Value.CompareTo(other.Value);
    }
}
