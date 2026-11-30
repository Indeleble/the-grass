// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-4 ¿qué tipo real y qué funciones son deterministas y a qué coste? / Fecha: 2026-11-30
namespace Base;

/// <summary>W1–W5 of the ficha. Every option gets the same keyed inputs (32-bit uniforms, exact in every type).</summary>
public sealed class Workloads
{
    private const int Blocks = 256; // fixed partition: identical whatever the thread count
    private readonly NumParams _p;
    private readonly ParallelOptions _par;

    public Workloads(NumParams p, int threads)
    {
        _p = p;
        _par = new ParallelOptions { MaxDegreeOfParallelism = threads };
    }

    private void ForBlocks(int count, Action<int, int> body)
    {
        int per = (count + Blocks - 1) / Blocks;
        Parallel.For(0, Blocks, _par, b =>
        {
            int start = b * per, end = Math.Min(count, start + per);
            if (start < end) body(start, end);
        });
    }

    private double U(ulong a, ulong b, ulong c) => Keyed.U32(_p.Seed, a, b, c) / Keyed.TwoPow32;
    private double UOpen(ulong a, ulong b, ulong c) => Keyed.U32Open(_p.Seed, a, b, c) / Keyed.TwoPow32;

    // ---------- W1: attribute sums (F2) over centuries ----------

    private (double innato, double edad0) Colonist(int c) => (10.0 + 80.0 * U((ulong)c, 0, 1), _p.EdadPleno + 30.0 * U((ulong)c, 0, 2));

    public double[] W1Double(int colonists)
    {
        var res = new double[colonists * 2];
        double rate = _p.TasaAtributoPorAnio / _p.DiasAnio;
        ForBlocks(colonists, (s, e) =>
        {
            for (int c = s; c < e; c++)
            {
                var (innato, edad0) = Colonist(c);
                double v0 = innato, v1 = innato;
                for (int y = 0; y < _p.Years; y++)
                {
                    double factor = Math.Max(_p.FactorMin, (_p.EdadFin - (edad0 + y)) / (_p.EdadFin - _p.EdadPleno));
                    for (int d = 0; d < _p.DaysPerYear; d++)
                    {
                        double dias = _p.DiasPracticaMax * U((ulong)c, (ulong)(y * _p.DaysPerYear + d), 3);
                        double baseD = rate * dias * factor;
                        v0 += baseD * 1.0 * ((100.0 - v0) / 100.0);
                        v1 += baseD * _p.PesoSecundario * ((100.0 - v1) / 100.0);
                    }
                }
                res[2 * c] = v0; res[2 * c + 1] = v1;
            }
        });
        return res;
    }

    public float[] W1Float(int colonists)
    {
        var res = new float[colonists * 2];
        float rate = (float)(_p.TasaAtributoPorAnio / _p.DiasAnio);
        ForBlocks(colonists, (s, e) =>
        {
            for (int c = s; c < e; c++)
            {
                var (innatoD, edad0D) = Colonist(c);
                float v0 = (float)innatoD, v1 = (float)innatoD, edad0 = (float)edad0D;
                for (int y = 0; y < _p.Years; y++)
                {
                    float factor = MathF.Max((float)_p.FactorMin, ((float)_p.EdadFin - (edad0 + y)) / (float)(_p.EdadFin - _p.EdadPleno));
                    for (int d = 0; d < _p.DaysPerYear; d++)
                    {
                        float dias = (float)_p.DiasPracticaMax * (float)U((ulong)c, (ulong)(y * _p.DaysPerYear + d), 3);
                        float baseD = rate * dias * factor;
                        v0 += baseD * 1.0f * ((100.0f - v0) / 100.0f);
                        v1 += baseD * (float)_p.PesoSecundario * ((100.0f - v1) / 100.0f);
                    }
                }
                res[2 * c] = v0; res[2 * c + 1] = v1;
            }
        });
        return res;
    }

    public long[] W1Fixed(int colonists)
    {
        var res = new long[colonists * 2];
        long rate = Fixed.Div(Fixed.FromDouble(_p.TasaAtributoPorAnio), Fixed.FromDouble(_p.DiasAnio));
        long diasMax = Fixed.FromDouble(_p.DiasPracticaMax), fMin = Fixed.FromDouble(_p.FactorMin);
        long fin = Fixed.FromDouble(_p.EdadFin), span = Fixed.FromDouble(_p.EdadFin - _p.EdadPleno), peso2 = Fixed.FromDouble(_p.PesoSecundario);
        long hundred = Fixed.FromInt(100);
        ForBlocks(colonists, (s, e) =>
        {
            for (int c = s; c < e; c++)
            {
                long innato = Fixed.FromInt(10) + Fixed.Mul(Fixed.FromInt(80), Keyed.U32(_p.Seed, (ulong)c, 0, 1));
                long edad0 = Fixed.FromDouble(_p.EdadPleno) + Fixed.Mul(Fixed.FromInt(30), Keyed.U32(_p.Seed, (ulong)c, 0, 2));
                long v0 = innato, v1 = innato;
                for (int y = 0; y < _p.Years; y++)
                {
                    long factor = Math.Max(fMin, Fixed.Div(fin - (edad0 + Fixed.FromInt(y)), span));
                    for (int d = 0; d < _p.DaysPerYear; d++)
                    {
                        long dias = Fixed.Mul(diasMax, Keyed.U32(_p.Seed, (ulong)c, (ulong)(y * _p.DaysPerYear + d), 3));
                        long baseD = Fixed.Mul(Fixed.Mul(rate, dias), factor);
                        v0 += Fixed.Mul(baseD, (hundred - v0) / 100);
                        v1 += Fixed.Mul(Fixed.Mul(baseD, peso2), (hundred - v1) / 100);
                    }
                }
                res[2 * c] = v0; res[2 * c + 1] = v1;
            }
        });
        return res;
    }

    /// <summary>Reference in decimal (28 digits), same formula and same 32-bit inputs; slow, so only a few colonists.</summary>
    public decimal[] W1Decimal(int colonists)
    {
        var res = new decimal[colonists * 2];
        decimal rate = (decimal)_p.TasaAtributoPorAnio / (decimal)_p.DiasAnio;
        decimal two32 = 4294967296m;
        for (int c = 0; c < colonists; c++)
        {
            decimal innato = 10m + 80m * Keyed.U32(_p.Seed, (ulong)c, 0, 1) / two32;
            decimal edad0 = (decimal)_p.EdadPleno + 30m * Keyed.U32(_p.Seed, (ulong)c, 0, 2) / two32;
            decimal v0 = innato, v1 = innato;
            for (int y = 0; y < _p.Years; y++)
            {
                decimal factor = Math.Max((decimal)_p.FactorMin, ((decimal)_p.EdadFin - (edad0 + y)) / ((decimal)_p.EdadFin - (decimal)_p.EdadPleno));
                for (int d = 0; d < _p.DaysPerYear; d++)
                {
                    decimal dias = (decimal)_p.DiasPracticaMax * Keyed.U32(_p.Seed, (ulong)c, (ulong)(y * _p.DaysPerYear + d), 3) / two32;
                    decimal baseD = rate * dias * factor;
                    v0 += baseD * ((100m - v0) / 100m);
                    v1 += baseD * (decimal)_p.PesoSecundario * ((100m - v1) / 100m);
                }
            }
            res[2 * c] = v0; res[2 * c + 1] = v1;
        }
        return res;
    }

    // ---------- W2–W5 with a double backend ----------

    public sealed record Outputs(double[] Normal, double[] Weibull, double[] Px, double[] Py, int[] Cells, double[] F7, double[] Tobler);

    public Outputs Real<T>(T m) where T : struct, IRealMath
    {
        int n = _p.Samples;
        var o = new Outputs(new double[n], new double[n], new double[n], new double[n], new int[2 * n], new double[n], new double[n]);
        double twoPi = 6.28318530717958647692528676656;
        double rMin2 = _p.RadioMin * _p.RadioMin, rSpan = _p.RadioMax * _p.RadioMax - rMin2;
        ForBlocks(n, (s, e) =>
        {
            for (int i = s; i < e; i++)
            {
                ulong k = (ulong)i;
                o.Normal[i] = m.Sqrt(-2.0 * m.Log(UOpen(k, 10, 0))) * m.Cos(twoPi * U(k, 10, 1));
                o.Weibull[i] = _p.WeibullLambda * m.Exp(m.Log(-m.Log(UOpen(k, 11, 0))) / _p.WeibullK);
                double th = twoPi * U(k, 12, 0);
                double r = m.Sqrt(rMin2 + U(k, 12, 1) * rSpan);
                double x = r * m.Cos(th), y = r * m.Sin(th);
                o.Px[i] = x; o.Py[i] = y;
                o.Cells[2 * i] = (int)Math.Floor(x / _p.LadoCelda);
                o.Cells[2 * i + 1] = (int)Math.Floor(y / _p.LadoCelda);
                o.F7[i] = 100.0 * (1.0 - m.Exp(-_p.F7KIMax * U(k, 13, 0)));
                o.Tobler[i] = m.Exp(-_p.ToblerA * Math.Abs(2.0 * U(k, 14, 0) - 1.0 + _p.ToblerB));
            }
        });
        return o;
    }

    // ---------- W2–W5 in Q32.32 ----------

    public Outputs FixedReal()
    {
        int n = _p.Samples;
        var o = new Outputs(new double[n], new double[n], new double[n], new double[n], new int[2 * n], new double[n], new double[n]);
        long twoPi = Fixed.FromDouble(6.28318530717958647692528676656);
        long rMin2 = Fixed.FromDouble(_p.RadioMin * _p.RadioMin), rSpan = Fixed.FromDouble(_p.RadioMax * _p.RadioMax - _p.RadioMin * _p.RadioMin);
        long lam = Fixed.FromDouble(_p.WeibullLambda), kW = Fixed.FromDouble(_p.WeibullK), lado = Fixed.FromDouble(_p.LadoCelda);
        long f7 = Fixed.FromDouble(_p.F7KIMax), ta = Fixed.FromDouble(_p.ToblerA), tb = Fixed.FromDouble(_p.ToblerB), hundred = Fixed.FromInt(100);
        ulong seed = _p.Seed;
        ForBlocks(n, (s, e) =>
        {
            for (int i = s; i < e; i++)
            {
                ulong k = (ulong)i;
                long z = Fixed.Mul(Fixed.Sqrt(-2 * Fixed.Log(Keyed.U32Open(seed, k, 10, 0))), Fixed.Cos(Fixed.Mul(twoPi, Keyed.U32(seed, k, 10, 1))));
                o.Normal[i] = Fixed.ToDouble(z);
                long w = Fixed.Mul(lam, Fixed.Exp(Fixed.Div(Fixed.Log(-Fixed.Log(Keyed.U32Open(seed, k, 11, 0))), kW)));
                o.Weibull[i] = Fixed.ToDouble(w);
                long th = Fixed.Mul(twoPi, Keyed.U32(seed, k, 12, 0));
                long r = Fixed.Sqrt(rMin2 + Fixed.Mul(Keyed.U32(seed, k, 12, 1), rSpan));
                long x = Fixed.Mul(r, Fixed.Cos(th)), y = Fixed.Mul(r, Fixed.Sin(th));
                o.Px[i] = Fixed.ToDouble(x); o.Py[i] = Fixed.ToDouble(y);
                o.Cells[2 * i] = (int)Math.Floor((decimal)x / lado);
                o.Cells[2 * i + 1] = (int)Math.Floor((decimal)y / lado);
                o.F7[i] = Fixed.ToDouble(Fixed.Mul(hundred, Fixed.One - Fixed.Exp(-Fixed.Mul(f7, Keyed.U32(seed, k, 13, 0)))));
                long sArg = 2L * Keyed.U32(seed, k, 14, 0) - Fixed.One + tb;
                o.Tobler[i] = Fixed.ToDouble(Fixed.Exp(-Fixed.Mul(ta, Math.Abs(sArg))));
            }
        });
        return o;
    }

    // ---------- M9: ordered reduction with N threads ----------

    public (double ordered, double perThread) Reduction()
    {
        int n = _p.Samples, parts = _p.ReductionPartitions, per = (n + parts - 1) / parts;
        var partial = new double[parts];
        Parallel.For(0, parts, _par, b =>
        {
            double acc = 0;
            for (int i = b * per; i < Math.Min(n, (b + 1) * per); i++) acc += U((ulong)i, 20, 0) * 1000.0;
            partial[b] = acc;
        });
        double ordered = 0;
        foreach (double v in partial) ordered += v;

        // Control: thread-local accumulators merged in completion order (what TR-determinismo-005 forbids).
        double perThread = 0;
        object gate = new();
        Parallel.For(0, n, _par, () => 0.0, (i, _, acc) => acc + U((ulong)i, 20, 0) * 1000.0, acc => { lock (gate) perThread += acc; });
        return (ordered, perThread);
    }
}
