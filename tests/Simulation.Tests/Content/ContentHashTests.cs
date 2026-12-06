using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Content;

public class ContentHashTests
{
    // Computed outside the implementation: SHA-256 over little-endian int64 counts, numbers and
    // double bits, with every text as its int64 UTF-8 byte length followed by the bytes.
    private const string GoldenHash = "fd16074635bc153251c096087a9f7f12de5f7d7347707b2311c13339affc83bd";

    private const string NoTablesHash = "af5570f5a1810b7af78caf4bc70a660f0df51e42baf91d4de5b2328de0e83dfc";

    [Fact]
    public void Hash_SampleContent_MatchesTheGoldenVector()
    {
        var set = SetOf(("crops", Table(Crops())), ("resources", Table(Resources())));

        Assert.Equal(GoldenHash, set.Hash);
    }

    [Fact]
    public void Hash_NoTables_MatchesTheGoldenVector()
    {
        Assert.Equal(NoTablesHash, SetOf().Hash);
    }

    [Fact]
    public void Hash_EntriesAndTablesInAnotherOrder_IsTheSame()
    {
        var set = SetOf(("resources", Table(Resources().Reverse())), ("crops", Table(Crops())));

        Assert.Equal(GoldenHash, set.Hash);
    }

    [Fact]
    public void Create_Tables_ArePublishedInTheSet()
    {
        var crops = Table(Crops());

        var set = SetOf(("crops", crops));

        Assert.Same(crops, Assert.Single(set.Tables).Value);
    }

    [Fact]
    public void Hash_OnlyTheOriginChanges_IsTheSame()
    {
        var fromMod = Resources().Select(entry => entry with { Origin = "mod_a" });

        var set = SetOf(("crops", Table(Crops())), ("resources", Table(fromMod)));

        Assert.Equal(GoldenHash, set.Hash);
    }

    [Theory]
    [InlineData("Timber", long.MaxValue, 0.0)]
    [InlineData("Wood", long.MaxValue - 1, 0.0)]
    [InlineData("Wood", long.MaxValue, double.Epsilon)]
    public void Hash_OneValueChanges_Changes(string name, long amount, double factor)
    {
        var changed = Resources().Select(entry =>
            entry.TextId == "firewood" ? entry with { Value = new SampleDef(name, amount, factor) } : entry);

        var set = SetOf(("crops", Table(Crops())), ("resources", Table(changed)));

        Assert.NotEqual(GoldenHash, set.Hash);
    }

    [Fact]
    public void Hash_OneIdChanges_Changes()
    {
        var renamed = Resources().Select(entry =>
            entry.TextId == "firewood" ? entry with { TextId = "lenb" } : entry);

        var set = SetOf(("crops", Table(Crops())), ("resources", Table(renamed)));

        Assert.NotEqual(GoldenHash, set.Hash);
    }

    [Fact]
    public void Hash_EntryMovedToAnotherTable_Changes()
    {
        var entry = Entry("firewood", "Wood", 1, 1.0);

        var first = SetOf(("crops", Table([entry])), ("resources", Table([])));
        var second = SetOf(("crops", Table([])), ("resources", Table([entry])));

        Assert.NotEqual(first.Hash, second.Hash);
    }

    [Fact]
    public void Hash_TableRenamed_Changes()
    {
        var set = SetOf(("crops", Table(Crops())), ("materials", Table(Resources())));

        Assert.NotEqual(GoldenHash, set.Hash);
    }

    [Theory]
    [InlineData("1.50", "1.5")]
    [InlineData("0.250", "0.25")]
    [InlineData("4.000", "4")]
    public void Hash_SameRatioWrittenTwoWays_IsTheSame(string first, string second)
    {
        Assert.Equal(HashOfRatio(first), HashOfRatio(second));
    }

    [Theory]
    [InlineData("1.50", "1.5")]
    [InlineData("-0.0", "0")]
    public void Hash_SameDoubleWrittenTwoWays_IsTheSame(string first, string second)
    {
        Assert.Equal(HashOfDouble(first), HashOfDouble(second));
    }

    [Theory]
    [InlineData("es-ES")]
    [InlineData("tr-TR")]
    [InlineData("ar-SA")]
    public void Hash_OtherCurrentCulture_IsTheSame(string cultureName)
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);

            var set = SetOf(("crops", Table(Crops())), ("resources", Table(Resources())));

            Assert.Equal(GoldenHash, set.Hash);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Theory]
    [InlineData("ab", "c", "a", "bc")]
    [InlineData("abc", "", "", "abc")]
    public void Hash_AdjacentTextsSplitElsewhere_Differs(string left, string right, string otherLeft, string otherRight)
    {
        Assert.NotEqual(HashOf(new TextPairDef(left, right)), HashOf(new TextPairDef(otherLeft, otherRight)));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Hash_NonFiniteDouble_Fails(double value)
    {
        Assert.Throws<ArgumentException>(() => HashOf(new DoubleDef(value)));
    }

    [Fact]
    public void Hash_TextWithAnUnpairedSurrogate_Fails()
    {
        Assert.ThrowsAny<ArgumentException>(() => HashOf(new TextPairDef("a\ud800", "b")));
    }

    [Fact]
    public void Hash_TableThatCannotBeWritten_FailsNamingIt()
    {
        var error = Assert.Throws<InvalidOperationException>(() => SetOf(("resources", new object())));

        Assert.Contains("'resources'", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Hash_EntryThatCannotBeWritten_FailsNamingIt()
    {
        var table = new ContentTable<int>([new ContentEntry<int>("firewood", 1, "base")]);

        var error = Assert.Throws<InvalidOperationException>(() => SetOf(("resources", table)));

        Assert.Contains("'firewood'", error.Message, StringComparison.Ordinal);
    }

    private static string HashOfRatio(string text) => HashOf(new RatioDef(Ratio.ParseDecimal(text)));

    private static string HashOfDouble(string text) =>
        HashOf(new DoubleDef(double.Parse(text, CultureInfo.InvariantCulture)));

    private static string HashOf<T>(T value) =>
        SetOf(("sample", new ContentTable<T>([new ContentEntry<T>("one", value, "base")]))).Hash;

    private static ContentSet SetOf(params (string Name, object Table)[] tables) =>
        ContentSet.Create(tables.ToDictionary(table => table.Name, table => table.Table));

    private static ContentTable<SampleDef> Table(IEnumerable<ContentEntry<SampleDef>> entries) => new(entries);

    private static ContentEntry<SampleDef> Entry(string textId, string name, long amount, double factor) =>
        new(textId, new SampleDef(name, amount, factor), "base");

    private static ContentEntry<SampleDef>[] Crops() => [Entry("corn", "Maíz", -2, 1.5)];

    private static ContentEntry<SampleDef>[] Resources() =>
    [
        Entry("adobe", "Adobe", 600, 0.25),
        Entry("firewood", "Wood", long.MaxValue, 0.0),
    ];

    private sealed record SampleDef(string Name, long Amount, double Factor) : IContentRecord
    {
        public void WriteCanonical(ContentHashWriter writer)
        {
            writer.WriteText(Name);
            writer.WriteInteger(Amount);
            writer.WriteDouble(Factor);
        }
    }

    // A Ratio is already reduced, so its two integers are its canonical form.
    private sealed record RatioDef(Ratio Value) : IContentRecord
    {
        public void WriteCanonical(ContentHashWriter writer)
        {
            writer.WriteInteger(Value.Numerator);
            writer.WriteInteger(Value.Denominator);
        }
    }

    private sealed record DoubleDef(double Value) : IContentRecord
    {
        public void WriteCanonical(ContentHashWriter writer) => writer.WriteDouble(Value);
    }

    private sealed record TextPairDef(string Left, string Right) : IContentRecord
    {
        public void WriteCanonical(ContentHashWriter writer)
        {
            writer.WriteText(Left);
            writer.WriteText(Right);
        }
    }
}
