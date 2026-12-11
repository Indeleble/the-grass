using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Content;
using TheGrass.Presentation.Text;

namespace TheGrass.Game.Text;

/// <summary>The testing option that shows every text longer than English (CA-20). No engine types: tests compile it.</summary>
public static class PseudoLanguageSwitch
{
    private const string Argument = "--pseudo-language";
    private const string MetadataPrefix = "language.";
    private const string GenderSuffix = ".gender";

    // The loader refuses files nobody claims, so only the folder of the text parameters is loaded
    // while 'Game' has no loading of the whole content of the base game.
    private const string TextFile = "text.jsonc";
    private const string GrowthMargin = "text_growth_margin_pct";

    public static bool IsRequested(IEnumerable<string> arguments) => arguments.Contains(Argument, StringComparer.Ordinal);

    public static int ReadMargin(string gameDataFolder)
    {
        // Taken while the loader types it: reading its table would name a Simulation type, which 'Game' may not.
        var margin = 0;
        var binding = ParameterBinding.Of(
            TextBinding.Name,
            TextFile,
            new SchemaMigrations(1),
            (root, _) =>
            {
                margin = (int)root.Value[GrowthMargin]!.GetValue<decimal>();
                return new TextParameters(margin);
            });
        var folder = Path.Combine(gameDataFolder, "game", "text");
        new ContentLoader(folder, [], [], parameters: [binding]).Load();
        return margin;
    }

    /// <returns>A catalogue of its own, so that the pseudo-language never reaches the selector.</returns>
    public static TextCatalogue Create(TextStartup startup, int textGrowthMarginPct)
    {
        ArgumentNullException.ThrowIfNull(startup);

        var pseudo = new PseudoLanguage(textGrowthMarginPct);
        var english = startup.Entries[LanguageChain.English]
            .Select(entry => IsShown(entry.Key) ? entry with { Text = pseudo.Translate(entry.Text) } : entry)
            .ToArray();
        return new TextCatalogue(
            new Dictionary<string, IReadOnlyList<TextEntry>> { [LanguageChain.English] = english },
            [.. startup.Metadata.Where(language => language.Code == LanguageChain.English).Select(language => language with { Fallback = null })]);
    }

    // Metadata and genders are values the catalogue reads, not texts anybody sees.
    private static bool IsShown(string key) =>
        !key.StartsWith(MetadataPrefix, StringComparison.Ordinal) && !key.EndsWith(GenderSuffix, StringComparison.Ordinal);
}
