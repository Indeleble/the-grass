using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Text;
using Xunit;

namespace TheGrass.Presentation.Tests.Text;

public class AgreementTests
{
    private const string Died =
        "{settler_sex, select, female {{settler} ha muerto (ella)} male {{settler} ha muerto (él)} other {{settler} ha muerto}}";

    private const string Depleted =
        "{resource_gender, select, feminine {{resource} agotada} masculine {{resource} agotado} other {{resource}: sin existencias}}";

    private static readonly TextKey Death = new("alerts.death.body");
    private static readonly TextKey Deaths = new("alerts.deaths.body");
    private static readonly TextKey Exhausted = new("alerts.depleted.body");
    private static readonly TextKey Stock = new("ui.stock");

    [Theory]
    [InlineData("Elena", SettlerSex.Female, "Elena ha muerto (ella)")]
    [InlineData("Marcos", SettlerSex.Male, "Marcos ha muerto (él)")]
    public void Ca11_EachSettlerAgreesWithTheirSex(string name, SettlerSex sex, string expected)
    {
        var catalogue = Spanish((Death.Value, Died));

        Assert.Equal(expected, catalogue.Format(Death, Settler(name, sex)));
    }

    [Theory]
    [InlineData(SettlerSex.Female)]
    [InlineData(SettlerSex.Male)]
    public void Ca11_AnEnglishPhraseWithoutSexDoesNotChange(SettlerSex sex)
    {
        var catalogue = Spanish((Death.Value, Died));
        catalogue.SelectLanguage("en");

        Assert.Equal("Alex has died", catalogue.Format(Death, Settler("Alex", sex)));
    }

    [Theory]
    [InlineData(SettlerSex.Female, "Alex ha muerto (ella)")]
    [InlineData(SettlerSex.Male, "Alex ha muerto (él)")]
    public void Ca12_ASettlerWithANeutralNameAgreesWithTheirSex(SettlerSex sex, string expected)
    {
        var catalogue = Spanish((Death.Value, Died));

        Assert.Equal(expected, catalogue.Format(Death, Settler("Alex", sex)));
    }

    [Fact]
    public void Ca14_AnUnknownSexUsesTheOtherBranch()
    {
        var catalogue = Spanish((Death.Value, Died));

        Assert.Equal("Alex ha muerto", catalogue.Format(Death, Settler("Alex", SettlerSex.Unknown)));
    }

    [Fact]
    public void Ca14_ASettlerGivenOnlyAsTextUsesTheOtherBranch()
    {
        var catalogue = Spanish((Death.Value, Died));

        Assert.Equal("Alex ha muerto", catalogue.Format(Death, TextArguments.Of(("settler", "Alex"))));
        Assert.Empty(catalogue.Diagnostics);
    }

    [Fact]
    public void Ca14_AnAbsentSettlerUsesTheOtherBranch()
    {
        var catalogue = Spanish((Death.Value, "{settler_sex, select, female {Ha muerto ella} other {Ha muerto alguien}}"));

        Assert.Equal("Ha muerto alguien", catalogue.Format(Death, default));
    }

    [Theory]
    [InlineData(3, "Han muerto 3 colonos")]
    [InlineData(1, "Ha muerto 1 colono")]
    [InlineData(0, "Han muerto 0 colonos")]
    public void Ca13_AGroupReceivesTheCountAndKeepsTheGroupPhrase(int count, string expected)
    {
        var catalogue = Spanish(
            (Death.Value, Died),
            (Deaths.Value, "{count, plural, one {Ha muerto {count, number} colono} other {Han muerto {count, number} colonos}}"));

        Assert.Equal(expected, catalogue.Format(Deaths, TextArguments.Of(("settlers", new SettlerGroupArgument(count)))));
    }

    [Fact]
    public void Ca13_AGroupNeverReceivesASex()
    {
        var catalogue = Spanish((Deaths.Value, "{settlers_sex, select, female {a} other {b}}"));

        var text = catalogue.Format(Deaths, TextArguments.Of(("settlers", new SettlerGroupArgument(2))));

        Assert.Equal("[[alerts.deaths.body]]", text);
        Assert.Single(catalogue.Diagnostics, d => d.Kind == TextDiagnosticKind.CompositionFailed);
    }

    [Fact]
    public void Ca13_AGroupAndAnExplicitCountCannotBothBeGiven()
    {
        Assert.Throws<ArgumentException>(
            () => TextArguments.Of(("count", 2), ("settlers", new SettlerGroupArgument(2))));
        Assert.Throws<ArgumentException>(
            () => TextArguments.Of(("settlers", new SettlerGroupArgument(2)), ("count", 2)));
        Assert.Throws<ArgumentException>(
            () => TextArguments.Of(("dead", new SettlerGroupArgument(2)), ("born", new SettlerGroupArgument(1))));
    }

    [Theory]
    [InlineData("water", "Agua agotada")]
    [InlineData("firewood", "Leña agotada")]
    public void Ca31_APhraseWithAContentNameHasNoArticle(string id, string expected)
    {
        var catalogue = Spanish([.. Resources(), (Exhausted.Value, Depleted)]);

        Assert.Equal(expected, catalogue.Format(Exhausted, Resource(id)));
    }

    [Fact]
    public void Ca31_TheArticleKeyIsNeverInsertedByTheComposer()
    {
        var catalogue = Spanish(
            [.. Resources(), ("resources.water.name.article", "el"), (Stock.Value, "{resource}: {count, number}")]);

        var arguments = TextArguments.Of(("resource", new ContentArgument("resources", "water")), ("count", 1234));

        Assert.Equal("Agua: 1,234", catalogue.Format(Stock, arguments));
    }

    [Fact]
    public void Gender_AContentNameDeliversItsNameAndGender()
    {
        var catalogue = Spanish([.. Resources(), (Stock.Value, "{resource}|{resource_gender}")]);

        Assert.Equal("Leña|feminine", catalogue.Format(Stock, Resource("firewood")));
        Assert.Equal("Mijo|masculine", catalogue.Format(Stock, Resource("millet")));
    }

    [Fact]
    public void Gender_ALanguageWithoutGendersDeliversOther()
    {
        var catalogue = Spanish([.. Resources(), (Stock.Value, "{resource}|{resource_gender}")]);
        catalogue.SelectLanguage("en");

        Assert.Equal("Firewood|other", catalogue.Format(Stock, Resource("firewood")));
    }

    [Theory]
    [InlineData("masculine feminine", null)]
    [InlineData("masculine feminine", "neuter")]
    [InlineData("none", "none")]
    [InlineData("", "feminine")]
    public void Gender_WithoutAValidDeclaredGenderDeliversOther(string declared, string? gender)
    {
        var entries = new List<TextEntry> { Entry("resources.clay.name", "Arcilla"), Entry(Stock.Value, "{resource_gender}") };
        if (gender is not null)
        {
            entries.Add(Entry("resources.clay.name.gender", gender));
        }

        var catalogue = Catalogue([.. entries], declared.Split(' ', StringSplitOptions.RemoveEmptyEntries));

        Assert.Equal("other", catalogue.Format(Stock, Resource("clay")));
    }

    [Theory]
    [InlineData(null, "Caseta")]
    [InlineData(1, "Caseta")]
    [InlineData(3, "Casetas")]
    [InlineData(0, "Casetas")]
    public void PluralName_ReceivesTheCountOfThePhraseOrOne(int? count, string expected)
    {
        var catalogue = Spanish(
            ("resources.hut.name", "{count, plural, one {Caseta} other {Casetas}}"),
            (Stock.Value, "{resource}"));
        var content = new ContentArgument("resources", "hut");

        var arguments = count is { } given
            ? TextArguments.Of(("resource", content), ("count", given))
            : TextArguments.Of(("resource", content));

        Assert.Equal(expected, catalogue.Format(Stock, arguments));
    }

    [Fact]
    public void PluralName_ReceivesTheCountOfAGroup()
    {
        var catalogue = Spanish(
            ("resources.hut.name", "{count, plural, one {Caseta} other {Casetas}}"),
            (Stock.Value, "{resource}"));

        var arguments = TextArguments.Of(
            ("resource", new ContentArgument("resources", "hut")),
            ("settlers", new SettlerGroupArgument(4)));

        Assert.Equal("Casetas", catalogue.Format(Stock, arguments));
    }

    [Fact]
    public void Ca09_AModThatRenamesWithoutAGenderKeepsThePreviousOne()
    {
        var catalogue = Spanish([.. Resources(), ("resources.firewood.name", "Ramas"), (Exhausted.Value, Depleted)]);

        Assert.Equal("Ramas agotada", catalogue.Format(Exhausted, Resource("firewood")));
    }

    [Fact]
    public void Ca09_AModThatRedeclaresTheGenderWins()
    {
        var catalogue = Spanish(
            [.. Resources(), ("resources.firewood.name", "Ramaje"), ("resources.firewood.name.gender", "masculine"), (Exhausted.Value, Depleted)]);

        Assert.Equal("Ramaje agotado", catalogue.Format(Exhausted, Resource("firewood")));
    }

    [Fact]
    public void Values_ASettlerNameIsInsertedExactlyAsGiven()
    {
        var catalogue = Spanish((Death.Value, Died));

        Assert.Equal("O'Neil {x} ha muerto (ella)", catalogue.Format(Death, Settler("O'Neil {x}", SettlerSex.Female)));
    }

    [Fact]
    public void Values_AContentNameWithApostrophesIsNotReadAsAPattern()
    {
        var catalogue = Spanish(("resources.sap.name", "Savia d''A '{'x'}'"), (Stock.Value, "{resource}"));

        Assert.Equal("Savia d'A {x}", catalogue.Format(Stock, Resource("sap")));
    }

    [Fact]
    public void Types_DefaultSexIsUnknown()
    {
        Assert.Equal(SettlerSex.Unknown, default(SettlerSex));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData(null)]
    public void Types_AnEmptyIdTableOrNameIsRejected(string? empty)
    {
        Assert.ThrowsAny<ArgumentException>(() => new ContentArgument(empty!, "water"));
        Assert.ThrowsAny<ArgumentException>(() => new ContentArgument("resources", empty!));
        Assert.ThrowsAny<ArgumentException>(() => new SettlerArgument(empty!, SettlerSex.Female));
    }

    [Fact]
    public void Types_ANegativeCountOrAnUndefinedSexIsRejected()
    {
        Assert.ThrowsAny<ArgumentException>(() => new SettlerGroupArgument(-1));
        Assert.ThrowsAny<ArgumentException>(() => new SettlerArgument("Alex", (SettlerSex)3));
        Assert.Equal(0, new SettlerGroupArgument(0).Count);
    }

    [Fact]
    public void WrongType_ContentWhereASettlerIsExpected_ShowsTheMarkedKey()
    {
        var catalogue = Spanish([.. Resources(), (Death.Value, Died)]);

        var text = catalogue.Format(Death, TextArguments.Of(("settler", new ContentArgument("resources", "water"))));

        Assert.Equal("[[alerts.death.body]]", text);
        Assert.Single(catalogue.Diagnostics, d => d.Kind == TextDiagnosticKind.CompositionFailed);
    }

    [Fact]
    public void WrongType_ASettlerWhereContentIsExpected_ShowsTheMarkedKey()
    {
        var catalogue = Spanish((Exhausted.Value, Depleted));

        var text = catalogue.Format(Exhausted, TextArguments.Of(("resource", new SettlerArgument("Alex", SettlerSex.Male))));

        Assert.Equal("[[alerts.depleted.body]]", text);
    }

    [Fact]
    public void ContentWithoutANameAnywhere_ShowsTheMarkedNameKeyNeverTheBareId()
    {
        var catalogue = Spanish((Exhausted.Value, Depleted));

        var text = catalogue.Format(Exhausted, Resource("peat"));

        Assert.Equal("[[resources.peat.name]]: sin existencias", text);
        var diagnostic = Assert.Single(catalogue.Diagnostics);
        Assert.Equal(TextDiagnosticKind.MissingKey, diagnostic.Kind);
        Assert.Equal("resources.peat.name", diagnostic.Key);
    }

    [Fact]
    public void ContentWithANameThatCannotBeComposed_ShowsTheMarkedNameKey()
    {
        var catalogue = Spanish(("resources.peat.name", "{missing}"), (Stock.Value, "{resource}"));

        Assert.Equal("[[resources.peat.name]]", catalogue.Format(Stock, Resource("peat")));
        Assert.Single(catalogue.Diagnostics, d => d.Kind == TextDiagnosticKind.CompositionFailed);
    }

    private static TextArguments Settler(string name, SettlerSex sex) =>
        TextArguments.Of(("settler", new SettlerArgument(name, sex)));

    private static TextArguments Resource(string id) =>
        TextArguments.Of(("resource", new ContentArgument("resources", id)));

    private static (string Key, string Text)[] Resources() =>
    [
        ("resources.water.name", "Agua"),
        ("resources.water.name.gender", "feminine"),
        ("resources.firewood.name", "Leña"),
        ("resources.firewood.name.gender", "feminine"),
        ("resources.millet.name", "Mijo"),
        ("resources.millet.name.gender", "masculine"),
    ];

    private static TextCatalogue Spanish(params (string Key, string Text)[] spanish) =>
        Catalogue([.. spanish.Select(entry => Entry(entry.Key, entry.Text))], ["masculine", "feminine"]);

    // The catalogue starts with Spanish selected; English only holds what the tests compare against.
    private static TextCatalogue Catalogue(TextEntry[] spanish, string[] genders)
    {
        var catalogue = new TextCatalogue(
            new Dictionary<string, IReadOnlyList<TextEntry>>
            {
                ["en"] =
                [
                    Entry(Death.Value, "{settler} has died"),
                    Entry("resources.firewood.name", "Firewood"),
                    Entry(Stock.Value, "{resource}|{resource_gender}"),
                ],
                ["es"] = spanish,
            },
            [Meta("en", ["none"]), Meta("es", genders)]);
        catalogue.SelectLanguage("es");
        return catalogue;
    }

    private static TextEntry Entry(string key, string text) => new(key, text, "base", "x.po", 1);

    private static LanguageMetadata Meta(string code, string[] genders) =>
        new(code, code, null, '.', ',', genders, ["one", "other"]);
}
