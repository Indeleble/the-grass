using System;
using System.Collections.Generic;
using TheGrass.Presentation.Text;

namespace TheGrass.Presentation.Tools;

/// <summary>The phrase of one line of the cost: its text key and what goes into it.</summary>
public readonly record struct CostPhrase(TextKey Key, TextArguments Arguments);

/// <summary>Turns the cost lines of a plan into the phrases the panel shows (tools rule 5).</summary>
public sealed class CostTexts
{
    // Universal unit conversions of the base units of a cost (work in milliseconds, matter in cubic centimetres).
    private const decimal MillisecondsPerHour = 3_600_000m;
    private const decimal CubicCentimetresPerCubicMetre = 1_000_000m;
    private const int ShownDecimals = 1;

    private static readonly TextKey OtherCostKey = new("tools.summary.cost.other");

    // The costs with a text of their own: the id, its text and how many base units make the unit shown.
    private static readonly Dictionary<string, (TextKey Text, decimal UnitSize)> KnownCosts = new(StringComparer.Ordinal)
    {
        ["road_work"] = (new("tools.summary.cost.road_work"), MillisecondsPerHour),
        ["road_wood"] = (new("tools.summary.cost.road_wood"), CubicCentimetresPerCubicMetre),
    };

    private readonly ITextCatalogue _catalogue;

    public CostTexts(ITextCatalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        _catalogue = catalogue;
    }

    public string TextOf(CostLine cost)
    {
        var phrase = Of(cost);
        return _catalogue.Format(phrase.Key, phrase.Arguments);
    }

    public static CostPhrase Of(CostLine cost)
    {
        if (!KnownCosts.TryGetValue(cost.ItemId, out var known))
        {
            return new(OtherCostKey, TextArguments.Of(("item", cost.ItemId), ("amount", cost.Amount)));
        }

        return new(known.Text, TextArguments.Of(("amount", Shown(cost.Amount, known.UnitSize))));
    }

    private static decimal Shown(long amount, decimal unitSize) => Math.Round(amount / unitSize, ShownDecimals);
}
