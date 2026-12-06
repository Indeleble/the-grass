namespace TheGrass.Content.Locale;

/// <summary>Fixed English texts of the PO reader. They are technical errors: they are never translated (ADR-0026 R8).</summary>
internal static class PoMessages
{
    public const string MoFileNotAllowed = "binary '.mo' files are not allowed: use a text '.po' file";
    public const string HeaderMissing = "the header entry is missing: the file must start with an empty 'msgid' and a 'msgstr' with 'Language' and 'Content-Type'";
    public const string LanguageMissing = "the header has no 'Language' field";
    public const string CharsetNotUtf8 = "the header must declare 'charset=UTF-8' in 'Content-Type'";
    public const string MsgidPluralNotAllowed = "'msgid_plural' is not allowed: plurals are written in ICU inside the 'msgstr'";
    public const string MsgstrIndexNotAllowed = "'msgstr[n]' is not allowed: plurals are written in ICU inside the 'msgstr'";
    public const string MsgctxtNotAllowed = "'msgctxt' is not allowed: the 'msgid' is the whole key";
    public const string FuzzyInComment = "a normal comment must not contain the word 'fuzzy' (use the '#, fuzzy' flag to mark an entry as untranslated)";
    public const string CommentKindNotAllowed = "this kind of comment is not part of the supported subset of PO";
    public const string UnknownKeyword = "unknown line: expected a comment, 'msgid', 'msgstr' or a quoted continuation";
    public const string InvalidQuotedText = "invalid quoted text (unclosed quotes, text outside the quotes or unknown escape)";
    public const string MsgstrWithoutMsgid = "'msgstr' without a 'msgid'";
    public const string MsgidWithoutMsgstr = "'msgid' without a 'msgstr'";
    public const string MsgctxtWithoutMsgid = "'msgctxt' without a 'msgid'";
    public const string ContinuationWithoutField = "quoted text outside a 'msgid' or a 'msgstr'";
    public const string InvalidKeyShape = "the key must be segments of lowercase ASCII letters, digits and '_' separated by dots";

    public static string LanguageDiffersFromFolder(string found, string expected) =>
        $"'Language' is '{found}' but the folder is '{expected}'";

    public static string RepeatedKey(string firstFile, int firstLine) =>
        $"repeated key in the same origin (first at {firstFile}:{firstLine})";
}
