using TheGrass.Simulation.Content;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Tests.Entities;
using Xunit;

namespace TheGrass.Simulation.Tests.Guardado;

// CA-GUA005-4, with entidades 009: entity ids that no export writes make the load a corrupt one.
public class TableLoadTests
{
    [Theory]
    [InlineData(3L, 2L, 1L, LoadStatus.Damaged)]
    [InlineData(3L, 1L, 1L, LoadStatus.Damaged)]
    [InlineData(3L, 1L, 3L, LoadStatus.Damaged)]
    [InlineData(3L, 1L, 2L, LoadStatus.Loaded)]
    public void IdsThatNoExportWrites_AreRejectedByName(long nextId, long first, long second, LoadStatus expected)
    {
        var saved = new Roster();
        saved.Table.Add();
        saved.Table.Add();
        var corrupt = new CanonicalWriter();
        corrupt.Write(nextId);
        corrupt.WriteCount(2);
        corrupt.Write(first);
        corrupt.Write(second);
        var bytes = SavedGame.WithSection(
            new FakeWorld(saved), "roster", _ => corrupt.WrittenBytes.ToArray());

        var result = WorldLoader.Load(
            SavedGame.Stream(bytes),
            () => new FakeWorld(new Roster()).World,
            new ContentIdResolver(new ContentAliasTable([])));

        Assert.Equal(expected, result.Status);
        Assert.Equal(expected == LoadStatus.Loaded ? null : "roster", result.Section);
    }

    private sealed class Roster : ISavableState
    {
        public EntityTable<SettlerId> Table { get; } = new();

        public string SystemId => "roster";

        public int StateVersion => 1;

        public void WriteState(ICanonicalWriter writer) => TableExport.WriteOwnedRows(writer, Table);

        public ISaveSnapshot CaptureForSave(ISnapshotArena arena)
        {
            var writer = new CanonicalWriter();
            WriteState(writer);
            return new Snapshot(writer.WrittenBytes.ToArray());
        }

        public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context) =>
            TableImport.Restore(Table, TableImport.ReadOwnedRows<SettlerId>(reader));

        public void RebuildDerived(ILoadContext context)
        {
        }
    }
}
