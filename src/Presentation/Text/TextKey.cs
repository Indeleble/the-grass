using System;

namespace TheGrass.Presentation.Text;

/// <summary>
/// The key of a text: ASCII segments (lowercase letters, digits, '_') separated by dots (ADR-0027 D2).
/// <c>default</c> is the empty key; asking for it never throws.
/// </summary>
public readonly record struct TextKey
{
    private readonly string? _value;

    public TextKey(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (!HasValidShape(value))
        {
            throw new ArgumentException($"'{value}' is not a valid text key: use lowercase ASCII segments separated by dots.", nameof(value));
        }

        _value = value;
    }

    public string Value => _value ?? string.Empty;

    public static bool TryCreate(string value, out TextKey key)
    {
        var valid = HasValidShape(value);
        key = valid ? new TextKey(value) : default;
        return valid;
    }

    private static bool HasValidShape(string value)
    {
        var segmentLength = 0;
        foreach (var character in value)
        {
            if (character == '.')
            {
                if (segmentLength == 0)
                {
                    return false;
                }

                segmentLength = 0;
            }
            else if (character is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '_')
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
}
