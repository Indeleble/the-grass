using System;
using System.Collections.Generic;
using System.Linq;

namespace TheGrass.Presentation.Text;

/// <summary>A content name as it goes into a phrase, with the grammatical gender it agrees with.</summary>
internal readonly record struct ContentName(string Name, string Gender);

/// <summary>
/// Adds what can only be known when a phrase is composed: the name and <c>X_gender</c> of each content reference, and
/// <c>X_sex</c> for a sex the pattern asks for and nobody delivered (ADR-0027 D5).
/// </summary>
internal static class AgreementArguments
{
    public const string Other = "other";

    public const string Female = "female";

    public const string Male = "male";

    // ADR-0027 D5: a language without grammatical genders declares the single value 'none'.
    public const string NoGenders = "none";

    public const string Count = "count";

    // ADR-0027 D5: the three fixed values of a settler's sex, the same in every language.
    public static IReadOnlyList<string> SexValues { get; } = [Female, Male, Other];

    public static TextArguments Complete(
        TextArguments arguments,
        IEnumerable<string> patternParameters,
        Func<ContentArgument, object, ContentName> contentName)
    {
        var extra = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var (parameter, value) in arguments.Values)
        {
            if (value is ContentArgument content)
            {
                var (name, gender) = contentName(content, CountOf(arguments));
                extra[parameter] = TextArguments.EscapeApostrophes(name);
                extra[ReservedSuffixes.GenderOf(parameter)] = gender;
            }
        }

        foreach (var parameter in patternParameters.Where(parameter => LacksSex(arguments, parameter)))
        {
            extra[parameter] = Other;
        }

        return extra.Count == 0 ? arguments : arguments.With(extra);
    }

    // ADR-0027 D5: a name that is itself a plural receives the count of the phrase, or one.
    private static object CountOf(TextArguments arguments) =>
        arguments.ToFormatterArguments().TryGetValue(Count, out var count) && count is int or long or decimal ? count : 1;

    // Only an unidentified settler or one given as bare text is 'other'. A group or a content reference under that
    // name is the wrong kind of argument, and the phrase must fail.
    private static bool LacksSex(TextArguments arguments, string parameter) =>
        ReservedSuffixes.EndsWithSex(parameter)
        && !arguments.ToFormatterArguments().ContainsKey(parameter)
        && ReservedSuffixes.TryGetStem(parameter, out var stem)
        && (!arguments.Values.TryGetValue(stem, out var value) || value is string);
}
