// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-9 ¿cuánto ocupa y tarda guardar una partida de 4 y 8 km y qué parte del terreno se guarda como diferencias? / Fecha: 2026-12-01
// Closed list of the ficha: G1 secciones, G2/G3 guardar, G4 fondo, G5 det (G6 = peak working set in every command).
using System.Diagnostics;

namespace Base;

public static class Experimentos
{
    static double Ms(long t0) => Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
    static string F(double v, string f = "0.0") => Registro.F(v, f);
    static string MB(long b) => Registro.F(b / 1048576.0, "0.00");
    static long Pico() => Process.GetCurrentProcess().PeakWorkingSet64;
    static readonly HashSet<string> Rejillas = ["agua", "humedad", "suelo", "zonas", "rejilla"];

    static (Valle v, Estado e) Construir(Args a, Registro log, double? frac = null, long? plantas = null)
    {
        double size = a.Dbl("size", 4000);
        var cab = new Cabecera { TamanoMapaM = size };
        var t0 = Stopwatch.GetTimestamp(); var v = Generador.Regenerar(cab); double gen = Ms(t0);
        t0 = Stopwatch.GetTimestamp();
        var e = Sintetico.Construir(v, size, plantas ?? (long)a.Dbl("plantas", 1e6), frac ?? a.Dbl("editados", 0.05));
        log.Line($"# estado size={size} plantas={e.PlId.Length} editados={e.Editado.Count(x => x)}/{e.NC} gen_ms={F(gen)} sintetico_ms={F(Ms(t0))} pila={e.PilaCelda.Count} subidas={e.SubCelda.Count} canales={e.CanCara.Count}");
        return (v, e);
    }

    static Estado Reconstruir(Valle v, Args a, double frac) => Sintetico.Construir(v, a.Dbl("size", 4000), (long)a.Dbl("plantas", 1e6), frac);

    static string Tmp(string name) { Directory.CreateDirectory("tmp"); return Path.Combine("tmp", name); }

    // ---------------- G1: size and compression per section ----------------
    public static void Secciones(Args a, Registro log)
    {
        int reps = a.Int("reps", 3);
        var fracs = a.Str("fracs", "0,0.05,0.25").Split(',').Select(s => double.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        var (v, e) = Construir(a, log, 0.05, 1_000_000);
        // systems other than the grid and plants: once, at 5 %
        foreach (var s in Canon.Secciones(e, ModoTerreno.A, Environment.ProcessorCount))
            if (s.Nombre != "rejilla" && s.Nombre != "plantas") Medir(log, $"5%", s, reps);
        foreach (double f in fracs)
        {
            var ef = Reconstruir(v, a, f);
            foreach (var m in new[] { ModoTerreno.A, ModoTerreno.B, ModoTerreno.C })
            {
                if (m == ModoTerreno.A && f != 0.05) continue; // T-A does not depend on the edited share
                var w = new CanonWriter(); Canon.Escribir(ef, "rejilla", m, w);
                Medir(log, $"{f * 100:0}%-T-{m}", new Seccion("rejilla", w.Buf, w.Len), reps);
            }
        }
        foreach (long np in new long[] { 1_000_000, 10_000_000 })
        {
            e = Sintetico.Construir(v, a.Dbl("size", 4000), np, 0.05);
            var w = new CanonWriter(); Canon.Escribir(e, "plantas", ModoTerreno.A, w);
            Medir(log, $"{np:0}", new Seccion("plantas", w.Buf, w.Len), reps);
            e = null!; GC.Collect();
        }
        log.Line($"peak_working_set_mb={Pico() / 1048576}");
    }

    static void Medir(Registro log, string tag, Seccion s, int reps)
    {
        var codecs = new List<(Codec c, bool f)> { (Codec.C0, false), (Codec.C1, false), (Codec.C2, false), (Codec.C3, false), (Codec.C4, false) };
        if (Rejillas.Contains(s.Nombre)) { codecs.Add((Codec.C1, true)); codecs.Add((Codec.C3, true)); }
        foreach (var (c, f) in codecs)
        {
            long comp = 0; var tc = new List<double>(); var td = new List<double>(); List<byte[]> blocks = new();
            for (int r = 0; r < reps; r++)
            {
                blocks.Clear(); var t0 = Stopwatch.GetTimestamp();
                for (int off = 0; off < s.Len; off += Compresion.Bloque)
                {
                    var raw = s.Datos.AsSpan(off, Math.Min(Compresion.Bloque, s.Len - off));
                    blocks.Add(Compresion.Comprimir(f ? Compresion.Filtrar(raw) : raw, c));
                }
                tc.Add(Ms(t0)); comp = blocks.Sum(b => (long)b.Length);
                var dst = new byte[Compresion.Bloque]; t0 = Stopwatch.GetTimestamp(); int i = 0;
                for (int off = 0; off < s.Len; off += Compresion.Bloque, i++)
                {
                    int len = Math.Min(Compresion.Bloque, s.Len - off); var span = dst.AsSpan(0, len);
                    Compresion.Descomprimir(blocks[i], 0, blocks[i].Length, span, c); if (f) Compresion.Desfiltrar(span);
                }
                td.Add(Ms(t0));
            }
            log.Line($"G1 escala={tag} seccion={s.Nombre} codec={Compresion.Nombre[(int)c]}{(f ? "+F" : "")} crudo_mb={MB(s.Len)} comp_mb={MB(comp)} ratio={F((double)s.Len / Math.Max(1, comp), "0.00")} comp_ms_med={F(Banco.Mediana(tc))} comp_ms_max={F(tc.Max())} desc_ms_med={F(Banco.Mediana(td))} desc_ms_max={F(td.Max())}");
        }
    }

    // ---------------- G2/G3: end-to-end save and load ----------------
    public static void Guardar(Args a, Registro log)
    {
        int reps = a.Int("reps", 3), warm = a.Int("warm", 1), hg = a.Int("hilos-guardar", 4), hl = Environment.ProcessorCount;
        var modos = a.Str("modos", "B,C").Split(',').Select(Enum.Parse<ModoTerreno>).ToArray();
        var codecs = a.Str("codecs", "C0,C1").Split(',').Select(Enum.Parse<Codec>).ToArray();
        var (_, e) = Construir(a, log);
        var hash0 = Canon.Hash(e, hl).total;
        string tag = $"size={a.Dbl("size", 4000)} plantas={e.PlId.Length} editados={F(a.Dbl("editados", 0.05) * 100, "0")}%";
        foreach (var m in modos)
            foreach (var c in codecs)
            {
                var save = new Dictionary<string, List<double>>(); var load = new Dictionary<string, List<double>>(); long disco = 0, crudo = 0; bool ok = true;
                string ruta = Tmp($"g2-{m}-{c}.sav");
                for (int r = -warm; r < reps; r++)
                {
                    var t0 = Stopwatch.GetTimestamp();
                    var secs = Canon.Secciones(e, m, hl); double ser = Ms(t0);
                    var res = Archivo.Guardar(secs, c, _ => false, hg, ruta);
                    double tot = Ms(t0); secs = null!;
                    var fl = new Dictionary<string, double>(); t0 = Stopwatch.GetTimestamp();
                    var raw = Archivo.Leer(ruta, hl, fl); var e2 = Canon.Leer(raw, fl); double ltot = Ms(t0);
                    if (r == reps - 1) ok = Canon.Hash(e2, hl).total == hash0;
                    raw = null!; e2 = null!; GC.Collect();
                    if (r < 0) continue;
                    Add(save, "serializar", ser); Add(save, "comprimir", res.MsComprimir); Add(save, "escribir", res.MsEscribir); Add(save, "total", tot);
                    foreach (var kv in fl) Add(load, kv.Key, kv.Value); Add(load, "total", ltot);
                    disco = res.BytesDisco; crudo = res.BytesCrudos;
                }
                File.Delete(ruta);
                log.Line($"G2 {tag} modo=T-{m} codec={Compresion.Nombre[(int)c]} crudo_mb={MB(crudo)} disco_mb={MB(disco)} " + Fmt(save) + $" hilos_comp={hg}");
                log.Line($"G3 {tag} modo=T-{m} codec={Compresion.Nombre[(int)c]} " + Fmt(load) + $" hash_igual={(ok ? "si" : "NO")}");
            }
        log.Line($"G6 {tag} peak_working_set_mb={Pico() / 1048576}");
    }

    static void Add(Dictionary<string, List<double>> d, string k, double v) { if (!d.TryGetValue(k, out var l)) d[k] = l = new(); l.Add(v); }
    static string Fmt(Dictionary<string, List<double>> d) => string.Join(" ", d.Select(kv => $"{kv.Key}_ms={F(Banco.Mediana(kv.Value))}/{F(kv.Value.Max())}"));

    // ---------------- G4: background save ----------------
    public static void Fondo(Args a, Registro log)
    {
        int reps = a.Int("reps", 3), hg = a.Int("hilos-guardar", 4), hs = a.Int("hilos-sim", Environment.ProcessorCount - 4), hl = Environment.ProcessorCount;
        var m = Enum.Parse<ModoTerreno>(a.Str("modo", "C")); var c = Enum.Parse<Codec>(a.Str("codec", "C1"));
        var (_, e) = Construir(a, log);
        for (int i = 0; i < 3; i++) PasoSintetico.Paso(e, hs); // warm-up
        var basal = new List<double>();
        for (int i = 0; i < a.Int("pasos-base", 20); i++) { var t0 = Stopwatch.GetTimestamp(); PasoSintetico.Paso(e, hs); basal.Add(Ms(t0)); }
        log.Line($"G4 paso_basal_ms med={F(Banco.Mediana(basal), "0.00")} max={F(basal.Max(), "0.00")} hilos_sim={hs}");
        string ruta = Tmp("g4.sav"); var p1 = new List<double>(); var p2 = new List<double>(); var dur = new List<double>(); var during = new List<double>(); int pasosDurante = 0; bool ok = true;
        for (int r = 0; r < reps; r++)
        {
            // G-1 freeze: everything on the simulation thread
            var t0 = Stopwatch.GetTimestamp();
            Archivo.Guardar(Canon.Secciones(e, m, hl), c, _ => false, hg, ruta); p1.Add(Ms(t0));
            PasoSintetico.Paso(e, hs);
            // G-2 copy at the frontier (canonical serialization = the copy), then compress and write in the background
            ulong hFrontera = Canon.Hash(e, hl).total;
            t0 = Stopwatch.GetTimestamp();
            var secs = Canon.Secciones(e, m, hl); p2.Add(Ms(t0));
            var tb = Stopwatch.GetTimestamp();
            var job = Task.Run(() => Archivo.Guardar(secs, c, _ => false, hg, ruta));
            while (!job.IsCompleted) { var ts = Stopwatch.GetTimestamp(); PasoSintetico.Paso(e, hs); during.Add(Ms(ts)); pasosDurante++; }
            job.Wait(); dur.Add(Ms(tb));
            var fl = new Dictionary<string, double>();
            var e2 = Canon.Leer(Archivo.Leer(ruta, hl, fl), fl);
            ok &= Canon.Hash(e2, hl).total == hFrontera; e2 = null!; GC.Collect();
        }
        File.Delete(ruta);
        double frena = Banco.Mediana(during) / Banco.Mediana(basal) - 1;
        log.Line($"G4 size={a.Dbl("size", 4000)} plantas={e.PlId.Length} modo=T-{m} codec={Compresion.Nombre[(int)c]} congelar_parada_ms med={F(Banco.Mediana(p1))} max={F(p1.Max())} | copia_parada_ms med={F(Banco.Mediana(p2))} max={F(p2.Max())} segundo_plano_ms med={F(Banco.Mediana(dur))} max={F(dur.Max())} pasos_durante={pasosDurante} paso_durante_ms med={F(Banco.Mediana(during), "0.00")} max={F(during.DefaultIfEmpty(0).Max(), "0.00")} frenada_pct={F(frena * 100)} hash_cargado_igual_frontera={(ok ? "si" : "NO")}");
        log.Line($"G6 G4 size={a.Dbl("size", 4000)} peak_working_set_mb={Pico() / 1048576}");
    }

    // ---------------- G5: determinism ----------------
    public static void Det(Args a, Registro log)
    {
        int n = a.Int("pasos", 20), hl = Environment.ProcessorCount;
        var modos = a.Str("modos", "A,B,C").Split(',').Select(Enum.Parse<ModoTerreno>).ToArray();
        var codecs = a.Str("codecs", "C0,C1").Split(',').Select(Enum.Parse<Codec>).ToArray();
        double frac = a.Dbl("editados", 0.05);
        var (v, e) = Construir(a, log);
        long vol0 = e.V.Sum(x => (long)x); ulong h0 = Canon.Hash(e, hl).total;
        for (int i = 0; i < n; i++) PasoSintetico.Paso(e, hl);
        var (hFull, partsFull) = Canon.Hash(e, hl);
        long vol1 = e.V.Sum(x => (long)x);
        log.Line($"G5 control volumen_agua_igual={(vol0 == vol1 ? "si" : "NO")} ({vol0}) hash_cambia_con_los_pasos={(h0 != hFull ? "si" : "NO")}");
        bool all = true;
        if (a.Flag("control"))
        {
            // negative control: a remainder "forgotten" by the loader must break continuity
            var em = Reconstruir(v, a, frac); for (int i = 0; i < n / 2; i++) PasoSintetico.Paso(em, hl);
            string rc = Tmp("detc.sav"); Archivo.Guardar(Canon.Secciones(em, ModoTerreno.C, hl), Codec.C1, _ => false, 4, rc);
            var fl = new Dictionary<string, double>(); var el = Canon.Leer(Archivo.Leer(rc, hl, fl), fl); el.AcumResto[0] = (el.AcumResto[0] + 1) % 240;
            for (int i = 0; i < n - n / 2; i++) PasoSintetico.Paso(el, hl);
            bool detecta = Canon.Hash(el, hl).total != hFull; File.Delete(rc);
            log.Line($"G5 control_negativo resto_olvidado_detectado={(detecta ? "si" : "NO")}");
        }
        if (a.Flag("hilos1"))
        {
            var e1 = Reconstruir(v, a, frac); for (int i = 0; i < n; i++) PasoSintetico.Paso(e1, 1);
            bool same = Canon.Hash(e1, hl).total == hFull; all &= same; e1 = null!;
            log.Line($"G5 {n}_pasos_1_hilo_igual_{hl}_hilos={(same ? "si" : "NO")} hash={hFull:x16}");
        }
        foreach (var m in modos)
            foreach (var c in codecs)
            {
                var em = Reconstruir(v, a, frac); for (int i = 0; i < n / 2; i++) PasoSintetico.Paso(em, hl);
                ulong hF = Canon.Hash(em, hl).total; string r1 = Tmp("det1.sav"), r2 = Tmp("det2.sav");
                Archivo.Guardar(Canon.Secciones(em, m, hl), c, _ => false, 4, r1);
                Archivo.Guardar(Canon.Secciones(em, m, hl), c, _ => false, 4, r2);
                bool bytes = File.ReadAllBytes(r1).AsSpan().SequenceEqual(File.ReadAllBytes(r2));
                var fl = new Dictionary<string, double>(); var el = Canon.Leer(Archivo.Leer(r1, hl, fl), fl);
                var (hL, partsL) = Canon.Hash(el, hl);
                for (int i = 0; i < n - n / 2; i++) PasoSintetico.Paso(el, hl);
                var (h2, parts2) = Canon.Hash(el, hl);
                bool okL = hL == hF, ok2 = h2 == hFull; all &= bytes && okL && ok2;
                string diff = ok2 ? "" : " distintos=" + string.Join(",", parts2.Where(kv => partsFull[kv.Key] != kv.Value).Select(kv => kv.Key));
                log.Line($"G5 modo=T-{m} codec={Compresion.Nombre[(int)c]} mismos_bytes={(bytes ? "si" : "NO")} cargado_igual_frontera={(okL ? "si" : "NO")} continuidad_{n / 2}+guardar+cargar+{n - n / 2}_igual_{n}={(ok2 ? "si" : "NO")} hash={h2:x16}{diff}");
                File.Delete(r1); File.Delete(r2); em = null!; el = null!; GC.Collect();
            }
        // background save while the simulation keeps going
        {
            var m = modos[^1]; var c = codecs[^1];
            var eb = Reconstruir(v, a, frac); for (int i = 0; i < n / 2; i++) PasoSintetico.Paso(eb, hl);
            ulong hF = Canon.Hash(eb, hl).total; string rb = Tmp("detb.sav");
            var secs = Canon.Secciones(eb, m, hl);
            var job = Task.Run(() => Archivo.Guardar(secs, c, _ => false, 4, rb));
            for (int i = 0; i < n - n / 2; i++) PasoSintetico.Paso(eb, Math.Max(1, hl - 4));
            job.Wait();
            bool cont = Canon.Hash(eb, hl).total == hFull;
            var fl = new Dictionary<string, double>(); bool okB = Canon.Hash(Canon.Leer(Archivo.Leer(rb, hl, fl), fl), hl).total == hF;
            all &= cont && okB; File.Delete(rb);
            log.Line($"G5 segundo_plano modo=T-{m} codec={Compresion.Nombre[(int)c]} archivo_igual_frontera={(okB ? "si" : "NO")} simulacion_sigue_igual={(cont ? "si" : "NO")}");
        }
        log.Line($"G5 resumen todo_igual={(all ? "si" : "NO")} peak_working_set_mb={Pico() / 1048576}");
    }
}
