using System;
using System.Collections.Generic;
using TheGrass.Presentation.Text;

namespace TheGrass.Game.Text;

/// <summary>The testing option that shows every text longer than English (CA-20). No engine types: tests compile it.</summary>
public static class PseudoLanguageSwitch
{
    public static bool IsRequested(IEnumerable<string> arguments) => throw new NotImplementedException();

    public static int ReadMargin(string gameDataFolder) => throw new NotImplementedException();

    /// <returns>A catalogue of its own, so that the pseudo-language never reaches the selector.</returns>
    public static TextCatalogue Create(TextStartup startup, int textGrowthMarginPct) => throw new NotImplementedException();
}
