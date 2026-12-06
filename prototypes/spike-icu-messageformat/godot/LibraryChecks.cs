// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿sirve MessageFormat 8.0.0 para ADR-0027? / Fecha: 2026-12-06
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Jeffijoe.MessageFormat;

namespace SpikeGodot;

/// <summary>Checks 1 (runtime info), 2, 3, 4, 5, 6 and 7 of the spike sheet. No Godot types here.</summary>
public sealed class LibraryChecks
{
    private readonly Action<string> _log;
    public bool AllPass { get; private set; } = true;

    public LibraryChecks(Action<string> log) => _log = log;

    private void Verdict(string id, bool pass, string detail)
    {
        if (!pass) AllPass = false;
        _log($"[{id}] {(pass ? "PASS" : "FAIL")} {detail}");
    }

    private static string Q(string? s) => s is null ? "null" : "\"" + s + "\"";

    // ADR-0027 D4: explicit culture per language, invariant number format with the language's separators.
    public static CultureInfo Explicit(string name, string group, string dec)
    {
        var c = new CultureInfo(name, useUserOverride: false);
        var nfi = (NumberFormatInfo)NumberFormatInfo.InvariantInfo.Clone();
        nfi.NumberGroupSeparator = group;
        nfi.NumberDecimalSeparator = dec;
        c.NumberFormat = nfi;
        return c;
    }

    private static readonly Dictionary<string, CultureInfo> Langs = new()
    {
        ["en"] = Explicit("en", ",", "."),
        ["es"] = Explicit("es", ".", ","),
        ["pt-BR"] = Explicit("pt-BR", ".", ","),
        ["pt-PT"] = Explicit("pt-PT", ".", ","),
        ["ru"] = Explicit("ru", ".", ","),
    };

    private static Dictionary<string, object?> A(params (string k, object? v)[] kv) => kv.ToDictionary(p => p.k, p => p.v);

    public sealed record Case(string Id, string Lang, string Pattern, Dictionary<string, object?> Args, string Expected);

    private const string PluralEn = "{n, plural, =0{no logs} one{{n, number} log} other{{n, number} logs}}";
    private const string PluralEs = "{n, plural, =0{ningún tronco} one{{n, number} tronco} other{{n, number} troncos}}";
    private const string SelectEn = "{sex, select, female{She rests} male{He rests} other{They rest}}";
    private const string SelectEs = "{sex, select, female{Ella descansa} male{Él descansa} other{Descansa}}";
    private const string LogsEs = "{n, plural, one{{n, number} tronco} other{{n, number} troncos}}";
    private const string SelectPluralEs = "{sex, select, female{Ella cargó " + LogsEs + "} male{Él cargó " + LogsEs + "} other{Cargó " + LogsEs + "}}";
    private const string WhoEn = "{sex, select, female{She} male{He} other{They}}";
    private const string PluralSelectEn = "{n, plural, one{" + WhoEn + " found {n, number} stone} other{" + WhoEn + " found {n, number} stones}}";
    public const string AllCategories = "{n, plural, zero{zero} one{one} two{two} few{few} many{many} other{other}}";

    // Expected outputs written before running (ICU semantics).
    public static readonly Case[] Supported =
    {
        new("var", "en", "{name} arrived", A(("name", "Ana")), "Ana arrived"),
        new("var", "es", "{name} llegó", A(("name", "Ana")), "Ana llegó"),
        new("number-double", "en", "{x, number} kg", A(("x", 1234.5)), "1,234.5 kg"),
        new("number-double", "es", "{x, number} kg", A(("x", 1234.5)), "1.234,5 kg"),
        new("number-decimal", "en", "{x, number} kg", A(("x", 1234.5m)), "1,234.5 kg"),
        new("number-decimal", "es", "{x, number} kg", A(("x", 1234.5m)), "1.234,5 kg"),
        new("number-int", "en", "{x, number}", A(("x", 1234567)), "1,234,567"),
        new("number-int", "es", "{x, number}", A(("x", 1234567)), "1.234.567"),
        new("number-integer", "en", "{x, number, integer}", A(("x", 12345)), "12,345"),
        new("number-integer", "es", "{x, number, integer}", A(("x", 12345)), "12.345"),
        new("plural=0", "en", PluralEn, A(("n", 0)), "no logs"),
        new("plural-one", "en", PluralEn, A(("n", 1)), "1 log"),
        new("plural-other", "en", PluralEn, A(("n", 2)), "2 logs"),
        new("plural-1000", "en", PluralEn, A(("n", 1000)), "1,000 logs"),
        new("plural=0", "es", PluralEs, A(("n", 0)), "ningún tronco"),
        new("plural-one", "es", PluralEs, A(("n", 1)), "1 tronco"),
        new("plural-other", "es", PluralEs, A(("n", 2)), "2 troncos"),
        new("plural-1000", "es", PluralEs, A(("n", 1000)), "1.000 troncos"),
        new("plural-decimal", "es", PluralEs, A(("n", 1m)), "1 tronco"),
        new("select-female", "en", SelectEn, A(("sex", "female")), "She rests"),
        new("select-male", "en", SelectEn, A(("sex", "male")), "He rests"),
        new("select-other", "en", SelectEn, A(("sex", "x")), "They rest"),
        new("select-female", "es", SelectEs, A(("sex", "female")), "Ella descansa"),
        new("select-male", "es", SelectEs, A(("sex", "male")), "Él descansa"),
        new("select-other", "es", SelectEs, A(("sex", "x")), "Descansa"),
        new("select>plural", "es", SelectPluralEs, A(("sex", "female"), ("n", 1)), "Ella cargó 1 tronco"),
        new("select>plural", "es", SelectPluralEs, A(("sex", "male"), ("n", 1500)), "Él cargó 1.500 troncos"),
        new("plural>select", "en", PluralSelectEn, A(("sex", "female"), ("n", 1)), "She found 1 stone"),
        new("plural>select", "en", PluralSelectEn, A(("sex", "x"), ("n", 3)), "They found 3 stones"),
        new("apos-double", "en", "{name}''s house", A(("name", "Ana")), "Ana's house"),
        new("apos-braces", "en", "It''s '{'literal'}' and {name}", A(("name", "Ana")), "It's {literal} and Ana"),
        new("apos-lone", "en", "Don't wait, {name}", A(("name", "Ana")), "Don't wait, Ana"),
        new("apos-in-plural", "es", "{n, plural, one{{n, number} d''un} other{{n, number} d''altres}}", A(("n", 1)), "1 d'un"),
        new("apos-pound", "en", "{n, plural, other{'#'{n, number}}}", A(("n", 7)), "#7"),
        new("names", "en", "{resource_id} x{count2}", A(("resource_id", "wood"), ("count2", 3)), "wood x3"),
    };

    public static readonly (string lang, int n, string expected)[] Categories =
    {
        ("en", 0, "other"), ("en", 1, "one"), ("en", 2, "other"),
        ("es", 0, "other"), ("es", 1, "one"), ("es", 2, "other"), ("es", 1_000_000, "many"), ("es", 2_000_000, "many"), ("es", 1_000_001, "other"),
        ("pt-BR", 0, "one"), ("pt-BR", 1, "one"), ("pt-BR", 2, "other"), ("pt-BR", 1_000_000, "many"),
        ("pt-PT", 0, "other"), ("pt-PT", 1, "one"),
        ("ru", 1, "one"), ("ru", 2, "few"), ("ru", 5, "many"), ("ru", 11, "many"), ("ru", 21, "one"), ("ru", 22, "few"),
    };

    private static string Compose(MessageFormatter f, string pattern, Dictionary<string, object?> args, CultureInfo c) =>
        f.FormatMessage(pattern, args, c);

    private static string TryCompose(MessageFormatter f, string pattern, Dictionary<string, object?> args, CultureInfo c)
    {
        try { return Compose(f, pattern, args, c); }
        catch (Exception e) { return $"<{e.GetType().FullName}: {e.Message}>"; }
    }

    public void LogRuntime()
    {
        var asm = typeof(MessageFormatter).Assembly;
        string info = asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "?";
        string tfm = asm.GetCustomAttribute<System.Runtime.Versioning.TargetFrameworkAttribute>()?.FrameworkName ?? "?";
        _log($"[1] info library={asm.GetName().Name} version={asm.GetName().Version} informational={info} tfm={tfm} location={Q(asm.Location)}");
        _log($"[1] info runtime={System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription} os={System.Runtime.InteropServices.RuntimeInformation.OSDescription} cores={Environment.ProcessorCount} cpu={Q(Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER"))} machineCulture={CultureInfo.CurrentCulture.Name} machineUICulture={CultureInfo.CurrentUICulture.Name}");
    }

    public void CheckSupported()
    {
        var f = new MessageFormatter(useCache: true);
        foreach (var c in Supported)
        {
            string got = TryCompose(f, c.Pattern, c.Args, Langs[c.Lang]);
            Verdict($"2 {c.Lang} {c.Id}", got == c.Expected, $"got={Q(got)} expected={Q(c.Expected)}");
        }
    }

    public void CheckCategories()
    {
        var f = new MessageFormatter(useCache: true);
        foreach (var (lang, n, expected) in Categories)
        {
            string got = TryCompose(f, AllCategories, A(("n", n)), Langs[lang]);
            Verdict($"3 {lang} {n}", got == expected, $"got={Q(got)} expected={Q(expected)}");
        }
        foreach (var n in new[] { 0, 1, 2 })
            _log($"[3] NOTED invariant(root) n={n} -> {Q(TryCompose(f, AllCategories, A(("n", n)), CultureInfo.InvariantCulture))}");
        foreach (var name in new[] { "pt_BR", "tlh", "es-419", "es-MX" })
        {
            string got;
            try { got = TryCompose(f, AllCategories, A(("n", 1_000_000)), new CultureInfo(name)); }
            catch (Exception e) { got = $"<culture: {e.GetType().Name}>"; }
            _log($"[3] NOTED culture {name} n=1000000 -> {Q(got)}");
        }
    }

    public void CheckPound()
    {
        var f = new MessageFormatter(useCache: true);
        var saved = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        var outputs = new Dictionary<string, string>();
        foreach (var machine in new[] { "en-US", "es-ES", "de-DE", "fr-FR" })
        {
            CultureInfo.CurrentCulture = new CultureInfo(machine);
            foreach (object n in new object[] { 1234.5, 1234 })
            {
                string got = TryCompose(f, "{n, plural, other{# u}}", A(("n", n)), Langs["en"]);
                outputs[$"{machine}/{n.GetType().Name}"] = got;
                _log($"[4] machine={machine} n={n.GetType().Name}:{((IFormattable)n).ToString(null, CultureInfo.InvariantCulture)} lang=en -> {Q(got)}");
            }
        }
        (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = saved;
        bool doubleVaries = outputs.Where(kv => kv.Key.EndsWith("Double")).Select(kv => kv.Value).Distinct().Count() > 1;
        bool intVaries = outputs.Where(kv => kv.Key.EndsWith("Int32")).Select(kv => kv.Value).Distinct().Count() > 1;
        _log($"[4] {(doubleVaries ? "CONFIRMED" : "REFUTED")} '#' with a double follows the machine culture: {doubleVaries}; with an int varies: {intVaries}");
    }

    public static readonly (string id, string pattern, Dictionary<string, object?> args)[] Invalid =
    {
        ("missing-param", "{name} arrived", A()),
        ("date", "{d, date}", A(("d", new DateTime(2026, 1, 2)))),
        ("time", "{d, time}", A(("d", new DateTime(2026, 1, 2, 13, 5, 0)))),
        ("selectordinal", "{n, selectordinal, one{#st} two{#nd} few{#rd} other{#th}}", A(("n", 2))),
        ("offset", "{n, plural, offset:1 =0{nobody} one{you} other{you and {n, number} more}}", A(("n", 3))),
        ("plural-no-other-match", "{n, plural, one{one log}}", A(("n", 1))),
        ("plural-no-other-nomatch", "{n, plural, one{one log}}", A(("n", 2))),
        ("select-no-other-nomatch", "{sex, select, female{She}}", A(("sex", "x"))),
        ("unbalanced", "{n, plural, one{x} other{y}", A(("n", 1))),
        ("unknown-type", "{x, foo}", A(("x", 1))),
        ("number-bogus", "{x, number, bogus}", A(("x", 1))),
        ("number-percent", "{x, number, percent}", A(("x", 0.5))),
        ("number-currency", "{x, number, currency}", A(("x", 3))),
        ("plural-string-arg", PluralEn, A(("n", "abc"))),
        ("pound", "{n, plural, one{# log} other{# logs}}", A(("n", 2))),
        ("pound-nested-plural", "{sex, select, female{{n, plural, one{# x} other{# y}}} other{z}}", A(("sex", "female"), ("n", 2))),
        ("pound-in-select-in-plural", "{n, plural, one{{sex, select, female{# a} other{b}}} other{c}}", A(("sex", "female"), ("n", 1))),
        ("bad-name", "{Name} arrived", A(("Name", "Ana"))),
        ("bad-plural-key", "{n, plural, onee{x} other{y}}", A(("n", 1))),
        ("plural-key-fraction", "{n, plural, =1.5{x} other{y}}", A(("n", 1))),
    };

    public void CheckErrors()
    {
        var f = new MessageFormatter(useCache: true);
        foreach (var (id, pattern, args) in Invalid)
            _log($"[5a] {id} compose(en) -> {Q(TryCompose(f, pattern, args, Langs["en"]))}");
        string missing = TryCompose(f, "{name} arrived", A(), Langs["en"]);
        Verdict("5a missing-param", missing.StartsWith("<Jeffijoe.MessageFormat"), $"-> {Q(missing)}");

        var v = new PatternValidator();
        bool ok = true;
        // Argument errors (not pattern errors) are out of the validator's reach: missing-param, plural-string-arg.
        foreach (var (id, pattern, _) in Invalid.Where(i => i.id is not ("missing-param" or "plural-string-arg")))
        {
            var errors = v.Validate(pattern);
            ok &= errors.Count > 0;
            _log($"[5b] invalid {id}: {(errors.Count > 0 ? "rejected" : "ACCEPTED (wrong)")} {string.Join(" | ", errors)}");
        }
        foreach (var pattern in Supported.Select(c => c.Pattern).Append(AllCategories).Append(BenchPattern).Distinct())
        {
            var errors = v.Validate(pattern);
            ok &= errors.Count == 0;
            if (errors.Count > 0) _log($"[5b] valid REJECTED (wrong) {Q(pattern)}: {string.Join(" | ", errors)}");
        }
        Verdict("5b validator", ok, "rejects every invalid pattern and accepts every valid one (public API + BaseFormatter subclass)");
    }

    public void CheckMachineIndependence()
    {
        var saved = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        var hashes = new Dictionary<string, string>();
        foreach (var machine in new[] { "", "en-US", "es-ES", "de-DE", "fr-FR", "tr-TR", "ar-SA" })
        {
            var mc = new CultureInfo(machine);
            CultureInfo.CurrentCulture = mc;
            CultureInfo.CurrentUICulture = mc;
            var f = new MessageFormatter(useCache: true);
            var sb = new StringBuilder();
            foreach (var c in Supported) sb.Append(TryCompose(f, c.Pattern, c.Args, Langs[c.Lang])).Append('\n');
            foreach (var (lang, n, _) in Categories) sb.Append(TryCompose(f, AllCategories, A(("n", n)), Langs[lang])).Append('\n');
            sb.Append(TryCompose(f, BenchPattern, A(("sex", "male"), ("n", 1234), ("w", 1234.5m)), Langs["es"])).Append('\n');
            hashes[machine == "" ? "invariant" : machine] = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString())));
        }
        (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = saved;
        foreach (var kv in hashes) _log($"[7] machine={kv.Key} sha256={kv.Value}");
        Verdict("7", hashes.Values.Distinct().Count() == 1, $"same output under {hashes.Count} machine cultures");
    }

    public const string BenchPattern = "{sex, select, female{Ella cargó} male{Él cargó} other{Cargó}} {n, plural, =0{ningún tronco} one{{n, number} tronco} other{{n, number} troncos}} ({w, number} kg)";

    public void Bench(int warmup, int phrases, int passes)
    {
        string[] sexes = { "female", "male", "x" };
        var culture = Langs["es"];
        long sink = 0;
        void Run(MessageFormatter f, int count)
        {
            for (int i = 0; i < count; i++)
            {
                int n = i % 1000;
                var args = new Dictionary<string, object?> { ["sex"] = sexes[i % 3], ["n"] = n, ["w"] = n * 0.5m };
                sink += f.FormatMessage(BenchPattern, args, culture).Length;
            }
        }
        _log($"[6] sample={Q(new MessageFormatter().FormatMessage(BenchPattern, A(("sex", "male"), ("n", 1234), ("w", 617m)), culture))}");
        foreach (bool cache in new[] { true, false })
        {
            var f = new MessageFormatter(useCache: cache);
            Run(f, warmup);
            var us = new List<double>();
            var bytes = new List<double>();
            for (int p = 0; p < passes; p++)
            {
                GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                long a0 = GC.GetAllocatedBytesForCurrentThread();
                var sw = Stopwatch.StartNew();
                Run(f, phrases);
                sw.Stop();
                long a1 = GC.GetAllocatedBytesForCurrentThread();
                us.Add(sw.Elapsed.TotalMicroseconds / phrases);
                bytes.Add((double)(a1 - a0) / phrases);
                _log($"[6] cache={cache} pass={p + 1} phrases={phrases} total_ms={sw.Elapsed.TotalMilliseconds:F1} us_per_phrase={us[^1]:F3} bytes_per_phrase={bytes[^1]:F0}");
            }
            us.Sort();
            double median = us[us.Count / 2];
            string summary = $"cache={cache} median_us={median:F3} max_us={us[^1]:F3} median_bytes={bytes.OrderBy(b => b).ElementAt(bytes.Count / 2):F0}";
            if (cache) Verdict("6", median <= 20.0, summary + " (criterion <= 20 us)");
            else _log($"[6] DATA {summary}");
        }
        _log($"[6] sink={sink}");
    }
}
