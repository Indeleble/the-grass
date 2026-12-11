using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Jeffijoe.MessageFormat;
using Jeffijoe.MessageFormat.Formatting;
using Jeffijoe.MessageFormat.Parsing;

namespace TheGrass.Presentation.Text;

/// <summary>The keyed branches of one plural or select, with every key as written (repeats included).</summary>
internal sealed record BranchSet(string Variable, bool IsPlural, IReadOnlyList<string> Keys);

/// <summary>Every parameter a pattern uses, nested branches included, and each plural or select it opens.</summary>
internal sealed record PatternShape(IReadOnlySet<string> Parameters, IReadOnlyList<BranchSet> Branches);

/// <summary>
/// Reads the shape of a pattern with the library's own parser. A pattern it cannot parse yields what could be read:
/// the pattern validator is the one that reports it.
/// </summary>
internal sealed class ParameterCollector
{
    private readonly PluralBranchParser _branches = new();

    public PatternShape Collect(string pattern)
    {
        var parameters = new HashSet<string>(StringComparer.Ordinal);
        var branches = new List<BranchSet>();
        Walk(pattern, parameters, branches);
        return new PatternShape(parameters, branches);
    }

    private void Walk(string text, HashSet<string> parameters, List<BranchSet> branches)
    {
        if (!TryParse(text, out var requests))
        {
            return;
        }

        foreach (var request in requests)
        {
            parameters.Add(request.Variable);
            if (request.FormatterName is "plural" or "select")
            {
                OpenBranches(request, parameters, branches);
            }
        }
    }

    private void OpenBranches(FormatterRequest request, HashSet<string> parameters, List<BranchSet> branches)
    {
        try
        {
            var blocks = _branches.Parse(request).KeyedBlocks;
            branches.Add(new BranchSet(request.Variable, request.FormatterName == "plural", [.. blocks.Select(block => block.Key)]));
            foreach (var block in blocks)
            {
                Walk(block.BlockText, parameters, branches);
            }
        }
        catch (Exception exception) when (exception is MessageFormatterException or ArgumentException)
        {
            // Reported by PatternValidator; nothing more can be read from this request.
        }
    }

    private static bool TryParse(string text, out IReadOnlyList<FormatterRequest> requests)
    {
        try
        {
            requests = new PatternParser().Parse(new StringBuilder(text));
            return true;
        }
        // The library's exceptions do not share a base (MessageFormatExceptionsTests).
        catch (Exception exception) when (exception is MessageFormatterException or UnbalancedBracesException)
        {
            requests = [];
            return false;
        }
    }
}
