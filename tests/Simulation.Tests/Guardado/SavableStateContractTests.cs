using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;
using Xunit;
using Xunit.Sdk;
using static TheGrass.Simulation.Tests.Guardado.SavableStateRoundTrip;

namespace TheGrass.Simulation.Tests.Guardado;

// guardado-y-carga 002: the ISavableState contract, on a fake system with state and a derived index.
public class SavableStateContractTests
{
    [Fact]
    public void RoundTrip_GivesTheSameHash()
    {
        var original = Ledger();
        var hash = Hash(original);
        var target = new FakeLedger();

        Check(original, target, ledger => ledger.Add(group: 1, amount: 1));

        Assert.Equal(hash, Hash(target));
    }

    [Fact]
    public void RebuildDerived_GivesTheIndexKeptIncrementally()
    {
        var original = Ledger();
        var target = new FakeLedger();

        Load(target, Exported(original), original.StateVersion);

        Assert.NotEmpty(original.Index());
        Assert.Equal(original.Index(), target.Index());
    }

    [Fact]
    public void ImportState_ReplacesWhatTheTargetHeld()
    {
        var original = Ledger();
        var target = new FakeLedger();
        target.Add(group: 9, amount: 99);

        Load(target, Exported(original), original.StateVersion);

        Assert.Equal(Hashed(original), Hashed(target));
        Assert.Equal(original.Index(), target.Index());
    }

    [Fact]
    public void ExportState_ByDefault_WritesWhatIsHashed()
    {
        var ledger = Ledger();

        Assert.Equal(Hashed(ledger), Exported(ledger));
    }

    [Fact]
    public void ExportState_Twice_GivesTheSameBytes()
    {
        var ledger = Ledger();

        var first = Exported(ledger);

        Assert.NotEmpty(first);
        Assert.Equal(first, Exported(ledger));
    }

    [Fact]
    public void Snapshot_AfterTheLiveSystemChanges_KeepsTheBytesOfTheCopy()
    {
        var ledger = Ledger();
        var hashed = Hashed(ledger);
        var snapshot = ledger.CaptureForSave(new ArrayArena());

        ledger.Add(group: 3, amount: 30);
        ledger.Remove(1);

        Assert.Equal(hashed, Hashed(snapshot));
        Assert.Equal(hashed, Exported(snapshot));
    }

    [Theory]
    [InlineData(FakeLedger.CurrentVersion + 1)]
    [InlineData(int.MaxValue)]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void ImportState_OfAVersionItCannotRead_IsInvalidDataNamingTheSystem(int savedStateVersion)
    {
        var target = new FakeLedger();

        var error = Assert.Throws<InvalidDataException>(
            () => Load(target, Exported(Ledger()), savedStateVersion));

        Assert.Contains("'fake-ledger'", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ImportState_OfAnOlderSupportedVersion_ConvertsItInMemory()
    {
        // Version 1 had no group: every entry belonged to the first one.
        var versionOne = Written(writer =>
        {
            writer.Write(8);
            writer.WriteCount(1);
            writer.Write(7);
            writer.Write(70L);
        });
        var expected = new FakeLedger();
        Load(expected, Written(writer => WriteOneEntry(writer, nextId: 8, id: 7, group: 0, amount: 70)), 2);
        var target = new FakeLedger();

        Load(target, versionOne, savedStateVersion: 1);

        Assert.Equal(Hashed(expected), Hashed(target));
        Assert.Equal(expected.Index(), target.Index());
    }

    [Theory]
    [InlineData(1, 3, 2)]
    [InlineData(2, 3, 3)]
    [InlineData(0, 3, 0)]
    public void ThrowIfUnreadable_BelowTheOldestReadable_OrBelowOne_IsInvalidData(
        int savedStateVersion, int currentVersion, int oldestReadable)
    {
        var system = new FakeLedger { StateVersion = currentVersion };

        Assert.Throws<InvalidDataException>(
            () => system.ThrowIfUnreadable(savedStateVersion, oldestReadable));
    }

    [Theory]
    [InlineData(1, 1, 1)]
    [InlineData(1, 3, 1)]
    [InlineData(2, 3, 2)]
    [InlineData(3, 3, 1)]
    public void ThrowIfUnreadable_BetweenTheOldestReadableAndTheCurrentOne_Accepts(
        int savedStateVersion, int currentVersion, int oldestReadable)
    {
        var system = new FakeLedger { StateVersion = currentVersion };

        system.ThrowIfUnreadable(savedStateVersion, oldestReadable);
    }

    [Theory]
    [InlineData(Defect.ImportLosesAmounts)]
    [InlineData(Defect.ImportLeavesBytesUnread)]
    [InlineData(Defect.SnapshotReadsTheLiveState)]
    public void Check_OfABrokenSystem_Fails(Defect defect)
    {
        var original = Ledger(defect);

        Assert.ThrowsAny<XunitException>(
            () => Check(original, new FakeLedger(defect), ledger => ledger.Add(group: 1, amount: 1)));
    }

    // Entries of several groups, with a gap in the ids.
    private static FakeLedger Ledger(Defect defect = Defect.None)
    {
        var ledger = new FakeLedger(defect);
        ledger.Add(group: 2, amount: 10);
        ledger.Add(group: 1, amount: long.MaxValue);
        ledger.Add(group: 2, amount: -5);
        ledger.Add(group: 1, amount: 40);
        ledger.Remove(2);
        return ledger;
    }

    private static ulong Hash(IHashableState state) => new StateHasher([state]).Compute().Total;

    private static void WriteOneEntry(ICanonicalWriter writer, int nextId, int id, int group, long amount)
    {
        writer.Write(nextId);
        writer.WriteCount(1);
        writer.Write(id);
        writer.Write(group);
        writer.Write(amount);
    }

    public enum Defect
    {
        None,
        ImportLosesAmounts,
        ImportLeavesBytesUnread,
        SnapshotReadsTheLiveState,
    }

    // Entries in id order, plus an index by group that is derived from them.
    private sealed class FakeLedger(Defect defect = Defect.None) : ISavableState
    {
        public const int CurrentVersion = 2;

        private readonly List<Entry> _entries = [];
        private readonly SortedDictionary<int, List<int>> _byGroup = [];
        private int _nextId;

        public string SystemId => "fake-ledger";

        public int StateVersion { get; init; } = CurrentVersion;

        public void Add(int group, long amount) => Index(Append(new Entry(_nextId++, group, amount)));

        public void Remove(int id)
        {
            var at = _entries.FindIndex(entry => entry.Id == id);
            var group = _entries[at].Group;
            _entries.RemoveAt(at);
            _byGroup[group].Remove(id);
            if (_byGroup[group].Count == 0)
            {
                _byGroup.Remove(group);
            }
        }

        public string[] Index() =>
            [.. _byGroup.Select(group => $"{group.Key}: {string.Join(",", group.Value)}")];

        public void WriteState(ICanonicalWriter writer) => Write(writer, _nextId, CollectionsMarshal.AsSpan(_entries));

        public ISaveSnapshot CaptureForSave(ISnapshotArena arena) =>
            defect == Defect.SnapshotReadsTheLiveState
                ? new LiveSnapshot(this)
                : new Snapshot(_nextId, arena.Copy<Entry>(CollectionsMarshal.AsSpan(_entries)));

        public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context)
        {
            this.ThrowIfUnreadable(savedStateVersion, oldestReadable: 1);
            _nextId = reader.ReadInt32();
            _entries.Clear();
            _byGroup.Clear();
            var count = reader.ReadCount();
            for (var i = 0; i < count; i++)
            {
                var id = reader.ReadInt32();
                var group = savedStateVersion >= 2 ? reader.ReadInt32() : 0;
                var amount = reader.ReadInt64();
                var isLast = i == count - 1;
                Append(new Entry(id, group, defect == Defect.ImportLosesAmounts && isLast ? 0 : amount));
            }
        }

        public void RebuildDerived(ILoadContext context)
        {
            _byGroup.Clear();
            _entries.ForEach(Index);
        }

        void ISavableState.ExportState(ICanonicalWriter writer)
        {
            WriteState(writer);
            if (defect == Defect.ImportLeavesBytesUnread)
            {
                writer.Write(0);
            }
        }

        private Entry Append(Entry entry)
        {
            _entries.Add(entry);
            return entry;
        }

        private void Index(Entry entry)
        {
            if (!_byGroup.TryGetValue(entry.Group, out var ids))
            {
                _byGroup.Add(entry.Group, ids = []);
            }

            ids.Add(entry.Id);
        }

        private static void Write(ICanonicalWriter writer, int nextId, ReadOnlySpan<Entry> entries)
        {
            writer.Write(nextId);
            writer.WriteCount(entries.Length);
            foreach (var entry in entries)
            {
                writer.Write(entry.Id);
                writer.Write(entry.Group);
                writer.Write(entry.Amount);
            }
        }

        private sealed class Snapshot(int nextId, ReadOnlyMemory<Entry> entries) : ISaveSnapshot
        {
            public void WriteState(ICanonicalWriter writer) => Write(writer, nextId, entries.Span);
        }

        private sealed class LiveSnapshot(FakeLedger ledger) : ISaveSnapshot
        {
            public void WriteState(ICanonicalWriter writer) => ledger.WriteState(writer);
        }
    }

    private readonly record struct Entry(int Id, int Group, long Amount);

    private sealed class ArrayArena : ISnapshotArena
    {
        public ReadOnlyMemory<T> Copy<T>(ReadOnlySpan<T> source)
            where T : unmanaged => source.ToArray();
    }
}
