using System;
using System.Collections.Generic;

namespace TheGrass.Presentation.Text;

/// <summary>An amount with an SI unit, and the decimals the screen shows.</summary>
public sealed record Quantity
{
    public Quantity(decimal value, string unitSymbol, int decimals) => throw new NotImplementedException();

    public decimal Value => throw new NotImplementedException();

    public string UnitSymbol => throw new NotImplementedException();

    public int Decimals => throw new NotImplementedException();
}

/// <summary>Writes amounts in the active language: metric only, SI symbols never translated (ADR-0027 D4).</summary>
public sealed class QuantityFormatter
{
    public QuantityFormatter(
        ITextCatalogue catalogue,
        IReadOnlyList<LanguageMetadata> languages,
        IReadOnlySet<string> unitSymbols) => throw new NotImplementedException();

    public string Format(Quantity quantity) => throw new NotImplementedException();

    public string FormatCounted(TextKey unitName, decimal value, int decimals) => throw new NotImplementedException();
}
