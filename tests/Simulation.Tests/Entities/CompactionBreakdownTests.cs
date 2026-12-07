using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using TheGrass.Simulation.Entities;
using Xunit;

namespace TheGrass.Simulation.Tests.Entities;

/// <summary>
/// Where the time of a compaction goes (TD-117 and TD-118, story entidades 016). They time the machine, so
/// they are explicit. Build in Release and run the test executable with
/// <c>-explicit only -class TheGrass.Simulation.Tests.Entities.CompactionBreakdownTests -showLiveOutput</c>.
/// The index cases replay what <c>IdIndex</c> and <c>OwnerIndex</c> do when rows are removed, one phase at a
/// time, because the real code cannot be timed by parts.
/// </summary>
public sealed class CompactionBreakdownTests(ITestOutputHelper output)
{
    // The same shape as the measures of story entidades 015: one row marked out of ten.
    private const int MarkedEvery = 10;
    private const int RowsPerOwner = 10;
    private const int Rounds = 5;
    private const int RowsCompactedPerRound = 20_000_000;
    private const int MinimumCompactions = 50;

    // The replays rebuild their structure after every compaction, which is not timed but is slow.
    private const int ReplicaRowsPerRound = 4_000_000;
    private const int MinimumReplicaCompactions = 5;

    // Keeps the compiler from dropping a loop whose result nobody reads.
    private static long Sink;

    public enum Removal
    {
        StorageOfIds,
        StorageOfMarks,
        ReferenceLoop,
    }

    public enum IdPhase
    {
        ReadIds,
        RemoveMarked,
        RewriteSurvivors,
        Both,
    }

    public enum OwnerPhase
    {
        UnlinkMarked,
        RemoveFromOwnerColumn,
        Both,
    }

    public static readonly TheoryData<int, Removal> RemovalCases = new MatrixTheoryData<int, Removal>(
        [1_000, 100_000, 1_000_000], Enum.GetValues<Removal>());

    public static readonly TheoryData<int, IdPhase> IdCases = new MatrixTheoryData<int, IdPhase>(
        [1_000, 100_000, 1_000_000], Enum.GetValues<IdPhase>());

    public static readonly TheoryData<int, OwnerPhase> OwnerCases = new MatrixTheoryData<int, OwnerPhase>(
        [1_000, 100_000, 1_000_000], Enum.GetValues<OwnerPhase>());

    // TD-117: the cost of the removal loop on its own, against a plain loop over an array.
    [Theory(Explicit = true)]
    [MemberData(nameof(RemovalCases))]
    public void RemoveRows_CostPerRow(int rows, Removal removal) =>
        Report($"RemoveRows {removal}, {rows} rows", MeasureRemoval(rows, removal));

    // TD-118: what the dictionary of the id index costs, by phase.
    [Theory(Explicit = true)]
    [MemberData(nameof(IdCases))]
    public void IdIndex_RemovalPhases_CostPerRow(int rows, IdPhase phase) =>
        Report($"IdIndex {phase}, {rows} rows", MeasureIdPhase(rows, phase));

    // TD-118: what the lists of the owner index cost, by phase.
    [Theory(Explicit = true)]
    [MemberData(nameof(OwnerCases))]
    public void OwnerIndex_RemovalPhases_CostPerRow(int rows, OwnerPhase phase) =>
        Report($"OwnerIndex {phase}, {rows} rows", MeasureOwnerPhase(rows, phase));

    private static double[] MeasureRemoval(int rows, Removal removal)
    {
        var mask = MarkedEveryTenth(rows);
        var compactions = Math.Max(MinimumCompactions, RowsCompactedPerRound / rows);
        return removal switch
        {
            Removal.StorageOfIds => MeasureStorage(rows, mask, compactions, new Id(7)),
            Removal.StorageOfMarks => MeasureStorage(rows, mask, compactions, true),
            _ => MeasureReferenceLoop(rows, mask, compactions),
        };
    }

    private static double[] MeasureStorage<T>(int rows, bool[] mask, int compactions, T value)
        where T : struct
    {
        var storage = new ColumnStorage<T>();
        Refill(storage, rows, value);
        return Run(rows, compactions, () => storage.RemoveRows(mask), () => Refill(storage, rows, value));
    }

    // The loop a specialised removal would be: one array, no row width, no bounds checks of a span.
    private static double[] MeasureReferenceLoop(int rows, bool[] mask, int compactions)
    {
        var values = new long[rows];
        return Run(rows, compactions, () => Sink = CompactArray(values, mask), () => Array.Fill(values, 7L));
    }

    private static int CompactArray(long[] values, bool[] mask)
    {
        var kept = 0;
        for (var row = 0; row < values.Length; row++)
        {
            if (!mask[row])
            {
                values[kept] = values[row];
                kept++;
            }
        }

        return kept;
    }

    private static void Refill<T>(ColumnStorage<T> storage, int rows, T value)
        where T : struct
    {
        while (storage.Count < rows)
        {
            storage.Append(value);
        }
    }

    // The structures evolve as the table does: the marked rows go, new ids come in, and the freed entries
    // are reused, so that memory is as scattered as after a long run. Rebuilding them each time would not be.
    private static double[] MeasureIdPhase(int rows, IdPhase phase)
    {
        var state = new ReplayState(rows);
        state.IndexIds();
        return Run(rows, state.Compactions, () => state.CompactIds(phase), state.AddNewRows);
    }

    private static double[] MeasureOwnerPhase(int rows, OwnerPhase phase)
    {
        var state = new ReplayState(rows);
        state.IndexOwners();
        return Run(rows, state.Compactions, () => state.CompactOwners(phase), state.AddNewRows);
    }

    /// <summary>
    /// The same loops as <c>IdIndex.RemoveRows</c> and <c>OwnerIndex.RemoveRows</c>, over ids that keep
    /// growing. Only the phase asked for is timed; the others run first or last, outside the timing, so that
    /// the state is the same whatever is measured.
    /// </summary>
    private sealed class ReplayState
    {
        private readonly int _rows;
        private readonly bool[] _marked;
        private readonly long[] _idOfRow;
        private readonly int _ownerCount;
        private readonly Dictionary<long, int> _rowOfId = [];
        private readonly Dictionary<long, List<long>> _owned = [];
        private readonly ColumnStorage<long> _owners = new();
        private long _nextId = 1;
        private int _kept;
        private bool _indexesIds;
        private bool _indexesOwners;

        public ReplayState(int rows)
        {
            _rows = rows;
            _marked = MarkedEveryTenth(rows);
            _idOfRow = new long[rows];
            _ownerCount = Math.Max(1, rows / RowsPerOwner);
            Compactions = Math.Max(MinimumReplicaCompactions, ReplicaRowsPerRound / rows);
            AddNewRows();
        }

        public int Compactions { get; }

        public void IndexIds()
        {
            _indexesIds = true;
            for (var row = 0; row < _rows; row++)
            {
                _rowOfId.Add(_idOfRow[row], row);
            }
        }

        public void IndexOwners()
        {
            _indexesOwners = true;
            for (var row = 0; row < _rows; row++)
            {
                Link(_idOfRow[row]);
            }
        }

        /// <summary>Compacts the id index and returns the ticks of the phase asked for.</summary>
        public long CompactIds(IdPhase phase)
        {
            long ticks;
            switch (phase)
            {
                case IdPhase.ReadIds:
                    ticks = TimeOf(() => Sink = ReadIds());
                    RemoveAndRewrite();
                    break;
                case IdPhase.RemoveMarked:
                    ticks = TimeOf(RemoveMarkedIds);
                    RewriteSurvivors();
                    break;
                case IdPhase.RewriteSurvivors:
                    RemoveMarkedIds();
                    ticks = TimeOf(RewriteSurvivors);
                    break;
                default:
                    ticks = TimeOf(RemoveAndRewrite);
                    break;
            }

            DropMarkedRows();
            return ticks;
        }

        /// <summary>Compacts the owner index and its column, and returns the ticks of the phase asked for.</summary>
        public long CompactOwners(OwnerPhase phase)
        {
            long ticks;
            switch (phase)
            {
                case OwnerPhase.UnlinkMarked:
                    ticks = TimeOf(UnlinkMarked);
                    _owners.RemoveRows(_marked);
                    break;
                case OwnerPhase.RemoveFromOwnerColumn:
                    UnlinkMarked();
                    ticks = TimeOf(() => _owners.RemoveRows(_marked));
                    break;
                default:
                    ticks = TimeOf(() =>
                    {
                        UnlinkMarked();
                        _owners.RemoveRows(_marked);
                    });
                    break;
            }

            DropMarkedRows();
            return ticks;
        }

        // Untimed: the table gets its rows back, with the next ids, in every index it keeps.
        public void AddNewRows()
        {
            for (var row = _kept; row < _rows; row++)
            {
                var id = _nextId++;
                _idOfRow[row] = id;
                if (_indexesIds)
                {
                    _rowOfId[id] = row;
                }

                if (_indexesOwners)
                {
                    Link(id);
                }
            }

            _kept = _rows;
            while (_owners.Count < _rows)
            {
                _owners.Append(7L);
            }
        }

        private long ReadIds()
        {
            long sum = 0;
            for (var row = 0; row < _rows; row++)
            {
                sum += _marked[row] ? 0 : _idOfRow[row];
            }

            return sum;
        }

        private void RemoveMarkedIds()
        {
            for (var row = 0; row < _rows; row++)
            {
                if (_marked[row])
                {
                    _rowOfId.Remove(_idOfRow[row]);
                }
            }
        }

        private void RewriteSurvivors()
        {
            var kept = 0;
            for (var row = 0; row < _rows; row++)
            {
                if (!_marked[row])
                {
                    _rowOfId[_idOfRow[row]] = kept;
                    kept++;
                }
            }
        }

        private void RemoveAndRewrite()
        {
            var kept = 0;
            for (var row = 0; row < _rows; row++)
            {
                var id = _idOfRow[row];
                if (_marked[row])
                {
                    _rowOfId.Remove(id);
                    continue;
                }

                if (kept != row)
                {
                    _rowOfId[id] = kept;
                }

                kept++;
            }
        }

        // The same steps as OwnerIndex.Unlink for each marked row.
        private void UnlinkMarked()
        {
            for (var row = 0; row < _rows; row++)
            {
                if (!_marked[row])
                {
                    continue;
                }

                var id = _idOfRow[row];
                var owner = OwnerOf(id);
                var ids = _owned[owner];
                ids.RemoveAt(CollectionsMarshal.AsSpan(ids).BinarySearch(id));
                if (ids.Count == 0)
                {
                    _owned.Remove(owner);
                }
            }
        }

        private void Link(long id)
        {
            var owner = OwnerOf(id);
            if (!_owned.TryGetValue(owner, out var ids))
            {
                _owned.Add(owner, ids = []);
            }

            ids.Add(id);
        }

        private long OwnerOf(long id) => (id % _ownerCount) + 1;

        private void DropMarkedRows()
        {
            _kept = 0;
            for (var row = 0; row < _rows; row++)
            {
                if (!_marked[row])
                {
                    _idOfRow[_kept++] = _idOfRow[row];
                }
            }
        }
    }

    private static bool[] MarkedEveryTenth(int rows) =>
        [.. Enumerable.Range(0, rows).Select(row => row % MarkedEvery == 0)];

    private static double[] Run(int rows, int compactions, Action compact, Action refill) =>
        Run(rows, compactions, () => TimeOf(compact), refill);

    private static long TimeOf(Action action)
    {
        var start = Stopwatch.GetTimestamp();
        action();
        return Stopwatch.GetTimestamp() - start;
    }

    // The first round warms up and is not reported; compact returns the ticks it wants counted.
    private static double[] Run(int rows, int compactions, Func<long> compact, Action refill)
    {
        var nsPerRow = new double[Rounds];
        for (var round = -1; round < Rounds; round++)
        {
            long ticks = 0;
            for (var compaction = 0; compaction < compactions; compaction++)
            {
                ticks += compact();
                refill();
            }

            if (round >= 0)
            {
                nsPerRow[round] = ticks * (1e9 / Stopwatch.Frequency) / ((double)compactions * rows);
            }
        }

        return nsPerRow;
    }

    private void Report(string what, double[] nsPerRow)
    {
        var median = nsPerRow.Order().ElementAt(nsPerRow.Length / 2);
        output.WriteLine($"{what}: median {median:F2} ns/row (min {nsPerRow.Min():F2}, max {nsPerRow.Max():F2})");
    }

    private readonly record struct Id : IEntityId<Id>
    {
        public Id(long value) => Value = EntityIdValue.Checked(value);

        public long Value { get; }

        public static Id FromValue(long value) => new(value);

        public int CompareTo(Id other) => Value.CompareTo(other.Value);
    }
}
