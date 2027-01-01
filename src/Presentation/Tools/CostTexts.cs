using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Text;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terraforming;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// Turns the cost lines of a plan into the phrases the panel shows (tools rule 5). The substrates of a cut and the
/// material of a wall go by their content name; one without a name, such as one of a mod, goes by its id.
/// </summary>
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
        [RoadPlanCosts.Work] = (new("tools.summary.cost.road_work"), MillisecondsPerHour),
        [FootbridgePlan.WoodCost] = (new("tools.summary.cost.road_wood"), CubicCentimetresPerCubicMetre),
        [TerraformingPlanEvaluator.WorkCost] = (new("tools.summary.cost.terraforming_work"), MillisecondsPerHour),
        [TerraformingPlanEvaluator.FillCost] = (new("tools.summary.cost.terraforming_fill"), CubicCentimetresPerCubicMetre),
        [TerraformingPlanEvaluator.StoneCost] =
            (new("tools.summary.cost.terraforming_stone"), CubicCentimetresPerCubicMetre),
    };

    // The costs of one material each, whose id is this prefix followed by that of the material. All in volume.
    private static readonly (string Prefix, TextKey Text, string Argument, string Table)[] MaterialCosts =
    [
        (TerraformingPlanEvaluator.CutCostPrefix, new("tools.summary.cost.terraforming_cut"), "substrate", "substrates"),
        (TerraformingPlanEvaluator.WallCostPrefix, new("tools.summary.cost.terraforming_wall"), "resource", "resources"),
    ];

    private readonly ITextCatalogue _catalogue;

    // The phrase of one line of the cost: its text key and what goes into it.
    private readonly record struct CostPhrase(TextKey Key, TextArguments Arguments);

    // The texts with no holes of the language they were asked in, to know which materials have a name.
    private (string Language, HashSet<string> Keys)? _names;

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

    private CostPhrase Of(CostLine cost)
    {
        if (KnownCosts.TryGetValue(cost.ItemId, out var known))
        {
            return new(known.Text, TextArguments.Of(("amount", Shown(cost.Amount, known.UnitSize))));
        }

        foreach (var (prefix, text, argument, table) in MaterialCosts)
        {
            if (cost.ItemId.StartsWith(prefix, StringComparison.Ordinal) && cost.ItemId.Length > prefix.Length)
            {
                var material = MaterialOf(table, cost.ItemId[prefix.Length..]);
                var amount = Shown(cost.Amount, CubicCentimetresPerCubicMetre);
                return new(text, TextArguments.Of((argument, material), ("amount", amount)));
            }
        }

        return new(OtherCostKey, TextArguments.Of(("item", cost.ItemId), ("amount", cost.Amount)));
    }

    // The content reference of a material with a name, or else its bare id.
    private object MaterialOf(string table, string id)
    {
        var content = new ContentArgument(table, id);
        return Names().Contains(content.NameKey) ? content : id;
    }

    private HashSet<string> Names()
    {
        if (_names is not { } names || names.Language != _catalogue.Language)
        {
            var texts = _catalogue.StaticTexts(_catalogue.Language);
            names = (_catalogue.Language, texts.Keys.Select(key => key.Value).ToHashSet(StringComparer.Ordinal));
            _names = names;
        }

        return names.Keys;
    }

    private static decimal Shown(long amount, decimal unitSize) => Math.Round(amount / unitSize, ShownDecimals);
}
