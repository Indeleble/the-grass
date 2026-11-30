// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-2 y SP-3 (bucle, coste por paso, almacenamiento de entidades) / Fecha: 2026-11-30
using System.Diagnostics;
using System.Globalization;

namespace Base;

public static class Experiments
{
    private static string F(double v, string fmt = "0.000") => v.ToString(fmt, CultureInfo.InvariantCulture);
    private static readonly double[] Speeds = [0.1, 0.25, 1, 5, 50];

    public static P LoadParams(Args a) => Json.Load<P>(Json.Path_(a, "params", "params.json"));

    private static double Pct(List<double> v, double q)
    {
        if (v.Count == 0) return 0;
        var s = v.OrderBy(x => x).ToList();
        return s[Math.Min(s.Count - 1, (int)Math.Ceiling(q * s.Count) - 1 < 0 ? 0 : (int)Math.Ceiling(q * s.Count) - 1)];
    }

    /// <summary>M1–M4, M8: a synthetic colony; every step timed; daily close by part; frame model at each speed.</summary>
    public static void Partida(Args a, Registro log)
    {
        var p = LoadParams(a);
        string opt = a.Str("opt", "S");
        int colonos = a.Int("colonos", 500), plantas = a.Int("plantas", 100_000), threads = a.Int("threads", 1);
        long paso = a.Int("paso", 60);
        int warm = a.Int("dias-cal", 1), days = a.Int("dias", 2);
        double budget = a.Dbl("presupuesto-ms", 6.7);
        if (!XxHash.SelfTest()) { log.Line("XXH64 SELF-TEST FAILED"); return; }

        long t0 = Stopwatch.GetTimestamp();
        var sim = new Sim(p, opt, colonos, paso, threads, a.Flag("credito"), a.Flag("naive"));
        sim.Populate(colonos, plantas);
        double popMs = Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
        for (int d = 0; d < warm; d++) while (!sim.Step()) { }
        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        long mem0 = GC.GetTotalMemory(true);

        var stepUs = new List<double>(); var totalMs = new List<double>(); var dailies = new List<DailyTimes>();
        int gc0 = GC.CollectionCount(0), gc2 = GC.CollectionCount(2);
        for (int d = 0; d < days; d++)
        {
            bool closed;
            do
            {
                long s0 = Stopwatch.GetTimestamp();
                closed = sim.Step();
                double ms = Stopwatch.GetElapsedTime(s0).TotalMilliseconds;
                double daily = closed ? sim.LastDaily!.Total : 0;
                if (closed) dailies.Add(sim.LastDaily!);
                stepUs.Add((ms - daily) * 1000.0);
                totalMs.Add(ms);
            } while (!closed);
        }
        int gcs0 = GC.CollectionCount(0) - gc0, gcs2 = GC.CollectionCount(2) - gc2;
        long mem1 = GC.GetTotalMemory(false);
        long ws = Process.GetCurrentProcess().WorkingSet64;

        log.Line($"opt={opt} colonos={colonos} plantas_ini={plantas} plantas_fin={sim.W.PlantCount} montones={sim.W.PileCount} paso_s={paso} pasos_dia={sim.StepsPerDay} threads={threads} credito={a.Flag("credito")} naive={a.Flag("naive")} poblar_ms={F(popMs, "0")}");
        double stepMed = Banco.Mediana(stepUs), stepP99 = Pct(stepUs, 0.99), stepMax = stepUs.Max();
        log.Line($"paso_us: mediana={F(stepMed, "0.0")} p99={F(stepP99, "0.0")} max={F(stepMax, "0.0")} n={stepUs.Count} gc0={gcs0} gc2={gcs2}");
        string Part(Func<DailyTimes, double> f) { var v = dailies.Select(f).ToList(); return $"{F(Banco.Mediana(v), "0.00")}/{F(v.Max(), "0.00")}"; }
        log.Line($"cierre_ms (mediana/max de {dailies.Count}): total={Part(x => x.Total)} plantas={Part(x => x.Plants)} montones={Part(x => x.Piles)} colonos={Part(x => x.Colonos)} suelo={Part(x => x.Soil)} clima={Part(x => x.Climate)}");
        log.Line($"memoria: gestionada_mb={F(mem1 / 1048576.0, "0")} (tras calentar {F(mem0 / 1048576.0, "0")}) working_set_mb={F(ws / 1048576.0, "0")}");

        double sumMs = totalMs.Sum(), gameS = totalMs.Count * (double)paso;
        double costPerGameS = sumMs / gameS, stepsOnlyPerGameS = stepUs.Sum() / 1000.0 / gameS;
        double realPerGame = 86400.0 / p.dia_real_s; // game seconds per real second at 1x
        foreach (double sp in Speeds)
        {
            double spf = realPerGame * sp / paso / p.fps;
            var frames = new List<double>(); var framesNoClose = new List<double>();
            double acc = 0; int idx = 0; double closeFrame = 0;
            while (idx < totalMs.Count)
            {
                acc += spf; int take = (int)Math.Floor(acc); acc -= take;
                double fm = 0; bool hasClose = false;
                for (int j = 0; j < take && idx < totalMs.Count; j++, idx++) { fm += totalMs[idx]; if ((idx + 1) % sim.StepsPerDay == 0) hasClose = true; }
                frames.Add(fm);
                if (hasClose) closeFrame = Math.Max(closeFrame, fm); else framesNoClose.Add(fm);
            }
            double realS = totalMs.Count / (realPerGame * sp / paso);
            log.Line($"fotograma {sp}x: pasos_por_fotograma={F(spf, "0.000")} p50_ms={F(Pct(frames, 0.5))} p99_sin_cierre_ms={F(Pct(framesNoClose, 0.99))} max_sin_cierre_ms={F(framesNoClose.DefaultIfEmpty(0).Max())} fotograma_cierre_ms={F(closeFrame, "0.00")} n>{budget}ms={frames.Count(f => f > budget)} n>16.7ms={frames.Count(f => f > 16.7)} de {frames.Count} carga_cpu={F(sumMs / (realS * 1000.0), "0.0000")}");
        }
        double budgetPerS = budget * p.fps;
        log.Line($"velocidad_max_hilo_principal (media, {budget} ms/fotograma): con_cierre={F(budgetPerS / (realPerGame * costPerGameS), "0.0")}x solo_pasos={F(budgetPerS / (realPerGame * stepsOnlyPerGameS), "0.0")}x");
        string hash = a.Flag("hash") ? sim.HashHex() : "-";
        log.Line($"hash={hash}");
        log.Line($"RESUMEN;{opt};{colonos};{plantas};{paso};{threads};{F(stepMed, "0.0")};{F(stepP99, "0.0")};{F(Banco.Mediana(dailies.Select(x => x.Total).ToList()), "0.00")};{F(Banco.Mediana(dailies.Select(x => x.Plants).ToList()), "0.00")};{F(Banco.Mediana(dailies.Select(x => x.Soil).ToList()), "0.00")};{F(Banco.Mediana(dailies.Select(x => x.Climate).ToList()), "0.00")};{F(Banco.Mediana(dailies.Select(x => x.Colonos).ToList()), "0.000")};{F(ws / 1048576.0, "0")};{hash}");
        (sim.W as IDisposable)?.Dispose();
    }

    /// <summary>M5 and M7: 4 days straight vs 2 days + export + import into a fresh world + 2 days.</summary>
    public static void Continuidad(Args a, Registro log)
    {
        var p = LoadParams(a);
        string opt = a.Str("opt", "S");
        int colonos = a.Int("colonos", 500), plantas = a.Int("plantas", 1_000_000), days = a.Int("dias", 4), threads = a.Int("threads", 1);
        long paso = a.Int("paso", 60);
        bool naive = a.Flag("naive"), credit = a.Flag("credito");

        var s1 = new Sim(p, opt, colonos, paso, threads, credit, naive);
        s1.Populate(colonos, plantas);
        for (int d = 0; d < days; d++) while (!s1.Step()) { }
        string h1 = s1.HashHex();
        int breaks1 = s1.W.PlantOrderBreaks();
        (s1.W as IDisposable)?.Dispose();

        var s2 = new Sim(p, opt, colonos, paso, threads, credit, naive);
        s2.Populate(colonos, plantas);
        for (int d = 0; d < days / 2; d++) while (!s2.Step()) { }
        long t0 = Stopwatch.GetTimestamp();
        byte[] bytes = s2.ExportBytes();
        double expMs = Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
        (s2.W as IDisposable)?.Dispose();
        GC.Collect();

        var s3 = new Sim(p, opt, colonos, paso, threads, credit, naive);
        t0 = Stopwatch.GetTimestamp();
        using (var r = new BinaryReader(new MemoryStream(bytes))) s3.Import(r);
        double impMs = Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
        for (int d = 0; d < days - days / 2; d++) while (!s3.Step()) { }
        string h3 = s3.HashHex();
        int breaks3 = s3.W.PlantOrderBreaks();
        log.Line($"rupturas_orden_id_plantas: seguido={breaks1} tras_cargar={breaks3} (0 = recorre en orden de id)");
        log.Line($"opt={opt} colonos={colonos} plantas={plantas} paso_s={paso} naive={naive} dias={days} threads={threads}");
        log.Line($"exportar_ms={F(expMs, "0.0")} importar_ms={F(impMs, "0.0")} bytes={bytes.Length}");
        log.Line($"hash_seguido={h1} hash_guardar_cargar={h3} igual={h1 == h3}");
        log.Line($"CONTINUIDAD;{opt};{plantas};{naive};{breaks1};{breaks3};{F(expMs, "0.0")};{F(impMs, "0.0")};{bytes.Length};{h1};{h3};{h1 == h3}");
        (s3.W as IDisposable)?.Dispose();
    }

    /// <summary>M9 and M10: time lost per leg with step quantisation, without and with time credit; latency at slow speeds.</summary>
    public static void Viajes(Args a, Registro log)
    {
        var p = LoadParams(a);
        double v = p.colonos.velocidad_cm_s / 100.0;
        int[] pasos = [12, 15, 30, 60];
        double[] dist = [5, 10, 20, 50, 100, 200, 500];
        log.Line($"velocidad_m_s={F(v, "0.00")} (sin crédito: el tramo empieza en el límite de un paso y acaba en el paso en que llega; el comando se aplica en k + 1)");
        foreach (int s in pasos)
        {
            var parts = new List<string>();
            foreach (double d in dist)
            {
                double t = d / v;
                double real = Math.Ceiling(t / s) * s;
                parts.Add($"{d}m:{F(t, "0")}s->{F(real, "0")}s(+{F((real - t) / t * 100, "0")}%)");
            }
            log.Line($"paso={s}s sin_credito: {string.Join(' ', parts)}");
            log.Line($"paso={s}s con_credito: tiempo del colono exacto (+0 %); el efecto en el mundo (montón) se ve al inicio del paso siguiente: retraso medio {F(s / 2.0, "0.0")} s, máximo {s} s");
        }
        double realPerGame = 86400.0 / p.dia_real_s;
        foreach (int s in pasos)
            log.Line($"latencia paso={s}s: " + string.Join(' ', Speeds.Select(sp => $"{sp}x={F(s / (realPerGame * sp), "0.000")}s")));
    }
}
