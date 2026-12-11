using System.Collections.Generic;
using Godot;
using TheGrass.Presentation.Text;

namespace TheGrass.Game.Text;

/// <summary>Keeps the engine on the language of the catalogue and tells the controls when their texts change.</summary>
public sealed class LanguageSwitcher
{
    private readonly EngineTranslationSink _sink = new();
    private readonly Window _root;
    private ITextCatalogue? _catalogue;

    public LanguageSwitcher(Window root) => _root = root;

    /// <summary>Paints a text composed with parameters: the engine must not translate it again.</summary>
    public static void PaintComposed(Label label, string text)
    {
        label.AutoTranslateMode = Node.AutoTranslateModeEnum.Disabled;
        label.Text = text;
    }

    /// <summary>Hands every language to the engine; called again when the texts are recomposed (new mods, a reload).</summary>
    public void Deliver(ITextCatalogue catalogue, IReadOnlyList<string> languages)
    {
        foreach (var language in languages)
        {
            _sink.Deliver(language, catalogue.StaticTexts(language));
        }

        if (_catalogue is not null)
        {
            _catalogue.LanguageChanged -= Apply;
        }

        _catalogue = catalogue;
        _catalogue.LanguageChanged += Apply;
        Apply();
    }

    private void Apply()
    {
        TranslationServer.SetLocale(EngineLocaleCode.ToEngine(_catalogue!.Language));

        // Setting the same locale notifies nobody, and the texts behind it may be new.
        _root.PropagateNotification((int)Node.NotificationTranslationChanged);
    }
}
