using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Tests.Text;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story 088e2: the key and arguments of each line of the cost, and how it reads (tools rule 5).</summary>
public class CostTextsTests
{
    [Theory]
    [InlineData("road_work", "tools.summary.cost.road_work", 5_400_000, "1.5")]
    [InlineData("road_wood", "tools.summary.cost.road_wood", 2_300_000, "2.3")]
    [InlineData("terraforming_work", "tools.summary.cost.terraforming_work", 9_000_000, "2.5")]
    [InlineData("terraforming_fill", "tools.summary.cost.terraforming_fill", 4_000_000, "4")]
    [InlineData("terraforming_stone", "tools.summary.cost.terraforming_stone", 1_240_000, "1.2")]
    public void ACostWithItsOwnText_GivesItsKeyAndTheAmountInTheUnitShown(
        string item, string key, long amount, string shown)
    {
        var said = Said(new CostLine(item, amount));

        Assert.Equal(key, said.Key);
        Assert.Equal(Number(shown), said.Values["amount"]);
    }

    [Theory]
    [InlineData("terraforming_cut:silt", "tools.summary.cost.terraforming_cut", "substrate", "substrates", "silt")]
    [InlineData("terraforming_wall:stone", "tools.summary.cost.terraforming_wall", "resource", "resources", "stone")]
    public void ACostOfAMaterial_NamesItWithItsContentName(
        string item, string key, string argument, string table, string id)
    {
        var said = Said(new CostLine(item, 3_000_000));

        Assert.Equal(key, said.Key);
        Assert.Equal(new ContentArgument(table, id), said.Values[argument]);
        Assert.Equal(3m, said.Values["amount"]);
    }

    [Theory]
    [InlineData("terraforming_cut:basalt_mod", "substrate", "basalt_mod")]
    [InlineData("terraforming_cut:my-mod:loess", "substrate", "my-mod:loess")]
    [InlineData("terraforming_wall:adobe", "resource", "adobe")]
    public void AMaterialWithNoName_IsSaidWithItsId(string item, string argument, string id)
    {
        var said = Said(new CostLine(item, 3_000_000));

        Assert.Equal(id, said.Values[argument]);
        Assert.Equal(3m, said.Values["amount"]);
    }

    [Theory]
    [InlineData("glass")]
    [InlineData("terraforming_cut:")]
    public void AnUnknownCost_IsSaidWithItsIdAndItsAmountAsItComes(string item)
    {
        var said = Said(new CostLine(item, 7));

        Assert.Equal("tools.summary.cost.other", said.Key);
        Assert.Equal(item, said.Values["item"]);
        Assert.Equal(7L, said.Values["amount"]);
    }

    [Theory]
    [InlineData("en", "terraforming_cut:silt", "Silt", "2.5\u00A0m³")]
    [InlineData("es", "terraforming_cut:silt", "Limo", "2.5\u00A0m³")]
    [InlineData("es", "terraforming_cut:gravel", "Grava", "2.5\u00A0m³")]
    [InlineData("es", "terraforming_cut:sand", "Arena", "2.5\u00A0m³")]
    [InlineData("es", "terraforming_cut:clay", "Arcilla", "2.5\u00A0m³")]
    [InlineData("en", "terraforming_wall:wood", "Wood", "2.5\u00A0m³")]
    [InlineData("es", "terraforming_wall:wood", "Madera", "2.5\u00A0m³")]
    [InlineData("es", "terraforming_wall:stone", "Piedra", "2.5\u00A0m³")]
    [InlineData("es", "terraforming_stone", "Piedra", "2.5\u00A0m³")]
    [InlineData("es", "terraforming_fill", "relleno", "2.5\u00A0m³")]
    public void WithTheTextsOfTheGame_ItReadsWithoutInternalIds(string language, string item, string name, string amount)
    {
        var costs = new CostTexts(BaseCatalogue(language));

        var text = costs.TextOf(new CostLine(item, 2_500_000));

        Assert.Contains(name, text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(amount, text, StringComparison.Ordinal);
        Assert.DoesNotContain("terraforming", text, StringComparison.Ordinal);
        Assert.DoesNotContain("[[", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("en", "Work: 2\u00A0h")]
    [InlineData("es", "Trabajo: 2\u00A0h")]
    public void WithTheTextsOfTheGame_TheWorkOfATrenchReadsInHours(string language, string expected)
    {
        var costs = new CostTexts(BaseCatalogue(language));

        Assert.Equal(expected, costs.TextOf(new CostLine("terraforming_work", 7_200_000)));
    }

    private static decimal Number(string text) =>
        decimal.Parse(text, System.Globalization.CultureInfo.InvariantCulture);

    private static (string Key, IReadOnlyDictionary<string, object?> Values) Said(CostLine cost)
    {
        var catalogue = new RecordingCatalogue(
            "substrates.silt.name", "resources.stone.name", "resources.wood.name");
        new CostTexts(catalogue).TextOf(cost);
        return catalogue.Last;
    }

    private static TextCatalogue BaseCatalogue(string language)
    {
        var catalogue = new TextCatalogue(
            LocaleData.Base().Translated,
            [
                new LanguageMetadata("en", "en", null, '.', ',', ["none"], ["one", "other"]),
                new LanguageMetadata("es", "es", "en", '.', ',', ["masculine", "feminine"], ["one", "other"]),
            ]);
        catalogue.SelectLanguage(language);
        return catalogue;
    }

    // Keeps what was asked to be composed; it only has a text for the names it was given.
    private sealed class RecordingCatalogue(params string[] names) : ITextCatalogue
    {
        public event Action? LanguageChanged
        {
            add { }
            remove { }
        }

        public string Language => "en";

        public (string Key, IReadOnlyDictionary<string, object?> Values) Last { get; private set; }

        public void SelectLanguage(string language) => throw new NotSupportedException();

        public string Text(TextKey key) => Format(key, default);

        public string Format(TextKey key, TextArguments arguments)
        {
            Last = (key.Value, arguments.Values);
            return key.Value;
        }

        public IReadOnlyDictionary<TextKey, string> StaticTexts(string language) =>
            names.ToDictionary(name => new TextKey(name), name => name);
    }
}
