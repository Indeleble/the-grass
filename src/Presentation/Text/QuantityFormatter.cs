using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace TheGrass.Presentation.Text;

/// <summary>An amount with an SI unit, and the decimals the screen shows.</summary>
public sealed record Quantity
{
    // The most decimals a System.Decimal can be rounded to.
    internal const int MaxDecimals = 28;

    public Quantity(decimal value, string unitSymbol, int decimals)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(unitSymbol);
        ArgumentOutOfRangeException.ThrowIfNegative(decimals);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(decimals, MaxDecimals);
        Value = value;
        UnitSymbol = unitSymbol;
        Decimals = decimals;
    }

    public decimal Value { get; }

    public string UnitSymbol { get; }

    public int Decimals { get; }
}

/// <summary>Writes amounts in the active language: metric only, SI symbols never translated (ADR-0027 D4).</summary>
public sealed class QuantityFormatter
{
    private const char NonBreakingSpace = ' ';

    private readonly ITextCatalogue _catalogue;
    private readonly Dictionary<string, CultureInfo> _cultures;
    private readonly IReadOnlySet<string> _unitSymbols;

    public QuantityFormatter(
        ITextCatalogue catalogue,
        IReadOnlyList<LanguageMetadata> languages,
        IReadOnlySet<string> unitSymbols)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        ArgumentNullException.ThrowIfNull(languages);
        ArgumentNullException.ThrowIfNull(unitSymbols);
        _catalogue = catalogue;
        _cultures = languages.ToDictionary(
            language => language.Code,
            language => TextCulture.Create(language.Code, language.DecimalSeparator, language.GroupSeparator),
            StringComparer.Ordinal);
        _unitSymbols = unitSymbols;
    }

    public string Format(Quantity quantity)
    {
        ArgumentNullException.ThrowIfNull(quantity);
        if (!_unitSymbols.Contains(quantity.UnitSymbol))
        {
            throw new ArgumentException($"'{quantity.UnitSymbol}' is not an admitted unit symbol.", nameof(quantity));
        }

        var number = Round(quantity.Value, quantity.Decimals).ToString(
            "N" + quantity.Decimals.ToString(CultureInfo.InvariantCulture),
            _cultures[_catalogue.Language]);
        return $"{number}{NonBreakingSpace}{quantity.UnitSymbol}";
    }

    /// <summary>A unit that is not SI ("pieces", "days"): its name is a plural phrase that receives <c>count</c>.</summary>
    public string FormatCounted(TextKey unitName, decimal value, int decimals)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(decimals);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(decimals, Quantity.MaxDecimals);

        // Rounded before the plural category is chosen, so the form agrees with the number shown.
        return _catalogue.Format(unitName, TextArguments.Of(("count", Round(value, decimals))));
    }

    private static decimal Round(decimal value, int decimals) => Math.Round(value, decimals, MidpointRounding.AwayFromZero);
}
