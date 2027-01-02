using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace TheGrass.Presentation.Tests.Architecture;

/// <summary>
/// Finds the keys created by a bare 'new("…")' whose type is said further away: by a collection, a ternary or the
/// member that returns it. As the rest of the scanner, it reads text: 'keys.Add(new("…"))' is not followed.
/// </summary>
internal static partial class SourceLiteralScanner
{
    // Where the argument of each such creation starts.
    private static IEnumerable<int> TargetTypedKeyCreations(MaskedSource source, ILookup<string, string> constants)
    {
        var evident = AnyKeyCreation().Matches(source.Code).Select(match => match.Index + match.Length).ToHashSet();
        foreach (Match match in BareCreation().Matches(source.Code))
        {
            var start = match.Index + match.Length;
            var argument = source.ExpressionAt(start);
            var isText = Placeholder().Match(argument) is { Success: true, Index: 0 } || constants.Contains(argument);
            if (isText && !evident.Contains(start) && ExpectsKey(source.Code, match.Index))
            {
                yield return start;
            }
        }
    }

    // The statement of the creation says its type or, failing that, one of the headers around it, up to the type.
    private static bool ExpectsKey(string code, int creation)
    {
        var statements = OpenStatements(code[..creation]);
        return !OtherDeclaredType().IsMatch(statements[0])
            && statements
                .TakeWhile(statement => !TypeHeader().IsMatch(statement))
                .Any(statement => KeyType().IsMatch(WithoutParameterLists(statement)));
    }

    // The unfinished statement of each bracket still open at the end of 'code', the innermost first.
    private static List<string> OpenStatements(string code)
    {
        var open = new Stack<int>();
        var starts = new Stack<int>([0]);
        for (var index = 0; index < code.Length; index++)
        {
            var character = code[index];
            if (character is '(' or '[' or '{')
            {
                open.Push(index);
                starts.Push(index + 1);
            }
            else if (character is ')' or ']' or '}' && open.Count > 0)
            {
                open.Pop();
                starts.Pop();
                if (character == '}' && !IsFollowedByInitialiser(code, index + 1))
                {
                    Restart(starts, index + 1);
                }
            }
            else if (character == ';')
            {
                Restart(starts, index + 1);
            }
        }

        // Each statement ends where the bracket inside it opens.
        return [.. starts.Zip(open.Prepend(code.Length), (start, end) => code[start..end])];
    }

    private static void Restart(Stack<int> starts, int at)
    {
        starts.Pop();
        starts.Push(at);
    }

    // 'Key { get; } = new(…)' goes on after its brace.
    private static bool IsFollowedByInitialiser(string code, int index) => code[index..].TrimStart().StartsWith('=');

    // The parameters of a method say nothing about what it returns.
    private static string WithoutParameterLists(string statement) => ParameterList().Replace(statement, string.Empty);

    [GeneratedRegex(@"\bnew\s*\(")]
    private static partial Regex BareCreation();

    [GeneratedRegex(@"\bTextKey\b")]
    private static partial Regex KeyType();

    // 'Uri address = ' right before the creation: its type is another one, whatever is around.
    [GeneratedRegex(@"\b(?!TextKey\b)[A-Z][\w.]*\??\s+\w+\s*=>?\s*$")]
    private static partial Regex OtherDeclaredType();

    [GeneratedRegex(@"\b(?:class|struct|record|interface|namespace)\s+\w")]
    private static partial Regex TypeHeader();

    [GeneratedRegex(@"\((?>[^()]+|(?<open>\()|(?<-open>\)))*(?(open)(?!))\)(?=\s*(?:=>|$))")]
    private static partial Regex ParameterList();
}
