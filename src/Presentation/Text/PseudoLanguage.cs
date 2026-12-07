using System;
using System.Globalization;
using System.Text;

namespace TheGrass.Presentation.Text;

/// <summary>
/// Generates the test pseudo-language from validated English patterns: bracketed, accented and longer literal
/// text, with every argument, brace and branch key as written. It is not a language the player can choose.
/// </summary>
public sealed class PseudoLanguage
{
    // The valid range of text_growth_margin_pct (specification, "Formulas"); the value itself comes from data.
    private const int MaxMarginPct = 200;

    private const char Open = '[';
    private const char Close = ']';

    private readonly int _marginPct;

    public PseudoLanguage(int textGrowthMarginPct)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(textGrowthMarginPct);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(textGrowthMarginPct, MaxMarginPct);
        _marginPct = textGrowthMarginPct;
    }

    public string Translate(string pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        if (pattern.Length == 0 || _marginPct == 0)
        {
            return pattern;
        }

        var writer = new Writer(pattern, _marginPct);
        writer.Copy(Open);
        writer.WriteMessage(bracketLength: 2);
        writer.Copy(Close);
        return writer.ToString();
    }

    /// <summary>One pass over a pattern; a message is the whole pattern or the text of one branch.</summary>
    private sealed class Writer(string pattern, int marginPct)
    {
        // Technical values: letters every Latin font has, and a filler with spaces so that it can wrap.
        private const string Plain = "aceinosuyzACEINOSUYZ";
        private const string Accented = "áçéíñóšúýžÁÇÉÍÑÓŠÚÝŽ";
        private const string Filler = " áéíóú";

        private readonly StringBuilder _output = new();
        private int _position;

        public void Copy(char character) => _output.Append(character);

        public override string ToString() => _output.ToString();

        // Each message grows by its own literal text, since only one branch of a plural or select is shown.
        public void WriteMessage(int bracketLength)
        {
            var visible = new StringBuilder();
            var quoted = false;
            while (_position < pattern.Length && (quoted || pattern[_position] != '}'))
            {
                if (pattern[_position] == '\'')
                {
                    quoted = WriteApostrophe(visible, quoted);
                }
                else if (!quoted && pattern[_position] == '{')
                {
                    CopyArgument();
                }
                else
                {
                    WriteLiteral(visible);
                }
            }

            Pad(new StringInfo(visible.ToString()).LengthInTextElements, bracketLength);
        }

        private void WriteLiteral(StringBuilder visible)
        {
            var character = pattern[_position++];
            var index = Plain.IndexOf(character, StringComparison.Ordinal);
            Copy(index < 0 ? character : Accented[index]);
            visible.Append(character);
        }

        // ICU quoting: '' is one apostrophe, and an apostrophe before { } # opens a quoted literal.
        private bool WriteApostrophe(StringBuilder visible, bool quoted)
        {
            var next = _position + 1 < pattern.Length ? pattern[_position + 1] : '\0';
            var isDoubled = next == '\'';
            var isQuoteMark = !isDoubled && (quoted || next is '{' or '}' or '#');
            if (!isQuoteMark)
            {
                visible.Append('\'');
            }

            Copy(pattern[_position++]);
            if (isDoubled)
            {
                Copy(pattern[_position++]);
            }

            return isQuoteMark ? !quoted : quoted;
        }

        // Names, formats and branch keys are copied; only the text inside each branch is translated.
        private void CopyArgument()
        {
            Copy(pattern[_position++]);
            while (_position < pattern.Length)
            {
                var character = pattern[_position++];
                Copy(character);
                if (character == '}')
                {
                    return;
                }

                if (character == '{')
                {
                    WriteMessage(bracketLength: 0);
                    Copy(pattern[_position++]);
                }
            }
        }

        private void Pad(int length, int bracketLength)
        {
            var padding = PseudoLength.Of(length, marginPct) - length - bracketLength;
            for (var i = 0; i < padding; i++)
            {
                Copy(Filler[i % Filler.Length]);
            }
        }
    }
}
