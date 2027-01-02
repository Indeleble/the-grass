using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace TheGrass.Presentation.Tests.Architecture;

/// <summary>What a C# file breaks, and what it was allowed to break for debugging.</summary>
internal sealed record SourceScan(IReadOnlyList<LiteralFinding> Findings, IReadOnlyList<LiteralFinding> DebugExceptions);

/// <summary>
/// Reads a '.cs' as text and reports literal texts and unknown keys (ADR-0027 «Tests» 4). It does not parse C#:
/// a constant only counts when it is declared in the same file.
/// </summary>
internal static partial class SourceLiteralScanner
{
    private const string DebugFolder = "Debug";

    // A creation of a key, up to its opening parenthesis; a bare 'new(' counts only where the type is evident.
    private const string KeyCreation =
        @"(?:\bnew\s+TextKey|\bTextKey\.TryCreate|\bTextKey\??\s+\w+\s*=>?\s*new|\.(?:Text|Format|FormatCounted)\(\s*new)\s*\(";

    public static SourceScan Scan(string file, string content, IReadOnlySet<string> englishKeys)
    {
        var source = MaskedSource.Read(content);
        var findings = TextAssignments(file, source)
            .Concat(TextMethodCalls(file, source))
            .Concat(Alerts(file, source))
            .Concat(UnknownKeys(file, source, englishKeys))
            .OrderBy(finding => finding.Line)
            .ToList();
        var inDebugFolder = file.Split('/').SkipLast(1).Contains(DebugFolder);
        var excused = findings.ToLookup(finding => inDebugFolder && source.IsMarkedForDebug(finding.Line));
        return new SourceScan([.. excused[false]], [.. excused[true]]);
    }

    private static IEnumerable<LiteralFinding> TextAssignments(string file, MaskedSource source)
    {
        foreach (Match match in TextAssignment().Matches(source.Code))
        {
            var expression = source.ExpressionAt(match.Index + match.Length);
            if (HasHandWrittenText(source, expression))
            {
                var shown = $"{match.Value} {source.Restore(expression)}";
                yield return new LiteralFinding(file, source.LineAt(match.Index), shown, "literal given to a text property");
            }
        }
    }

    private static IEnumerable<LiteralFinding> TextMethodCalls(string file, MaskedSource source)
    {
        foreach (Match match in TextMethod().Matches(source.Code))
        {
            var arguments = source.ArgumentsAt(match.Index + match.Length);
            if (arguments.Any(argument => HasHandWrittenText(source, argument)))
            {
                var shown = $"{match.Value}{source.Restore(string.Join(", ", arguments))}";
                yield return new LiteralFinding(file, source.LineAt(match.Index), shown, "literal given to a text method");
            }
        }
    }

    // An alert is a window for the player, so each of its texts comes straight from the catalogue. A variable is not
    // followed: what it holds cannot be told from the text of the file.
    private static IEnumerable<LiteralFinding> Alerts(string file, MaskedSource source)
    {
        foreach (Match match in Alert().Matches(source.Code))
        {
            var arguments = source.ArgumentsAt(match.Index + match.Length);
            if (!arguments.All(argument => CatalogueText().IsMatch(argument)))
            {
                var shown = source.Restore(string.Join(", ", arguments));
                yield return new LiteralFinding(file, source.LineAt(match.Index), shown, "alert not from the catalogue");
            }
        }
    }

    // The literal of a key creation is left to the key rule; an empty text shows nothing.
    private static bool HasHandWrittenText(MaskedSource source, string expression) =>
        NameOf().IsMatch(expression)
        || Placeholder().Matches(expression).Any(literal =>
            !source.IsEmpty(literal) && !EndsInKeyCreation().IsMatch(expression[..literal.Index]));

    private static IEnumerable<LiteralFinding> UnknownKeys(string file, MaskedSource source, IReadOnlySet<string> englishKeys)
    {
        var constants = StringConstant().Matches(source.Code)
            .ToLookup(match => match.Groups["name"].Value, match => source.Restore(match.Groups["value"].Value));
        var starts = AnyKeyCreation().Matches(source.Code)
            .Select(match => match.Index + match.Length)
            .Concat(TargetTypedKeyCreations(source, constants));
        foreach (var start in starts)
        {
            var argument = source.ExpressionAt(start);
            var written = source.Restore(argument);
            var values = constants.Contains(argument) ? constants[argument] : [written];
            if (!values.All(value => IsEnglishKey(value, englishKeys)))
            {
                yield return new LiteralFinding(file, source.LineAt(start), written, "not a known English text key");
            }
        }
    }

    // Keys have no quotes or escapes, so anything but '"key"' is rejected, interpolations and concatenations included.
    private static bool IsEnglishKey(string written, IReadOnlySet<string> englishKeys) =>
        written is ['"', .., '"'] && englishKeys.Contains(written[1..^1]);

    [GeneratedRegex(@"\b(?:Text|TooltipText|PlaceholderText|Title)\s*(?:\+|\?\?)?=(?![=>])")]
    private static partial Regex TextAssignment();

    // The methods of Godot controls that take a text the player reads.
    [GeneratedRegex(
        @"\b(?:Add(?:Icon)?(?:Radio)?(?:Check)?Item|AddMultistateItem|AddSubmenu(?:Node)?Item|AddSeparator|AddTab"
        + @"|Add(?:Cancel)?Button|AddText|AppendText|SetText|SetTooltipText|SetSuffix|SetItemText|SetItemTooltip"
        + @"|SetTabTitle|SetTabTooltip|SetColumnTitle(?:TooltipText)?)\s*\(")]
    private static partial Regex TextMethod();

    [GeneratedRegex(@"\bOS\.Alert\s*\(")]
    private static partial Regex Alert();

    // The call takes the whole argument: the parenthesis that closes it is the last character, so nothing is joined on.
    [GeneratedRegex(
        @"^[\w.!?]*[Cc]atalogue[!?]?\.(?:Text|Format|FormatCounted)\s*"
        + @"\((?>[^()]+|(?<open>\()|(?<-open>\)))*(?(open)(?!))\)$")]
    private static partial Regex CatalogueText();

    [GeneratedRegex(KeyCreation)]
    private static partial Regex AnyKeyCreation();

    [GeneratedRegex(KeyCreation + @"\s*$")]
    private static partial Regex EndsInKeyCreation();

    [GeneratedRegex(@"\bnameof\s*\(")]
    private static partial Regex NameOf();

    [GeneratedRegex(@"\bconst\s+string\s+(?<name>\w+)\s*=\s*(?<value>\$?""\d+"")\s*;")]
    private static partial Regex StringConstant();

    [GeneratedRegex(@"\$?""(?<index>\d+)""")]
    private static partial Regex Placeholder();

    /// <summary>
    /// The code without comments and with every string literal replaced by its number ('"0"', or '$"0"' when
    /// interpolated), so that nothing written inside a string or a comment is taken for code. Lines are kept.
    /// </summary>
    private sealed class MaskedSource
    {
        private const string DebugMark = "// text-literal-ok: debug";

        private readonly StringBuilder _code = new();
        private readonly List<string> _literals = [];
        private readonly HashSet<int> _markedLines = [];
        private int _line = 1;

        public string Code { get; private set; } = string.Empty;

        public bool IsMarkedForDebug(int line) => _markedLines.Contains(line);

        public static MaskedSource Read(string content)
        {
            var source = new MaskedSource();
            for (var index = 0; index < content.Length;)
            {
                index = source.Take(content, index);
            }

            source.Code = source._code.ToString();
            return source;
        }

        public int LineAt(int index) => Code.AsSpan(0, index).Count('\n') + 1;

        /// <summary>From 'start' to the end of the expression: a ';', a ',' or an unopened bracket.</summary>
        public string ExpressionAt(int start)
        {
            var depth = 0;
            var end = start;
            for (; end < Code.Length; end++)
            {
                var character = Code[end];
                if (depth == 0 && character is ';' or ',' or ')' or ']' or '}')
                {
                    break;
                }

                depth += character is '(' or '[' or '{' ? 1 : character is ')' or ']' or '}' ? -1 : 0;
            }

            return Code[start..end].Trim();
        }

        /// <summary>The arguments of the call whose opening parenthesis ends just before 'start'.</summary>
        public List<string> ArgumentsAt(int start)
        {
            var arguments = new List<string>();
            while (true)
            {
                var argument = ExpressionAt(start);
                arguments.Add(argument);
                start = Code.IndexOf(argument, start, StringComparison.Ordinal) + argument.Length;
                var next = Code.AsSpan(start).IndexOfAnyExcept(" \t\r\n");
                if (next < 0 || Code[start + next] != ',')
                {
                    return arguments;
                }

                start += next + 1;
            }
        }

        public string Restore(string masked) => Placeholder().Replace(masked, Literal);

        public bool IsEmpty(Match placeholder) => Literal(placeholder).TrimStart('$', '@') == "\"\"";

        private string Literal(Match placeholder) =>
            _literals[int.Parse(placeholder.Groups["index"].Value, CultureInfo.InvariantCulture)];

        // Consumes the comment, literal or single character at 'index' and returns where the next one starts.
        private int Take(string content, int index)
        {
            var rest = content.AsSpan(index);
            if (rest.StartsWith("//"))
            {
                return TakeLineComment(content, index);
            }

            if (rest.StartsWith("/*"))
            {
                var close = content.IndexOf("*/", index + 2, StringComparison.Ordinal);
                return Skip(content, index, close < 0 ? content.Length : close + 2);
            }

            if (StringStart(content, index))
            {
                return TakeString(content, index);
            }

            if (content[index] == '\'')
            {
                // A char literal may hold a quote that would otherwise open a string.
                _code.Append("' '");
                return EndOfQuoted(content, index + 1, '\'');
            }

            _line += content[index] == '\n' ? 1 : 0;
            _code.Append(content[index]);
            return index + 1;
        }

        private int TakeLineComment(string content, int index)
        {
            var newline = content.IndexOf('\n', index);
            var end = newline < 0 ? content.Length : newline;
            if (content.AsSpan(index, end - index).TrimEnd().SequenceEqual(DebugMark))
            {
                _markedLines.Add(_line);
            }

            return end;
        }

        private int TakeString(string content, int index)
        {
            var end = EndOfString(content, index);
            var literal = content[index..end];
            var interpolated = literal.AsSpan(0, literal.IndexOf('"', StringComparison.Ordinal)).Contains('$');
            _code.Append(CultureInfo.InvariantCulture, $"{(interpolated ? "$" : string.Empty)}\"{_literals.Count}\"");
            _literals.Add(literal);
            return Skip(content, index, end);
        }

        private int Skip(string content, int start, int end)
        {
            var newlines = content.AsSpan(start, end - start).Count('\n');
            _code.Append('\n', newlines);
            _line += newlines;
            return end;
        }

        private static bool StringStart(string content, int index)
        {
            while (index < content.Length && content[index] is '$' or '@')
            {
                index++;
            }

            return index < content.Length && content[index] == '"';
        }

        private static int EndOfString(string content, int start)
        {
            var open = content.IndexOf('"', start);
            var prefix = content[start..open];
            var quotes = content.AsSpan(open).IndexOfAnyExcept('"');
            quotes = quotes < 0 ? content.Length - open : quotes;
            if (quotes >= 3 && !prefix.Contains('@', StringComparison.Ordinal))
            {
                var close = content.IndexOf(new string('"', quotes), open + quotes, StringComparison.Ordinal);
                return close < 0 ? content.Length : close + quotes;
            }

            if (prefix.Contains('$', StringComparison.Ordinal))
            {
                return EndOfInterpolated(content, open + 1, prefix.Contains('@', StringComparison.Ordinal));
            }

            return prefix.Contains('@', StringComparison.Ordinal)
                ? EndOfVerbatim(content, open + 1)
                : EndOfQuoted(content, open + 1, '"');
        }

        // Never past the end of the line: a directive ('#region Player's') may hold an unpaired quote.
        private static int EndOfQuoted(string content, int index, char quote)
        {
            while (index < content.Length && content[index] != quote && content[index] != '\n')
            {
                index += content[index] == '\\' ? 2 : 1;
            }

            var closed = index < content.Length && content[index] == quote;
            return Math.Min(closed ? index + 1 : index, content.Length);
        }

        private static int EndOfVerbatim(string content, int index)
        {
            while (index < content.Length)
            {
                if (content[index] != '"')
                {
                    index++;
                }
                else if (content.AsSpan(index).StartsWith("\"\""))
                {
                    index += 2;
                }
                else
                {
                    return index + 1;
                }
            }

            return content.Length;
        }

        // Inside a hole a quote opens another string, not the end of this one.
        private static int EndOfInterpolated(string content, int index, bool verbatim)
        {
            var holes = 0;
            while (index < content.Length)
            {
                if (holes > 0)
                {
                    index = TakeInHole(content, index, ref holes);
                }
                else if (content.AsSpan(index).StartsWith("{{") || (verbatim && content.AsSpan(index).StartsWith("\"\"")))
                {
                    index += 2;
                }
                else if (content[index] == '"')
                {
                    return index + 1;
                }
                else
                {
                    holes += content[index] == '{' ? 1 : 0;
                    index += !verbatim && content[index] == '\\' ? 2 : 1;
                }
            }

            return content.Length;
        }

        private static int TakeInHole(string content, int index, ref int holes)
        {
            if (StringStart(content, index))
            {
                return EndOfString(content, index);
            }

            holes += content[index] == '{' ? 1 : content[index] == '}' ? -1 : 0;
            return index + 1;
        }
    }
}
