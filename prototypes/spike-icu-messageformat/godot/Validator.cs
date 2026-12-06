// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿se pueden validar los patrones de ADR-0027 D4/D9 con la API pública de MessageFormat 8.0.0? / Fecha: 2026-12-06
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Jeffijoe.MessageFormat.Formatting;
using Jeffijoe.MessageFormat.Parsing;

namespace SpikeGodot;

/// <summary>
/// Walks a pattern with the library's own parser: PatternParser for each level and
/// BaseFormatter.ParseArguments (protected internal, reachable by inheriting) for plural/select branches.
/// Accepts only the ADR-0027 D4 subset.
/// </summary>
public sealed class PatternValidator : BaseFormatter
{
    private static readonly HashSet<string> PluralCategories = new() { "zero", "one", "two", "few", "many", "other" };
    private static readonly Regex ParameterName = new("^[a-z0-9_]+$");

    public List<string> Validate(string pattern)
    {
        var errors = new List<string>();
        try { Walk(pattern, insidePlural: false, errors); }
        catch (Exception e) { errors.Add($"parse error {e.GetType().Name}: {e.Message}"); }
        return errors;
    }

    private void Walk(string pattern, bool insidePlural, List<string> errors)
    {
        var requests = new PatternParser().Parse(new StringBuilder(pattern));
        for (int i = 0; i < requests.Count; i++)
        {
            FormatterRequest r = requests[i];
            if (!ParameterName.IsMatch(r.Variable)) errors.Add($"bad parameter name '{r.Variable}'");
            switch (r.FormatterName)
            {
                case null:
                    break;
                case "number":
                    string style = (r.FormatterArguments ?? "").Trim();
                    if (style != "" && style != "integer") errors.Add($"number style '{style}' not allowed");
                    break;
                case "plural":
                    WalkBranches(r, isPlural: true, insidePlural, errors);
                    break;
                case "select":
                    WalkBranches(r, isPlural: false, insidePlural, errors);
                    break;
                default:
                    errors.Add($"construct '{r.FormatterName}' not allowed");
                    break;
            }
        }
        if (insidePlural && HasUnescapedPound(pattern)) errors.Add("'#' not allowed inside plural");
    }

    private void WalkBranches(FormatterRequest r, bool isPlural, bool insidePlural, List<string> errors)
    {
        ParsedArguments args = ParseArguments(r);
        foreach (var ext in args.Extensions) errors.Add($"extension '{ext.Extension}' not allowed");
        bool hasOther = false;
        foreach (var block in args.KeyedBlocks)
        {
            if (block.Key == "other") hasOther = true;
            if (isPlural && !PluralCategories.Contains(block.Key) && !IsExactInteger(block.Key))
                errors.Add($"plural key '{block.Key}' not allowed");
            Walk(block.BlockText, insidePlural || isPlural, errors);
        }
        if (!hasOther) errors.Add($"'{r.FormatterName}' on '{r.Variable}' without 'other'");
    }

    private static bool IsExactInteger(string key) =>
        key.StartsWith('=') && int.TryParse(key.AsSpan(1), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _);

    // Mirrors PluralFormatter.ReplaceNumberLiterals: '#' at brace depth 0, outside a quoted literal.
    private static bool HasUnescapedPound(string text)
    {
        int depth = 0;
        bool quoted = false;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (c == '\'')
            {
                if (i + 1 < text.Length && text[i + 1] == '\'') { i++; continue; }
                if (quoted) { quoted = false; continue; }
                if (i + 1 < text.Length && text[i + 1] is '{' or '}' or '#') { quoted = true; i++; }
                continue;
            }
            if (quoted) continue;
            if (c == '{') depth++;
            else if (c == '}') depth--;
            else if (c == '#' && depth == 0) return true;
        }
        return false;
    }
}
