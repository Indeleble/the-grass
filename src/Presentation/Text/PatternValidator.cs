using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Jeffijoe.MessageFormat;
using Jeffijoe.MessageFormat.Formatting;
using Jeffijoe.MessageFormat.Parsing;

namespace TheGrass.Presentation.Text;

/// <summary>
/// Checks a translated pattern against the ICU subset of ADR-0027 D4: {x}, {x, number}, plural and
/// select, with 'other' required. The library composes much more without error, so this check is mandatory.
/// </summary>
public sealed partial class PatternValidator
{
    private const string Other = "other";

    // Universal constants: the six CLDR plural categories.
    private static readonly HashSet<string> PluralCategories =
        new(["zero", "one", "two", "few", "many", Other], StringComparer.Ordinal);

    private readonly PluralBranchParser _branches = new();

    public IReadOnlyList<PatternIssue> Validate(PatternSource source, string pattern)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(pattern);

        var issues = new List<PatternIssue>();
        Walk(new Level(source, issues), pattern, insidePlural: false);
        return issues;
    }

    private void Walk(Level level, string text, bool insidePlural)
    {
        if (!TryParse(level, text, out var requests))
        {
            return;
        }

        foreach (var request in requests)
        {
            CheckRequest(level, request, insidePlural);
        }

        if (insidePlural && FindPound(text) is var position and >= 0)
        {
            level.Report(PatternIssueKind.PoundInPlural, position, "#");
        }
    }

    private static bool TryParse(Level level, string text, out IReadOnlyList<FormatterRequest> requests)
    {
        try
        {
            requests = new PatternParser().Parse(new StringBuilder(text));
            return true;
        }
        catch (UnbalancedBracesException exception)
        {
            level.Report(PatternIssueKind.UnbalancedBraces, 0, exception.Message);
        }
        catch (MessageFormatterException exception)
        {
            level.Report(PatternIssueKind.Unparseable, 0, exception.Message);
        }

        requests = [];
        return false;
    }

    private void CheckRequest(Level level, FormatterRequest request, bool insidePlural)
    {
        if (!ParameterName().IsMatch(request.Variable))
        {
            level.Report(PatternIssueKind.InvalidParameterName, request.SourceLiteral.StartIndex, request.Variable);
        }

        switch (request.FormatterName)
        {
            case null:
                break;
            case "number":
                CheckNumberStyle(level, request);
                break;
            case "plural":
                CheckBranches(level, request, isPlural: true, insidePlural);
                break;
            case "select":
                CheckBranches(level, request, isPlural: false, insidePlural);
                break;
            default:
                level.Report(PatternIssueKind.UnsupportedConstruct, request.SourceLiteral.StartIndex, request.FormatterName);
                break;
        }
    }

    private static void CheckNumberStyle(Level level, FormatterRequest request)
    {
        var style = request.FormatterArguments?.Trim() ?? string.Empty;
        if (style.Length > 0)
        {
            level.Report(PatternIssueKind.UnsupportedNumberStyle, request.SourceLiteral.StartIndex, style);
        }
    }

    private void CheckBranches(Level level, FormatterRequest request, bool isPlural, bool insidePlural)
    {
        if (!TryOpenBranches(level, request, out var arguments))
        {
            return;
        }

        foreach (var extension in arguments.Extensions)
        {
            level.Report(PatternIssueKind.UnsupportedExtension, request.SourceLiteral.StartIndex, extension.Extension);
        }

        var hasOther = false;
        foreach (var block in arguments.KeyedBlocks)
        {
            hasOther |= block.Key == Other;
            if (isPlural && !IsValidPluralKey(block.Key))
            {
                level.Report(PatternIssueKind.InvalidPluralKey, request.SourceLiteral.StartIndex, block.Key);
            }

            Walk(level, block.BlockText, insidePlural || isPlural);
        }

        if (!hasOther)
        {
            level.Report(PatternIssueKind.MissingOther, request.SourceLiteral.StartIndex, request.Variable);
        }
    }

    private bool TryOpenBranches(Level level, FormatterRequest request, out ParsedArguments arguments)
    {
        try
        {
            arguments = _branches.Parse(request);
            return true;
        }
        catch (Exception exception) when (exception is MessageFormatterException or ArgumentException)
        {
            level.Report(PatternIssueKind.Unparseable, request.SourceLiteral.StartIndex, exception.Message);
            arguments = null!;
            return false;
        }
    }

    private static bool IsValidPluralKey(string key) =>
        PluralCategories.Contains(key) || ExactNumberKey().IsMatch(key);

    // Mirrors the library's ReplaceNumberLiterals: a '#' at brace depth 0 that is not in a quoted literal.
    private static int FindPound(string text)
    {
        var depth = 0;
        var quoted = false;
        for (var i = 0; i < text.Length; i++)
        {
            var current = text[i];
            if (current == '\'')
            {
                (i, quoted) = StepApostrophe(text, i, quoted);
            }
            else if (!quoted)
            {
                depth += BraceDelta(current);
                if (current == '#' && depth == 0)
                {
                    return i;
                }
            }
        }

        return -1;
    }

    private static (int Index, bool Quoted) StepApostrophe(string text, int index, bool quoted)
    {
        var next = index + 1 < text.Length ? text[index + 1] : '\0';
        if (next == '\'')
        {
            return (index + 1, quoted);
        }

        if (quoted)
        {
            return (index, false);
        }

        return next is '{' or '}' or '#' ? (index + 1, true) : (index, false);
    }

    private static int BraceDelta(char character) => character switch
    {
        '{' => 1,
        '}' => -1,
        _ => 0,
    };

    [GeneratedRegex("^[a-z0-9_]+$")]
    private static partial Regex ParameterName();

    [GeneratedRegex("^=[0-9]+$")]
    private static partial Regex ExactNumberKey();

    private sealed record Level(PatternSource Source, List<PatternIssue> Issues)
    {
        public void Report(PatternIssueKind kind, int position, string text) =>
            Issues.Add(new PatternIssue(Source, kind, position, text));
    }
}
