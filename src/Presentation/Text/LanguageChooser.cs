using System;
using System.Collections.Generic;
using System.Linq;

namespace TheGrass.Presentation.Text;

/// <summary>
/// Which language is in use (ADR-0027 D3): the player's setting if installed, otherwise the system's with
/// region, then without it, then English. Nothing here reaches the simulation, its hashes or a saved game.
/// </summary>
public sealed class LanguageChooser
{
    private readonly ITextCatalogue _catalogue;
    private readonly ILanguageSettingStore _store;
    private readonly string? _systemLanguage;

    // The catalogue knows each language by its folder code, which may be written 'pt_BR'.
    private readonly Dictionary<LanguageCode, string> _folders;

    public LanguageChooser(
        ITextCatalogue catalogue,
        ILanguageSettingStore store,
        IReadOnlyList<LanguageInstallation> installed,
        string? systemLanguage)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(installed);

        _catalogue = catalogue;
        _store = store;
        _systemLanguage = systemLanguage;

        var offered = Offered(installed);
        _folders = offered.ToDictionary(language => language.Code, language => language.Metadata.Code);
        Options = OptionsOf(offered);
    }

    public event Action<LanguageCode>? LanguageChanged;

    /// <summary>The rows of the selector: base game languages first, then those of mods in load order.</summary>
    public IReadOnlyList<LanguageOption> Options { get; }

    /// <summary>Selects the language at startup. It never writes: a setting for an absent language is kept.</summary>
    public LanguageCode ApplyStartupLanguage()
    {
        var code = LanguageCode.TryCreate(_store.Read(), out var saved) && _folders.ContainsKey(saved)
            ? saved
            : DefaultLanguage();
        Select(code);
        return code;
    }

    public void Choose(LanguageCode code)
    {
        if (!_folders.ContainsKey(code))
        {
            throw new ArgumentException($"Language '{code.Value}' is not offered.", nameof(code));
        }

        Select(code);
        _store.Write(code.Value);
        LanguageChanged?.Invoke(code);
    }

    /// <summary>Forgets the player's setting; without one there is nothing to undo.</summary>
    public LanguageCode ResetToDefault()
    {
        var code = DefaultLanguage();
        if (_store.Read() is not null)
        {
            _store.Clear();
            Select(code);
            LanguageChanged?.Invoke(code);
        }

        return code;
    }

    private static List<(LanguageCode Code, LanguageMetadata Metadata)> Offered(IReadOnlyList<LanguageInstallation> installed)
    {
        var offered = new List<(LanguageCode Code, LanguageMetadata Metadata)>();
        var ordered = installed
            .Where(language => language.Metadata.IsValid && !string.IsNullOrWhiteSpace(language.Metadata.Name))
            .OrderBy(language => language.LoadOrder)
            .ThenBy(language => language.Metadata.Code, StringComparer.Ordinal);
        foreach (var language in ordered)
        {
            if (LanguageCode.TryCreate(language.Metadata.Code, out var code) && offered.All(other => other.Code != code))
            {
                offered.Add((code, language.Metadata));
            }
        }

        return offered;
    }

    private static List<LanguageOption> OptionsOf(List<(LanguageCode Code, LanguageMetadata Metadata)> offered)
    {
        var shared = offered
            .GroupBy(language => language.Metadata.Name, StringComparer.Ordinal)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToHashSet(StringComparer.Ordinal);
        return
        [
            .. offered.Select(language => new LanguageOption(
                language.Code,
                shared.Contains(language.Metadata.Name)
                    ? $"{language.Metadata.Name} ({language.Code})"
                    : language.Metadata.Name)),
        ];
    }

    private LanguageCode DefaultLanguage()
    {
        if (LanguageCode.TryCreate(_systemLanguage, out var candidate))
        {
            do
            {
                if (_folders.ContainsKey(candidate))
                {
                    return candidate;
                }
            }
            while (candidate.TryGetParent(out candidate));
        }

        return new LanguageCode(LanguageChain.English);
    }

    private void Select(LanguageCode code) => _catalogue.SelectLanguage(_folders[code]);
}
