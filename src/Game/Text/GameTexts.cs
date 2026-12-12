using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using Godot;
using TheGrass.Presentation.Text;

namespace TheGrass.Game.Text;

/// <summary>Autoload that loads the texts when the game starts; the engine side of <see cref="TextBootstrap"/>.</summary>
public partial class GameTexts : Node
{
    private const int FailureExitCode = 1;

    public TextStartup Startup { get; private set; } = null!;

    public LanguageSwitcher Switcher { get; private set; } = null!;

    /// <summary>The catalogue in use: views compose their texts with this one.</summary>
    public ITextCatalogue Catalogue { get; private set; } = null!;

    public override void _Ready()
    {
        FontGlyphProbe.PinTypeface();
        var watch = Stopwatch.StartNew();

        // No mod loader yet: it will give the ids of the active mods, in load order (ADR-0021 D5).
        var layers = TextBootstrap.Layers(DataFolder(), ProjectSettings.GlobalizePath("user://mods"), []);
        Startup = TextBootstrap.Load(layers, new SessionLanguageSetting(), SystemLocaleProvider.Read(), FontGlyphProbe.HasGlyph);
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"texts: loaded in {watch.Elapsed.TotalMilliseconds:F1} ms"));
        if (Startup.BlocksStartup)
        {
            Stop(Startup.Errors);
            return;
        }

        Switcher = new LanguageSwitcher(GetTree().Root);
        DeliverToEngine();
    }

    private void DeliverToEngine()
    {
        if (PseudoLanguageSwitch.IsRequested([.. OS.GetCmdlineArgs(), .. OS.GetCmdlineUserArgs()]))
        {
            Catalogue = PseudoLanguageSwitch.Create(Startup, PseudoLanguageSwitch.ReadMargin(DataFolder()));
            Switcher.Deliver(Catalogue, [LanguageChain.English]);
            return;
        }

        Catalogue = Startup.Catalogue;
        Switcher.Deliver(Catalogue, Startup.Languages);
    }

    // 'data/' sits next to the exported executable (ADR-0007, decision 7); from the editor it is at the repository root.
    internal static string DataFolder() =>
        OS.HasFeature("editor")
            ? Path.GetFullPath(Path.Combine(ProjectSettings.GlobalizePath("res://"), "..", "..", "data"))
            : Path.Combine(Path.GetDirectoryName(OS.GetExecutablePath())!, "data");

    private void Stop(IReadOnlyList<string> errors)
    {
        foreach (var error in errors)
        {
            GD.PushError(error);
        }

        OS.Alert(string.Join('\n', errors));
        GetTree().Quit(FailureExitCode);
    }

    // Until the settings file of the player exists (story 021), the choice lasts one session.
    private sealed class SessionLanguageSetting : ILanguageSettingStore
    {
        private string? _language;

        public string? Read() => _language;

        public void Write(string language) => _language = language;

        public void Clear() => _language = null;
    }
}
