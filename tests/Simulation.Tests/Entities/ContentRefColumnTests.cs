using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Hashing;
using Xunit;

namespace TheGrass.Simulation.Tests.Entities;

public sealed class ContentRefColumnTests
{
    [Fact]
    public void Write_Column_WritesTheReferencedTextsInOrdinalOrderAndThenTheOrdinals()
    {
        var content = Content("wood", "adobe", "stone", "reed");
        var column = References(content, "wood", "adobe", "wood", "stone");
        var writer = new CanonicalWriter();

        ContentRefColumn.Write(writer, column, content);

        var expected = new CanonicalWriter();
        expected.WriteCount(3);
        expected.Write("adobe");
        expected.Write("stone");
        expected.Write("wood");
        expected.Write(2);
        expected.Write(0);
        expected.Write(2);
        expected.Write(1);
        Assert.Equal(expected.WrittenBytes.ToArray(), writer.WrittenBytes.ToArray());
    }

    [Fact]
    public void Write_ContentLoadedInAnotherOrder_WritesTheSameBytes()
    {
        string[] column = ["reed", "adobe", "reed"];

        Assert.Equal(
            Export(Content("adobe", "reed", "stone"), column),
            Export(Content("stone", "reed", "adobe"), column));
    }

    // The load integers of the same texts differ: an extra entry shifts them, a fake reverses them.
    [Fact]
    public void Write_ContentWithOtherLoadIntegers_WritesTheSameBytes()
    {
        string[] column = ["stone", "adobe", "reed"];
        var plain = Export(Content("adobe", "reed", "stone"), column);

        Assert.Equal(plain, Export(Content("adobe", "clay", "reed", "stone"), column));
        Assert.Equal(plain, Export(new ListedContent("stone", "reed", "adobe"), column));
    }

    [Fact]
    public void Write_EmptyColumn_WritesAnEmptyList()
    {
        var writer = new CanonicalWriter();

        ContentRefColumn.Write(writer, [], Content("adobe"));

        var expected = new CanonicalWriter();
        expected.WriteCount(0);
        Assert.Equal(expected.WrittenBytes.ToArray(), writer.WrittenBytes.ToArray());
    }

    [Fact]
    public void Write_ReferenceTheContentCannotName_ThrowsAndWritesNothing()
    {
        var writer = new CanonicalWriter();

        Assert.ThrowsAny<Exception>(() => ContentRefColumn.Write(writer, [0, 1], Content("adobe")));

        Assert.Equal(0, writer.WrittenBytes.Length);
    }

    [Fact]
    public void AddContentRefColumn_OldAndNewRows_ReferenceNothing()
    {
        var table = new EntityTable<HolderId>();
        table.Add();

        var column = table.AddContentRefColumn("stores");
        table.Add();

        Assert.Equal([ContentRefColumn.None, ContentRefColumn.None], column.Rows.ToArray());
    }

    [Fact]
    public void Write_RowsThatReferenceNothing_WritesNoneAndKeepsItOutOfTheList()
    {
        var content = Content("adobe", "wood");
        var writer = new CanonicalWriter();

        ContentRefColumn.Write(writer, [ContentRefColumn.None, content.IdOf("adobe"), ContentRefColumn.None], content);

        var expected = new CanonicalWriter();
        expected.WriteCount(1);
        expected.Write("adobe");
        expected.Write(-1);
        expected.Write(0);
        expected.Write(-1);
        Assert.Equal(expected.WrittenBytes.ToArray(), writer.WrittenBytes.ToArray());
    }

    [Fact]
    public void Write_ColumnThatOnlyReferencesNothing_WritesAnEmptyListAndNone()
    {
        var writer = new CanonicalWriter();

        ContentRefColumn.Write(writer, [ContentRefColumn.None], Content("adobe"));

        var expected = new CanonicalWriter();
        expected.WriteCount(0);
        expected.Write(-1);
        Assert.Equal(expected.WrittenBytes.ToArray(), writer.WrittenBytes.ToArray());
    }

    [Theory]
    [InlineData(-2)]
    [InlineData(int.MinValue)]
    public void Write_NegativeReferenceOtherThanNone_ThrowsAndWritesNothing(int reference)
    {
        var writer = new CanonicalWriter();

        Assert.ThrowsAny<Exception>(
            () => ContentRefColumn.Write(writer, [ContentRefColumn.None, reference], Content("adobe")));

        Assert.Equal(0, writer.WrittenBytes.Length);
    }

    private static byte[] Export(IContentTable<int> content, string[] textIds)
    {
        var writer = new CanonicalWriter();
        ContentRefColumn.Write(writer, References(content, textIds), content);
        return writer.WrittenBytes.ToArray();
    }

    private static int[] References(IContentTable<int> content, params string[] textIds) =>
        textIds.Select(content.IdOf).ToArray();

    private static ContentTable<int> Content(params string[] textIds) =>
        new(textIds.Select(textId => new ContentEntry<int>(textId, 0, "base")));

    private readonly record struct HolderId(long Value) : IEntityId<HolderId>
    {
        public static HolderId FromValue(long value) => new(value);

        public int CompareTo(HolderId other) => Value.CompareTo(other.Value);
    }

    // Numbers the entries as listed, which the real table never does.
    private sealed class ListedContent(params string[] textIds) : IContentTable<int>
    {
        private readonly List<string> _textIds = [.. textIds];

        public int Count => _textIds.Count;

        public bool Contains(int id) => id >= 0 && id < _textIds.Count;

        public int IdOf(string textId) => _textIds.IndexOf(textId);

        public int Get(int id) => throw new NotSupportedException();

        public string TextIdOf(int id) => _textIds[id];

        public string OriginOf(int id) => throw new NotSupportedException();
    }
}
