// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿sirve MessageFormat 8.0.0 para ADR-0027? (y check 9: RemoveTranslation) / Fecha: 2026-12-06
using Godot;

namespace SpikeGodot;

/// <summary>
/// User args after "--" are key=value:
///   mode=checks|bench  out=&lt;abs log path&gt;  phrases=100000  warmup=10000  passes=3
/// checks: checks 1 (runtime info), 2, 3, 4, 5, 7 (LibraryChecks) and 9 (Godot); exit code 0 only if every criterion is PASS.
/// bench: check 6.
/// </summary>
public partial class Main : Control
{
    private const string RecomposeKey = "ui.spike.recompose";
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
        Log($"# godot={Engine.GetVersionInfo()["string"]} exported={OS.HasFeature("template")} editor={OS.HasFeature("editor")} cpu={OS.GetProcessorName()} dotnet={System.Environment.Version} args={string.Join(' ', Args.Select(kv => kv.Key + '=' + kv.Value))}");

        var lib = new LibraryChecks(Log);
        lib.LogRuntime();
        if (Arg("mode", "checks") == "bench")
        {
            lib.Bench(int.Parse(Arg("warmup", "10000")), int.Parse(Arg("phrases", "100000")), int.Parse(Arg("passes", "3")));
        }
        else
        {
            lib.CheckSupported();
            lib.CheckCategories();
            lib.CheckPound();
            lib.CheckErrors();
            lib.CheckMachineIndependence();
            await CheckRecompose();
        }
        _allPass &= lib.AllPass;
        Log($"# end allPass={_allPass}");
        _out?.Dispose();
        GetTree().Quit(_allPass ? 0 : 1);
    }

    private async Task Frames(int n)
    {
        for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    private static Translation Make(string text)
    {
        var t = new Translation { Locale = "es" };
        t.AddMessage(RecomposeKey, text);
        return t;
    }

    private string Seen(Label l) => $"Tr={Tr(RecomposeKey)} labelChars={l.GetTotalCharacterCount()}";

    // Check 9: does a keyed Label follow RemoveTranslation + AddTranslation without reloading the scene?
    private async Task CheckRecompose()
    {
        const string first = "Primero", second = "Segundo texto", recomposed = "Tercero, recompuesto";
        // The label enters the tree after its translation and locale exist, so it starts showing the first text.
        string localeBefore = TranslationServer.GetLocale();
        var t1 = Make(first);
        TranslationServer.AddTranslation(t1);
        TranslationServer.SetLocale("es");
        var label = new Label { Text = RecomposeKey };
        AddChild(label);
        await Frames(2);
        Log($"[9] start localeBefore={localeBefore} locale={TranslationServer.GetLocale()} {Seen(label)} expectedChars={first.Length}");

        var t2 = Make(second);
        TranslationServer.AddTranslation(t2);
        await Frames(2);
        string winner = Tr(RecomposeKey) == first ? "first added" : Tr(RecomposeKey) == second ? "last added" : "other";
        Log($"[9a] NOTED second Translation added without removing the first: {Seen(label)} -> {winner} wins");

        TranslationServer.RemoveTranslation(t1);
        TranslationServer.RemoveTranslation(t2);
        TranslationServer.AddTranslation(Make(recomposed));
        await Frames(2);
        bool refreshed = label.GetTotalCharacterCount() == recomposed.Length;
        bool trOk = Tr(RecomposeKey) == recomposed;
        Verdict("9b", refreshed && trOk, $"after RemoveTranslation x2 + AddTranslation: {Seen(label)} expectedChars={recomposed.Length}");
        if (refreshed) return;

        TranslationServer.SetLocale("es");
        await Frames(2);
        refreshed = label.GetTotalCharacterCount() == recomposed.Length;
        Log($"[9c] SetLocale(same locale): {Seen(label)} refreshed={refreshed}");
        if (refreshed) return;

        GetTree().Root.PropagateNotification((int)NotificationTranslationChanged);
        await Frames(2);
        Log($"[9d] PropagateNotification(TRANSLATION_CHANGED): {Seen(label)} refreshed={label.GetTotalCharacterCount() == recomposed.Length}");
    }
}
