// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿se cumplen en Godot 4.7.2 mono las comprobaciones de ADR-0027? / Fecha: 2026-12-06
using System.Globalization;
using Godot;

namespace SpikeGodot;

/// <summary>
/// User args after "--" are key=value:
///   mode=checks|capture  out=&lt;abs log path&gt;  extpo=&lt;abs path of a .po outside res://&gt;  capture=&lt;abs png prefix&gt;
/// checks: runs checks 1, 2, 3, 4, 5 and 7 and quits with exit code 0 (all PASS) or 1.
/// capture: shows the keyed controls in en and es (same process) and saves two PNGs. Needs a window.
/// </summary>
public partial class Main : Control
{
    private const string LabelKey = "ui.spike.label";
    private const string ButtonKey = "ui.spike.button";
    private const string OnlyEnKey = "ui.spike.only_en";
    private const string MissingKey = "ui.spike.missing";
    private const string SpanishGlyphs = "áéíóúüñÁÉÍÓÚÜÑ¿¡";

    // Spike texts: literals are fine here (throwaway prototype).
    private static readonly Dictionary<string, Dictionary<string, string>> Texts = new()
    {
        ["en"] = new() { [LabelKey] = "Hello", [ButtonKey] = "Start", [OnlyEnKey] = "Only in English" },
        ["es"] = new() { [LabelKey] = "Información: añadir leña ¿sí? ¡ÁÉÍÓÚ üÜ Ñ!", [ButtonKey] = "Empezar partida" },
    };

    private static readonly Dictionary<string, string> Args = new();
    private static StreamWriter? _out;
    private bool _allPass = true;

    private static string Arg(string k, string d) => Args.TryGetValue(k, out var v) ? v : d;

    private static void Log(string s) { GD.Print(s); _out?.WriteLine(s); _out?.Flush(); }

    private void Verdict(string check, bool pass, string detail)
    {
        if (!pass) _allPass = false;
        Log($"[{check}] {(pass ? "PASS" : "FAIL")} {detail}");
    }

    public override async void _Ready()
    {
        foreach (var a in OS.GetCmdlineUserArgs()) { int i = a.IndexOf('='); if (i > 0) Args[a[..i]] = a[(i + 1)..]; }
        string outPath = Arg("out", "");
        if (outPath.Length > 0) _out = new StreamWriter(outPath, false, new System.Text.UTF8Encoding(false));
        Log($"# godot={Engine.GetVersionInfo()["string"]} exported={OS.HasFeature("template")} editor={OS.HasFeature("editor")} driver={RenderingServer.GetCurrentRenderingDriverName()} dotnet={System.Environment.Version} fallback={ProjectSettings.GetSetting("internationalization/locale/fallback")} args={string.Join(' ', Args.Select(kv => kv.Key + '=' + kv.Value))}");

        RegisterTranslations();
        var ui = BuildUi();

        if (Arg("mode", "checks") == "capture") await RunCapture(ui);
        else await RunChecks(ui);

        Log($"# end allPass={_allPass}");
        _out?.Dispose();
        GetTree().Quit(_allPass ? 0 : 1);
    }

    private static void RegisterTranslations()
    {
        foreach (var (locale, messages) in Texts)
        {
            var t = new Translation { Locale = locale };
            foreach (var (key, text) in messages) t.AddMessage(key, text);
            TranslationServer.AddTranslation(t);
        }
    }

    private sealed record Ui(Label KeyLabel, Label RefLabel, Button KeyButton, Button RefButton, Label MissingLabel, Label OnlyEnLabel);

    private Ui BuildUi()
    {
        var box = new VBoxContainer { Position = new Vector2(40, 40) };
        AddChild(box);
        Label KeyedLabel(string key) { var l = new Label { Text = key }; box.AddChild(l); return l; }
        var refLabel = new Label { AutoTranslateMode = AutoTranslateModeEnum.Disabled, Modulate = new Color(1, 1, 1, 0.4f) };
        var refButton = new Button { AutoTranslateMode = AutoTranslateModeEnum.Disabled, Modulate = new Color(1, 1, 1, 0.4f) };
        var keyLabel = KeyedLabel(LabelKey);
        box.AddChild(refLabel);
        var keyButton = new Button { Text = ButtonKey };
        box.AddChild(keyButton);
        box.AddChild(refButton);
        var missing = KeyedLabel(MissingKey);
        var onlyEn = KeyedLabel(OnlyEnKey);
        return new Ui(keyLabel, refLabel, keyButton, refButton, missing, onlyEn);
    }

    private async Task Frames(int n)
    {
        for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    private async Task SwitchLocale(Ui ui, string locale)
    {
        TranslationServer.SetLocale(locale);
        ui.RefLabel.Text = Texts[locale][LabelKey];
        ui.RefButton.Text = Texts[locale][ButtonKey];
        await Frames(2);
    }

    private async Task RunChecks(Ui ui)
    {
        var perLocale = new Dictionary<string, (int chars, Vector2 label, Vector2 button)>();
        foreach (var locale in new[] { "en", "es" })
        {
            await SwitchLocale(ui, locale);
            int chars = ui.KeyLabel.GetTotalCharacterCount(), refChars = ui.RefLabel.GetTotalCharacterCount();
            Vector2 lab = ui.KeyLabel.GetMinimumSize(), refLab = ui.RefLabel.GetMinimumSize();
            Vector2 btn = ui.KeyButton.GetMinimumSize(), refBtn = ui.RefButton.GetMinimumSize();
            string tr = Tr(LabelKey), srv = TranslationServer.Translate(ButtonKey);
            bool ok = chars == refChars && lab == refLab && btn == refBtn
                && tr == Texts[locale][LabelKey] && srv == Texts[locale][ButtonKey]
                && TranslationServer.GetLocale() == locale;
            Verdict($"1-{locale}", ok, $"locale={TranslationServer.GetLocale()} labelChars={chars}/{refChars} labelMin={lab}/{refLab} buttonMin={btn}/{refBtn} Tr={Quote(tr)} Translate={Quote(srv)}");
            perLocale[locale] = (chars, lab, btn);
        }
        bool differs = perLocale["en"].chars != perLocale["es"].chars && perLocale["en"].button != perLocale["es"].button;
        Verdict("1-refresh", differs, $"en and es measures differ without reloading the scene: {differs}");

        // Check 2 (active locale is es).
        string onlyEn = Tr(OnlyEnKey), missing = Tr(MissingKey);
        int onlyEnChars = ui.OnlyEnLabel.GetTotalCharacterCount(), missingChars = ui.MissingLabel.GetTotalCharacterCount();
        Verdict("2-only-in-fallback", onlyEn.Length > 0 && onlyEnChars == onlyEn.Length, $"Tr={Quote(onlyEn)} labelChars={onlyEnChars}");
        Verdict("2-missing-everywhere", missing.Length > 0 && missingChars == missing.Length, $"Tr={Quote(missing)} labelChars={missingChars}");

        CheckDuplicates();
        CheckExternalPo();
        CheckCultures();
        CheckFont();
    }

    private void CheckDuplicates()
    {
        Translation Make(string key, string text) { var t = new Translation { Locale = "es" }; t.AddMessage(key, text); return t; }
        // dup_ab: A added before B. dup_ba: B added before A. If the first added wins: dup_ab=A, dup_ba=B.
        TranslationServer.AddTranslation(Make("ui.spike.dup_ab", "A"));
        TranslationServer.AddTranslation(Make("ui.spike.dup_ab", "B"));
        TranslationServer.AddTranslation(Make("ui.spike.dup_ba", "B"));
        TranslationServer.AddTranslation(Make("ui.spike.dup_ba", "A"));
        string ab = Tr("ui.spike.dup_ab"), ba = Tr("ui.spike.dup_ba");
        string rule = ab == "A" && ba == "B" ? "first-added wins" : ab == "B" && ba == "A" ? "last-added wins" : "not by order";
        Log($"[3] NOTED dup_ab(A then B)={Quote(ab)} dup_ba(B then A)={Quote(ba)} -> {rule}");
    }

    private void CheckExternalPo()
    {
        string path = Arg("extpo", "");
        if (path.Length == 0) { Log("[4] NOT RUN (no extpo=)"); return; }
        try
        {
            var res = ResourceLoader.Load(path);
            if (res is not Translation t) { Log($"[4] FAIL Load returned {(res == null ? "null" : res.GetType().Name)} path={path} exists={System.IO.File.Exists(path)}"); return; }
            TranslationServer.AddTranslation(t);
            string tr = Tr("ui.spike.external");
            Log($"[4] {(tr == "Cargado desde fuera de res://" ? "PASS" : "FAIL")} locale={t.Locale} messages={t.GetMessageCount()} Tr={Quote(tr)}");
        }
        catch (Exception e) { Log($"[4] FAIL exception {e.GetType().Name}: {e.Message}"); }
    }

    private void CheckCultures()
    {
        AppContext.TryGetSwitch("System.Globalization.Invariant", out bool invariant);
        AppContext.TryGetSwitch("System.Globalization.UseNls", out bool nls);
        var mode = typeof(object).Assembly.GetType("System.Globalization.GlobalizationMode");
        string Prop(string name) => mode?.GetProperty(name, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)?.GetValue(null)?.ToString() ?? "?";
        Log($"[5] info invariantSwitch={invariant} useNlsSwitch={nls} GlobalizationMode.Invariant={Prop("Invariant")} UseNls={Prop("UseNls")} env DOTNET_SYSTEM_GLOBALIZATION_INVARIANT={System.Environment.GetEnvironmentVariable("DOTNET_SYSTEM_GLOBALIZATION_INVARIANT") ?? "-"} current={CultureInfo.CurrentCulture.Name}");

        bool culturesOk = true;
        foreach (var name in new[] { "en", "es", "pt-BR", "pt_BR" })
        {
            try
            {
                var c = CultureInfo.GetCultureInfo(name);
                Log($"[5] culture {name} -> name={c.Name} english={Quote(c.EnglishName)} decimal={Quote(c.NumberFormat.NumberDecimalSeparator)} group={Quote(c.NumberFormat.NumberGroupSeparator)}");
            }
            catch (Exception e)
            {
                if (name != "pt_BR") culturesOk = false;
                Log($"[5] culture {name} -> {e.GetType().Name}: {e.Message}");
            }
        }
        string Format(string group, string dec)
        {
            var nfi = (NumberFormatInfo)NumberFormatInfo.InvariantInfo.Clone();
            nfi.NumberGroupSeparator = group;
            nfi.NumberDecimalSeparator = dec;
            return 1234.5.ToString("N1", nfi);
        }
        string en = Format(",", "."), es = Format(".", ",");
        Verdict("5", culturesOk && en == "1,234.5" && es == "1.234,5", $"cultures en/es/pt-BR ok={culturesOk} format en={Quote(en)} es={Quote(es)}");
    }

    private void CheckFont()
    {
        var font = ThemeDB.FallbackFont;
        var missing = SpanishGlyphs.Where(c => !font.HasChar(c)).ToArray();
        Verdict("7", missing.Length == 0, $"font={font.GetFontName()} missing={Quote(new string(missing))}");
    }

    private async Task RunCapture(Ui ui)
    {
        string prefix = Arg("capture", "captura");
        foreach (var locale in new[] { "en", "es" })
        {
            await SwitchLocale(ui, locale);
            await Capture.SaveAfterFrames(this, $"{prefix}-{locale}.png");
            Log($"captured {prefix}-{locale}.png labelChars={ui.KeyLabel.GetTotalCharacterCount()}");
        }
    }

    private static string Quote(string s) => "\"" + s + "\"";
}
