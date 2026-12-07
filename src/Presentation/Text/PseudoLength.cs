namespace TheGrass.Presentation.Text;

/// <summary>The length a text takes in the test pseudo-language, in text elements.</summary>
public static class PseudoLength
{
    // Universal constant: the margin is a percentage.
    private const long Percent = 100;

    // Integer ceiling: with floating point, 10 characters at 40 % would give 15 instead of 14.
    public static int Of(int length, int textGrowthMarginPct) =>
        checked((int)(((length * (Percent + textGrowthMarginPct)) + Percent - 1) / Percent));
}
