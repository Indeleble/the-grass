namespace TheGrass.Content.Locale;

/// <summary>The shape of a key (ADR-0027 D2): dotted segments of ASCII lowercase letters, digits and '_'.</summary>
internal static class PoKeyShape
{
    private const char Separator = '.';

    public static bool IsValid(string key)
    {
        var segmentLength = 0;
        foreach (var character in key)
        {
            if (character == Separator)
            {
                if (segmentLength == 0)
                {
                    return false;
                }

                segmentLength = 0;
            }
            else if (IsSegmentCharacter(character))
            {
                segmentLength++;
            }
            else
            {
                return false;
            }
        }

        return segmentLength > 0;
    }

    private static bool IsSegmentCharacter(char character) =>
        character is >= 'a' and <= 'z' or >= '0' and <= '9' or '_';
}
