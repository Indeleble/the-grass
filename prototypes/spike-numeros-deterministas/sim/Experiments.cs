// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-4 ¿qué tipo real y qué funciones son deterministas y a qué coste? / Fecha: 2026-11-30
using System.Runtime.InteropServices;

namespace Base;

/// <summary>Toggles the FMA3 path of the Windows C runtime math (used by System.Math on x64) to simulate a CPU without FMA.</summary>
public static partial class Crt
{
    [DllImport("ucrtbase.dll", CallingConvention = CallingConvention.Cdecl)] private static extern int _set_FMA3_enable(int flag);
    [DllImport("ucrtbase.dll", CallingConvention = CallingConvention.Cdecl)] private static extern int _get_FMA3_enable();

    public static string Apply(int flag)
    {
        try
        {
            if (flag >= 0) _set_FMA3_enable(flag);
            return $"crt_fma3_enable={_get_FMA3_enable()}";
        }
        catch (Exception e) { return $"crt_fma3=unavailable ({e.GetType().Name})"; }
    }

    public static string Jit() =>
        $"jit_fma={System.Runtime.Intrinsics.X86.Fma.IsSupported} jit_avx2={System.Runtime.Intrinsics.X86.Avx2.IsSupported} jit_avx={System.Runtime.Intrinsics.X86.Avx.IsSupported}";
}

public static class Experiments
{
    // ---------- det: M1, M2, M3, M4, M5, M9 ----------

    public static void Det(NumParams p, Args a, Registro log)
    {
        int threads = a.Int("threads", Environment.ProcessorCount);
        var w = new Workloads(p, threads);
        log.Line($"threads={threads}");

        var d = w.W1Double(p.Colonists);
        var f = w.W1Float(p.Colonists);
        var q = w.W1Fixed(p.Colonists);
        log.Line($"HASH W1 double {Hash.Of(d)}");
        log.Line($"HASH W1 float {Hash.Of(f)}");
        log.Line($"HASH W1 fixed {Hash.Of(MemoryMarshal.AsBytes<long>(q))}");
        if (!a.Flag("no-ref"))
        {
            var r = w.W1Decimal(p.ReferenceColonists);
            double eD = 0, eF = 0, eQ = 0;
            for (int i = 0; i < r.Length; i++)
            {
                eD = Math.Max(eD, (double)Math.Abs((decimal)d[i] - r[i]));
                eF = Math.Max(eF, (double)Math.Abs((decimal)f[i] - r[i]));
                eQ = Math.Max(eQ, (double)Math.Abs((decimal)q[i] / 4294967296m - r[i]));
            }
            log.Line($"ERR W1 years={p.Years} ref_colonists={p.ReferenceColonists} double={eD:E3} float={eF:E3} fixed={eQ:E3} sample_ref={r[0]:F10} sample_double={d[0]:F10}");
        }

        var oA = w.Real(new SysMath());
        var oB = w.Real(new OwnMath());
        var oC = w.Real(new TableMath());
        var oD = w.FixedReal();
        foreach (var (name, o) in new[] { ("A", oA), ("B", oB), ("C", oC), ("D", oD) })
        {
            log.Line($"HASH W2normal {name} {Hash.Of(o.Normal)}");
            log.Line($"HASH W2weibull {name} {Hash.Of(o.Weibull)}");
            log.Line($"HASH W3points {name} {Hash.Combine(Hash.Of(o.Px), Hash.Of(o.Py))}");
            log.Line($"HASH W3cells {name} {Hash.Of(o.Cells)}");
            log.Line($"HASH W4f7 {name} {Hash.Of(o.F7)}");
            log.Line($"HASH W5tobler {name} {Hash.Of(o.Tobler)}");
            log.Line($"ERR {name} vsA normal_abs={MaxAbs(o.Normal, oA.Normal):E3} weibull_abs={MaxAbs(o.Weibull, oA.Weibull):E3} weibull_rel={MaxRel(o.Weibull, oA.Weibull):E3} " +
                     $"f7_abs={MaxAbs(o.F7, oA.F7):E3} tobler_rel={MaxRel(o.Tobler, oA.Tobler):E3} point_abs={Math.Max(MaxAbs(o.Px, oA.Px), MaxAbs(o.Py, oA.Py)):E3} " +
                     $"cells_diff_frac={CellDiff(o.Cells, oA.Cells):E3} bits_equal_to_A={BitsEqual(o, oA)}");
        }
        var (ordered, perThread) = w.Reduction();
        log.Line($"HASH M9 ordered {BitConverter.DoubleToInt64Bits(ordered):x16}");
        log.Line($"INFO M9 per_thread_control {BitConverter.DoubleToInt64Bits(perThread):x16} (allowed to vary)");
    }

    private static double MaxAbs(double[] x, double[] r) { double m = 0; for (int i = 0; i < x.Length; i++) m = Math.Max(m, Math.Abs(x[i] - r[i])); return m; }
    private static double MaxRel(double[] x, double[] r) { double m = 0; for (int i = 0; i < x.Length; i++) if (r[i] != 0) m = Math.Max(m, Math.Abs(x[i] - r[i]) / Math.Abs(r[i])); return m; }
    private static double CellDiff(int[] x, int[] r) { int n = 0; for (int i = 0; i < x.Length; i += 2) if (x[i] != r[i] || x[i + 1] != r[i + 1]) n++; return n / (x.Length / 2.0); }

    private static double BitsEqual(Workloads.Outputs o, Workloads.Outputs a)
    {
        long eq = 0, n = 0;
        foreach (var (x, y) in new[] { (o.Normal, a.Normal), (o.Weibull, a.Weibull), (o.Px, a.Px), (o.Py, a.Py), (o.F7, a.F7), (o.Tobler, a.Tobler) })
            for (int i = 0; i < x.Length; i++) { n++; if (BitConverter.DoubleToInt64Bits(x[i]) == BitConverter.DoubleToInt64Bits(y[i])) eq++; }
        return Math.Round((double)eq / n, 6);
    }

    // ---------- coste: M6 ----------

    public static void Cost(NumParams p, Registro log)
    {
        const int mask = 65535;
        int calls = p.CostCalls;
        var inputs = new Dictionary<string, double[]>
        {
            ["exp"] = Inputs(i => -20.0 + 22.0 * i / mask),
            ["log"] = Inputs(i => 1e-6 + 100.0 * i / mask),
            ["sin"] = Inputs(i => 6.283185307179586 * i / mask),
            ["cos"] = Inputs(i => 6.283185307179586 * i / mask),
            ["sqrt"] = Inputs(i => 1e4 * i / mask),
        };
        double sink = 0;
        foreach (var (fn, inp) in inputs)
        {
            long[] fin = inp.Select(Fixed.FromDouble).ToArray();
            Report(log, calls, Banco.Medir($"{fn} A", () => sink += Loop(new SysMath(), fn, inp, calls), 1, 3));
            Report(log, calls, Banco.Medir($"{fn} B", () => sink += Loop(new OwnMath(), fn, inp, calls), 1, 3));
            Report(log, calls, Banco.Medir($"{fn} C", () => sink += Loop(new TableMath(), fn, inp, calls), 1, 3));
            Report(log, calls, Banco.Medir($"{fn} D", () => sink += LoopFixed(fn, fin, calls), 1, 3));
        }
        var w = new Workloads(p, 1);
        int col = 64;
        long updates = (long)col * 2 * p.Years * p.DaysPerYear;
        Report(log, updates, Banco.Medir("W1update double", () => sink += w.W1Double(col)[0], 1, 3));
        Report(log, updates, Banco.Medir("W1update float", () => sink += w.W1Float(col)[0], 1, 3));
        Report(log, updates, Banco.Medir("W1update fixed", () => sink += w.W1Fixed(col)[0], 1, 3));
        log.Line($"sink={sink:E3}");
    }

    private static double[] Inputs(Func<int, double> f) => Enumerable.Range(0, 65536).Select(f).ToArray();

    private static void Report(Registro log, long calls, Medida m) =>
        log.Line($"COST {m.Nombre} ns_per_call_median={Registro.F(m.MedianaMs * 1e6 / calls, "0.00")} ns_per_call_max={Registro.F(m.MaximoMs * 1e6 / calls, "0.00")} reps={m.Repeticiones}");

    private static double Loop<T>(T m, string fn, double[] inp, int calls) where T : struct, IRealMath
    {
        double s = 0;
        switch (fn)
        {
            case "exp": for (int i = 0; i < calls; i++) s += m.Exp(inp[i & 65535]); break;
            case "log": for (int i = 0; i < calls; i++) s += m.Log(inp[i & 65535]); break;
            case "sin": for (int i = 0; i < calls; i++) s += m.Sin(inp[i & 65535]); break;
            case "cos": for (int i = 0; i < calls; i++) s += m.Cos(inp[i & 65535]); break;
            default: for (int i = 0; i < calls; i++) s += m.Sqrt(inp[i & 65535]); break;
        }
        return s;
    }

    private static double LoopFixed(string fn, long[] inp, int calls)
    {
        long s = 0;
        switch (fn)
        {
            case "exp": for (int i = 0; i < calls; i++) s += Fixed.Exp(inp[i & 65535]) >> 16; break;
            case "log": for (int i = 0; i < calls; i++) s += Fixed.Log(inp[i & 65535]); break;
            case "sin": for (int i = 0; i < calls; i++) s += Fixed.Sin(inp[i & 65535]); break;
            case "cos": for (int i = 0; i < calls; i++) s += Fixed.Cos(inp[i & 65535]); break;
            default: for (int i = 0; i < calls; i++) s += Fixed.Sqrt(inp[i & 65535]); break;
        }
        return s;
    }

    // ---------- cant: M7, M8 ----------

    public static void Quantities(NumParams p, Args a, Registro log)
    {
        long n = a.Int("acts-millions", 1000) * 1_000_000L;
        long num = p.KNumerator, den = p.KDenominator;
        long acc = 0, total = 0, six = 0, seven = 0, other = 0;
        double dacc = 0, kd = (double)num / den;
        long dtotal = 0, dother = 0;
        long next = 1_000_000;
        for (long i = 1; i <= n; i++)
        {
            acc += num;
            long give = acc / den;
            acc -= give * den;
            total += give;
            if (give == 6) six++; else if (give == 7) seven++; else other++;

            dacc += kd;
            long dgive = (long)Math.Floor(dacc);
            dacc -= dgive;
            dtotal += dgive;
            if (dgive != 6 && dgive != 7) dother++;

            if (i == next)
            {
                long exact = i * num / den;
                log.Line($"QUANT acts={i:E0} exact={exact} rational_diff={total - exact} rational_6={six} rational_7={seven} rational_other={other} double_diff={dtotal - exact} double_other={dother}");
                next *= 10;
            }
        }
        // M8: computed, not measured.
        double yearS = 365.25 * 86400.0, max = long.MaxValue;
        log.Line($"OVERFLOW ms_years={max / 1000.0 / yearS:E3} us_years={max / 1e6 / yearS:E3}");
        log.Line($"OVERFLOW volume_mm3_m3={max / 1e9:E3} volume_cm3_m3={max / 1e6:E3} water_0.1L_m3={max / 1e4:E3} mass_g_t={max / 1e6:E3}");
        log.Line($"OVERFLOW map_8km_200m_m3={8000.0 * 8000 * 200:E3} map_12km_200m_m3={12000.0 * 12000 * 200:E3}");
    }
}
