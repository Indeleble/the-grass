using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace TheGrass.Content.Locale;

/// <summary>Finds the languages of every layer and merges them by (language, key); the last layer wins (ADR-0027 D8).</summary>
/// <remarks>
/// A replaced entry is not dropped: the entries of a key follow each other in load order and the last one is in force,
/// so that an entry later discarded for its meaning leaves the earlier text (idioma-y-textos, edge case 7).
/// A layer with any form error is left out whole: a mod with an error does not load (ADR-0027 N8); the caller blocks start-up when the base game has one.
/// </remarks>
public static class LocaleMerger
{
    private const string LanguageFileName = "language.po";
    private const string NameSuffix = ".name";
    private const string GenderSuffix = ".gender";
    private const string MissingLanguageFile = "the language folder has no 'language.po', so the language is not offered";
    private const string GenderKept = "the name changed but its '.gender' entry was not redefined: the gender of an earlier origin is kept";

    public static LocaleSet Merge(IReadOnlyList<LocaleLayer> layers)
    {
        var merged = new Dictionary<string, Dictionary<string, List<PoEntry>>>(StringComparer.Ordinal);
        var notices = new List<LocaleNotice>();
        var offered = OfferedLanguages(layers);
        foreach (var layer in layers)
        {
            var read = ReadLayer(layer, offered);
            notices.AddRange(read.Notices);
            if (!read.Notices.Any(notice => notice.IsError))
            {
                MergeLayer(layer.Origin, read.Languages, merged, notices);
            }
        }

        return new LocaleSet(Sorted(merged), notices);
    }

    // A folder without 'language.po' is only a patch of a language that some layer does offer (a mod correcting or translating texts).
    private static HashSet<string> OfferedLanguages(IReadOnlyList<LocaleLayer> layers) =>
        layers
            .SelectMany(LanguageFolders)
            .Where(folder => File.Exists(Path.Combine(folder, LanguageFileName)))
            .Select(Path.GetFileName)
            .ToHashSet(StringComparer.Ordinal)!;

    private static IEnumerable<string> LanguageFolders(LocaleLayer layer) =>
        OrdinalSorted(Directory.Exists(layer.Folder) ? Directory.GetDirectories(layer.Folder) : []);

    private static LayerRead ReadLayer(LocaleLayer layer, HashSet<string> offered)
    {
        var languages = new Dictionary<string, List<PoEntry>>(StringComparer.Ordinal);
        var notices = new List<LocaleNotice>();
        foreach (var folder in LanguageFolders(layer))
        {
            var language = Path.GetFileName(folder);
            if (!offered.Contains(language))
            {
                var detail = new ContentError(folder, null, string.Empty, MissingLanguageFile);
                notices.Add(new LocaleNotice(layer.Origin, LocaleNoticeKind.LanguageWithoutLanguageFile, detail));
                continue;
            }

            languages[language] = ReadLanguage(layer.Origin, language, folder, notices);
        }

        return new LayerRead(languages, notices);
    }

    private static List<PoEntry> ReadLanguage(string origin, string language, string folder, List<LocaleNotice> notices)
    {
        var reader = new PoReader(origin, language);
        var entries = new List<PoEntry>();
        foreach (var file in OrdinalSorted(Directory.GetFiles(folder).Where(IsPoOrMo)))
        {
            var result = reader.Read(file, File.ReadAllText(file));
            entries.AddRange(result.Translated);
            notices.AddRange(result.Errors.Select(error => new LocaleNotice(origin, LocaleNoticeKind.FormError, error)));
        }

        return entries;
    }

    private static void MergeLayer(
        string origin,
        Dictionary<string, List<PoEntry>> languages,
        Dictionary<string, Dictionary<string, List<PoEntry>>> merged,
        List<LocaleNotice> notices)
    {
        foreach (var language in OrdinalSorted(languages.Keys))
        {
            var entries = languages[language];
            if (!merged.TryGetValue(language, out var current))
            {
                current = new Dictionary<string, List<PoEntry>>(StringComparer.Ordinal);
                merged[language] = current;
            }

            var ownKeys = entries.Select(entry => entry.Key).ToHashSet(StringComparer.Ordinal);
            foreach (var entry in entries)
            {
                if (KeepsEarlierGender(entry.Key, ownKeys, current))
                {
                    var detail = new ContentError(entry.File, entry.Line, entry.Key, GenderKept);
                    notices.Add(new LocaleNotice(origin, LocaleNoticeKind.InheritedGender, detail));
                }
            }

            foreach (var entry in entries)
            {
                Stack(current, entry);
            }
        }
    }

    private static void Stack(Dictionary<string, List<PoEntry>> current, PoEntry entry)
    {
        if (!current.TryGetValue(entry.Key, out var stack))
        {
            stack = [];
            current[entry.Key] = stack;
        }

        stack.Add(entry);
    }

    private static bool KeepsEarlierGender(string key, HashSet<string> ownKeys, Dictionary<string, List<PoEntry>> current) =>
        key.EndsWith(NameSuffix, StringComparison.Ordinal)
        && !ownKeys.Contains(key + GenderSuffix)
        && current.ContainsKey(key + GenderSuffix);

    private static Dictionary<string, IReadOnlyList<PoEntry>> Sorted(Dictionary<string, Dictionary<string, List<PoEntry>>> merged)
    {
        var result = new Dictionary<string, IReadOnlyList<PoEntry>>(StringComparer.Ordinal);
        foreach (var language in OrdinalSorted(merged.Where(pair => pair.Value.Count > 0).Select(pair => pair.Key)))
        {
            var entries = OrdinalSorted(merged[language].Keys).SelectMany(key => merged[language][key]).ToArray();
            result[language] = Array.AsReadOnly(entries);
        }

        return result;
    }

    private static bool IsPoOrMo(string file)
    {
        var extension = Path.GetExtension(file);
        return extension.Equals(".po", StringComparison.OrdinalIgnoreCase) || extension.Equals(".mo", StringComparison.OrdinalIgnoreCase);
    }

    private static IEnumerable<string> OrdinalSorted(IEnumerable<string> values) =>
        values.OrderBy(value => value, StringComparer.Ordinal);

    private sealed record LayerRead(Dictionary<string, List<PoEntry>> Languages, List<LocaleNotice> Notices);
}
