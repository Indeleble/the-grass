// SPIKE — NO PARA PRODUCCIÓN / Pregunta: S-7b (ADR-0020, TR-agua-015) coste de los canales en la gemela de CPU / Fecha: 2026-12-03
// Cost core of the twin with the channel layouts of the GPU bench (orthogonal faces only: the cost load has no diagonals or
// conduits). Same arithmetic and expression order as CanalWater (Solver.cs), so that on the same quantized geometry the water is
// identical bit for bit (K8). Rows are processed in 16-cell tile segments; with the tile flag a segment of an unmarked tile runs the
// no-channel path without reading the index.
namespace Canales;

public enum CpuLayout { None, Dense, S7, S7F, P, PF, PFc } // S-7d: PFc = PF + per-cell activation (only cells with a record take the channel path)

public sealed class CpuCore
{
    private const int T = Packing.Tile, RowF = 44, DynF = 12; // S-7 row layout: 8 cell fields + 6 links × 6; dynamic 12 floats
    private readonly Geo G; private readonly AguaP P; public readonly CpuLayout L;
    private readonly int _nx, _ny, _ntx;
    public readonly int[] V; private readonly int[] _vNew; private readonly float[] _eta;
    private readonly float[] _qoE, _qoS, _rmE, _rmS; private readonly int[] _mE, _mS;
    private int[] _idx = []; private float[] _row = []; private float[] _dyn = []; private uint[] _rec = []; private float[] _qcRec = [];
    private uint[] _dE = [], _dS = [], _dT = []; private float[] _qcE = [], _qcS = [];
    private uint[] _flag = [];
    private int[] _inletRank = []; private int _inletCount;
    private readonly float _uToD, _unit, _toU, _hmin;
    public int Threads = 16; public long UnitsIn, UnitsOut, UnitsStart, Negatives;
    public int MarkedTiles; public long ChannelBytes; public int Records;

    public CpuCore(Geo g, AguaP p, CpuLayout layout, int[] v0)
    {
        G = g; P = p; L = layout; _nx = g.Nx; _ny = g.Ny; _ntx = (g.Nx + T - 1) / T; int n = g.N;
        V = (int[])v0.Clone(); _vNew = new int[n]; _eta = new float[n];
        _qoE = new float[n]; _qoS = new float[n]; _rmE = new float[n]; _rmS = new float[n]; _mE = new int[n]; _mS = new int[n];
        _unit = (float)p.UnitM3; _uToD = _unit / (g.Dx * g.Dx); _toU = 1f / _unit; _hmin = p.profundidad_min_flujo_m;
        foreach (var x in V) UnitsStart += x;
        Build();
    }

    private bool Flagged => L is CpuLayout.S7F or CpuLayout.PF or CpuLayout.PFc;
    private bool CellCh(int i, bool tileCh) => tileCh && (L != CpuLayout.PFc || _idx[i] >= 0);

    /// <summary>(Re)builds the channel tables from the geometry (ChannelEdits). Keeps the dynamic state of the same records.</summary>
    public void Build()
    {
        int n = G.N; int tiles = _ntx * ((_ny + T - 1) / T);
        for (int i = 0; i < n; i++) if (Packing.HasRecord(G, i) && (G.Nd[i] > 0 || (G.Wc[i] > 0 && !float.IsPositiveInfinity(G.Zr[i])))) throw new NotSupportedException("cost core: orthogonal channels only");
        _inletCount = 0; _inletRank = new int[n]; for (int i = 0; i < n; i++) if (G.Inlet[i]) _inletRank[i] = _inletCount++;
        _flag = Packing.TileFlags(G, out MarkedTiles);
        if (!Flagged) Array.Fill(_flag, 1u);
        if (L == CpuLayout.None) { Array.Fill(_flag, 0u); ChannelBytes = 0; return; }
        if (L == CpuLayout.Dense)
        {
            _dE = new uint[n]; _dS = new uint[n]; _dT = new uint[n];
            for (int i = 0; i < n; i++)
            {
                for (int d = 0; d < 2; d++)
                {
                    if (G.W[d][i] <= 0) continue; int j = G.Nb(i, d);
                    uint w = (uint)MathF.Round(G.W[d][i] * 100) | ((uint)MathF.Round((MathF.Max(G.Z[i], G.Z[j]) - G.B[d][i]) * 100) << 16);
                    if (d == 0) _dE[i] = w; else _dS[i] = w;
                }
                if (G.Wc[i] > 0) _dT[i] = (uint)MathF.Round(G.Wc[i] * 100) | ((uint)MathF.Round((G.Z[i] - G.Zc[i]) * 100) << 16);
            }
            if (_qcE.Length != n) { _qcE = new float[n]; _qcS = new float[n]; }
            ChannelBytes = (long)n * 4 * 3 + (long)n * 8;
            return;
        }
        var (idx, rec, cnt, _) = Packing.ByIndex(G); _idx = idx; Records = cnt;
        if (L is CpuLayout.S7 or CpuLayout.S7F)
        {
            _row = new float[Math.Max(1, cnt) * RowF];
            for (int i = 0; i < n; i++)
            {
                int r = idx[i]; if (r < 0) continue; int b = r * RowF;
                _row[b] = G.Wc[i]; _row[b + 1] = G.Zc[i]; _row[b + 2] = G.Lc[i]; _row[b + 3] = float.MaxValue; _row[b + 4] = G.Ws[i]; _row[b + 5] = G.Nd[i];
                _row[b + 6] = G.Inlet[i] ? 1 : 0; _row[b + 7] = G.Sink[i] ? 1 : 0;
                for (int d = 0; d < Geo.NL; d++) { int lb = b + 8 + d * 6; _row[lb] = G.W[d][i]; _row[lb + 1] = G.B[d][i]; _row[lb + 2] = G.L[d][i] > 0 ? G.L[d][i] : Geo.DefaultLength(G.Dx, d); _row[lb + 3] = float.MaxValue; }
            }
            if (_dyn.Length != Math.Max(1, cnt) * DynF) _dyn = new float[Math.Max(1, cnt) * DynF];
            ChannelBytes = (long)n * 4 + (long)cnt * (RowF + DynF) * 4;
        }
        else
        {
            _rec = rec; if (_qcRec.Length != Math.Max(1, cnt) * 2) _qcRec = new float[Math.Max(1, cnt) * 2];
            ChannelBytes = (long)n * 4 + (long)cnt * (16 + 8);
        }
        if (Flagged) ChannelBytes += tiles * 4L;
    }

    // ---------------------------------------------------------------- cell and face channel data per layout
    private void Trench(int i, out float wc, out float zc, out float lc)
    {
        wc = 0f; zc = 0f; lc = 0f;
        switch (L)
        {
            case CpuLayout.S7 or CpuLayout.S7F: { int r = _idx[i]; if (r < 0) return; int b = r * RowF; wc = _row[b]; zc = _row[b + 1]; lc = _row[b + 2]; return; }
            case CpuLayout.P or CpuLayout.PF or CpuLayout.PFc:
                {
                    int r = _idx[i]; if (r < 0) return; uint x = _rec[r * 4];
                    wc = (float)(x & 0xFFFF) * Packing.Cm;
                    if (x != 0) { zc = G.Z[i] - (float)(x >> 16) * Packing.Tenth; lc = (float)((_rec[r * 4 + 3] >> 18) & 0x1FF) * Packing.Cm; }
                    return;
                }
            case CpuLayout.Dense: { uint t = _dT[i]; if (t != 0) { wc = (float)(t & 0xFFFF) / 100f; zc = G.Z[i] - (float)(t >> 16) / 100f; lc = G.Dx; } return; }
        }
    }

    private void Face(int i, int j, int d, out float w, out float bed, out float len, out int dynAt)
    {
        w = 0f; bed = 0f; len = G.Dx; dynAt = -1;
        switch (L)
        {
            case CpuLayout.S7 or CpuLayout.S7F:
                { int r = _idx[i]; if (r < 0) return; int b = r * RowF + 8 + d * 6; w = _row[b]; bed = _row[b + 1]; len = _row[b + 2]; dynAt = r * DynF + d; return; }
            case CpuLayout.P or CpuLayout.PF or CpuLayout.PFc:
                {
                    int r = _idx[i]; if (r < 0) return; dynAt = r * 2 + d; uint fw = _rec[r * 4 + 1 + d]; if (fw == 0) return;
                    w = (float)(fw & 0xFFFF) * Packing.Cm; bed = MathF.Max(G.Z[i], G.Z[j]) - (float)(fw >> 16) * Packing.Tenth;
                    len = (float)((_rec[r * 4 + 3] >> (9 * d)) & 0x1FF) * Packing.Cm; return;
                }
            case CpuLayout.Dense:
                {
                    dynAt = i; uint fw = d == 0 ? _dE[i] : _dS[i]; if (fw == 0) return;
                    w = (float)(fw & 0xFFFF) / 100f; bed = MathF.Max(G.Z[i], G.Z[j]) - (float)(fw >> 16) / 100f; return;
                }
        }
    }

    private ref float Qc(int d, int at)
    {
        switch (L)
        {
            case CpuLayout.S7 or CpuLayout.S7F: return ref _dyn[at];
            case CpuLayout.P or CpuLayout.PF or CpuLayout.PFc: return ref _qcRec[at];
            default: return ref (d == 0 ? _qcE : _qcS)[at];
        }
    }

    // ---------------------------------------------------------------- arithmetic copied from CanalWater (same order)
    private float EtaTrench(int i, int v, float wc, float zc, float lc)
    {
        float z = G.Z[i];
        if (wc <= 0f) return z + (float)v * _uToD;
        float top = MathF.Min(z, float.PositiveInfinity);
        float vt = wc * lc * (top - zc) / _unit;
        if ((float)v <= vt) return zc + (float)v * _unit / (wc * lc);
        return z + ((float)v - vt) * _uToD;
    }

    private float Inertial(float q, float h, float slope, float dt, float kl = 0f)
    {
        float g = P.g, n2 = P.manning_n * P.manning_n;
        return (q - g * h * dt * slope) / (1f + g * dt * n2 * MathF.Abs(q) / (h * h * MathF.Cbrt(h)) + dt * kl * MathF.Abs(q) / h);
    }

    private int Link(int i, int d, float dt, bool ch)
    {
        int j = d == 0 ? i + 1 : i + _nx;
        float ei = _eta[i], ej = _eta[j]; int vi = V[i], vj = V[j];
        float wch = 0f, bed = 0f, len = G.Dx; int dynAt = -1;
        if (ch) Face(i, j, d, out wch, out bed, out len, out dynAt);
        float[] qoA = d == 0 ? _qoE : _qoS, rmA = d == 0 ? _rmE : _rmS;
        float flux = 0f, qo = qoA[i], qc = dynAt >= 0 ? Qc(d, dynAt) : 0f, rem = rmA[i];
        float ho = MathF.Max(ei, ej) - MathF.Max(G.Z[i], G.Z[j]);
        if (ho > _hmin) { float slope = (ej - ei) / G.Dx; qo = Inertial(qo, ho, slope, dt); flux += qo * (G.Dx - wch); } else qo = 0f;
        if (wch > 0f)
        {
            float hc = MathF.Min(MathF.Max(ei, ej) - bed, float.PositiveInfinity);
            if (hc > _hmin)
            {
                float fe = float.NegativeInfinity;
                float slope = (MathF.Max(ej, fe) - MathF.Max(ei, fe)) / len; qc = Inertial(qc, hc, slope, dt, 0f / (2f * len)); flux += qc * wch;
            }
            else qc = 0f;
        }
        int m = 0;
        if (flux != 0f)
        {
            int donorV = flux > 0f ? vi : vj; const int div = 4; // orthogonal faces only: donor cap 1/4
            float capFlux = (float)donorV * _unit / ((float)div * dt);
            if (MathF.Abs(flux) > capFlux) { float s = capFlux / MathF.Abs(flux); qo *= s; qc *= s; flux *= s; }
            float tot = rem + flux * dt * _toU;
            m = (int)tot; int capU = donorV / div;
            if (m > capU) { m = capU; rem = 0f; } else if (m < -capU) { m = -capU; rem = 0f; } else rem = tot - (float)m;
        }
        else rem = 0f;
        qoA[i] = qo; rmA[i] = rem; if (dynAt >= 0) Qc(d, dynAt) = qc;
        return m;
    }

    private void Zero(int i, int d)
    {
        (d == 0 ? _qoE : _qoS)[i] = 0f; (d == 0 ? _rmE : _rmS)[i] = 0f;
        if (L == CpuLayout.None) return;
        int j = d == 0 ? i + 1 : i + _nx; bool has = d == 0 ? (i % _nx) + 1 < _nx : i / _nx + 1 < _ny;
        Face(i, has ? j : i, d, out _, out _, out _, out int at); if (at >= 0) Qc(d, at) = 0f;
    }

    // ---------------------------------------------------------------- one substep (three passes, like CanalWater.Advance)
    public void Substep(float dt, int units)
    {
        var po = new ParallelOptions { MaxDegreeOfParallelism = Threads };
        Parallel.For(0, _ny, po, y =>
        {
            int ty = y / T;
            for (int tx = 0; tx < _ntx; tx++)
            {
                bool ch = _flag.Length > 0 && _flag[ty * _ntx + tx] != 0;
                int x1 = Math.Min(_nx, tx * T + T);
                for (int x = tx * T; x < x1; x++)
                {
                    int i = y * _nx + x;
                    if (!CellCh(i, ch)) { _eta[i] = G.Z[i] + (float)V[i] * _uToD; continue; }
                    Trench(i, out float wc, out float zc, out float lc); _eta[i] = EtaTrench(i, V[i], wc, zc, lc);
                }
            }
        });
        Parallel.For(0, _ny, po, y =>
        {
            int ty = y / T;
            for (int tx = 0; tx < _ntx; tx++)
            {
                bool ch = _flag.Length > 0 && _flag[ty * _ntx + tx] != 0;
                bool tch = ch;
                int x1 = Math.Min(_nx, tx * T + T);
                for (int x = tx * T; x < x1; x++)
                {
                    int i = y * _nx + x; ch = CellCh(i, tch);
                    for (int d = 0; d < 2; d++)
                    {
                        bool hasNb = d == 0 ? x + 1 < _nx : y + 1 < _ny;
                        int[] mA = d == 0 ? _mE : _mS;
                        if (!hasNb) { mA[i] = 0; if (ch) Zero(i, d); else { (d == 0 ? _qoE : _qoS)[i] = 0f; (d == 0 ? _rmE : _rmS)[i] = 0f; } continue; }
                        int j = d == 0 ? i + 1 : i + _nx;
                        if (V[i] == 0 && V[j] == 0) { mA[i] = 0; if (ch) Zero(i, d); else { (d == 0 ? _qoE : _qoS)[i] = 0f; (d == 0 ? _rmE : _rmS)[i] = 0f; } continue; }
                        mA[i] = Link(i, d, dt, ch);
                    }
                }
            }
        });
        long sunk = 0; object lk = new();
        Parallel.For(0, _ny, po, () => 0L, (y, _, acc) =>
        {
            int ty = y / T;
            for (int tx = 0; tx < _ntx; tx++)
            {
                bool ch = _flag.Length > 0 && _flag[ty * _ntx + tx] != 0;
                int x1 = Math.Min(_nx, tx * T + T);
                for (int x = tx * T; x < x1; x++)
                {
                    int i = y * _nx + x;
                    int val = V[i] - _mE[i] - _mS[i];
                    if (x > 0) val += _mE[i - 1];
                    if (y > 0) val += _mS[i - _nx];
                    if (CellCh(i, ch))
                    {
                        if (G.Sink[i] && val > 0) { acc += val; val = 0; }
                        if (G.Inlet[i]) val += units / _inletCount + (_inletRank[i] < units % _inletCount ? 1 : 0);
                    }
                    if (val < 0) Interlocked.Increment(ref Negatives);
                    _vNew[i] = val;
                }
            }
            return acc;
        }, acc => { lock (lk) sunk += acc; });
        Array.Copy(_vNew, V, V.Length);
        UnitsOut += sunk; UnitsIn += units;
    }

    public void Advance(int n, int[] units) { float dt = P.paso_mundo_s / n; for (int k = 0; k < n; k++) Substep(dt, units[k]); }
    public long Imbalance() { long s = 0; foreach (var x in V) s += x; return UnitsStart + UnitsIn - UnitsOut - s; }
    public ulong HashV() => Fnv.Add(Fnv.Seed, V);
}

public static class CosteCpu
{
    /// <summary>Copy of the GPU bench cost map (godot/Bench.cs CostMap, S-7 seeds).</summary>
    public static (Geo g, int[] v0) CostMap(Cfg c, int side, int acequias, int cluster = 0)
    {
        var k = c.coste; int n = side; var rng = new Rng(k.semilla);
        var z = new float[n * n];
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) z[y * n + x] = -0.001f * 2f * (x + y) + (float)(rng.Unit() * 0.1 - 0.05);
        var g = new Geo(n, n, 2f, z);
        var ar = new Rng(k.semilla + 1);
        int span = cluster > 0 ? cluster : n, off = cluster > 0 ? (n - cluster) / 2 : 0;
        for (int a = 0; a < acequias; a++)
        {
            int kind = ar.Int(3), x0 = off + ar.Int(span - k.celdas_por_acequia - 2), y0 = off + ar.Int(span - k.celdas_por_acequia - 2), len = k.celdas_por_acequia;
            List<(int x, int y)> chain = kind switch
            {
                0 => Enumerable.Range(0, len).Select(t => (x0 + t, y0)).ToList(),
                1 => Enumerable.Range(0, len).Select(t => (x0, y0 + t)).ToList(),
                _ => Trazado.Chain(x0, y0, x0 + len / 2, y0 + len / 2, false, n)
            };
            for (int t = 0; t + 1 < chain.Count; t++)
            {
                var (o, d) = Trazado.LinkOf(chain[t], chain[t + 1], n); int j = g.Nb(o, d);
                g.SetChannel(o, d, 0.5f, MathF.Min(z[o], z[j]) - 0.3f);
            }
        }
        g.Derive();
        var v0 = new int[g.N]; int sheet = (int)Math.Round(k.lamina_m * 4f / c.agua.UnitM3);
        for (int i = 0; i < g.N; i++) v0[i] = sheet + (g.Wc[i] > 0 ? (int)(g.Wc[i] * g.Lc[i] * (g.Z[i] - g.Zc[i]) / (float)c.agua.UnitM3) : 0);
        return (g, v0);
    }

    /// <summary>K2: ms per substep of the twin cost core per layout and load; "none" inside every group; passes interleaved.</summary>
    public static void RunCoste(Cfg c, Log log, int threads)
    {
        var k = c.coste; const int warm = 3, passes = 3, sub = 10;
        log.Line($"COSTE-CPU threads={threads} sheet {k.lamina_m} m everywhere, dt {k.dt_s} s, warm {warm}, {passes} passes x {sub} substeps interleaved");
        var loads = new[] { ("4km-N0", 0, 0), ("4km-N200", 200, 0), ("4km-N200-agrupada", 200, 500), ("4km-N2000", 2000, 0) };
        foreach (var (load, na, cluster) in loads)
        {
            var (g, v0) = CostMap(c, k.lado_celdas, na, cluster);
            var group = new[] { CpuLayout.None, CpuLayout.S7F, CpuLayout.PF, CpuLayout.PFc }.Select(l => new CpuCore(g, c.agua, l, v0) { Threads = threads }).ToList();
            foreach (var s in group) for (int w = 0; w < warm; w++) s.Substep(k.dt_s, 0);
            var res = group.ToDictionary(s => s.L, _ => new List<double>());
            for (int p = 0; p < passes; p++)
                foreach (var s in group)
                {
                    long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                    for (int q = 0; q < sub; q++) s.Substep(k.dt_s, 0);
                    res[s.L].Add(System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds / sub);
                }
            double baseMed = Escenarios.Median(res[CpuLayout.None]); int tiles = ((g.Nx + 15) / 16) * ((g.Ny + 15) / 16);
            foreach (var s in group)
            {
                double med = Escenarios.Median(res[s.L]);
                log.Line($"COSTE-CPU {load} {s.L}: ms_per_substep median={Log.F(med, "0.00")} max={Log.F(res[s.L].Max(), "0.00")} passes={string.Join('/', res[s.L].Select(x => Log.F(x, "0.00")))} vs_none={Log.F(100 * (med - baseMed) / baseMed, "0.0")}% records={s.Records} marked_tiles={s.MarkedTiles}/{tiles} channel_bytes_MB={Log.F(s.ChannelBytes / 1048576.0, "0.0")} imbalance={s.Imbalance()} negatives={s.Negatives}");
            }
        }
    }

    /// <summary>K8: the cost core with the packed layout (and S-7's) on the quantized S-7 cases, 1 and 16 threads, against CanalWater.</summary>
    public static void RunDet(Cfg c, Log log)
    {
        foreach (var name in new[] { "S-1x1-w1", "SCs-1x1-w1", "compuerta" })
        {
            var twin = Escenarios.RunTwin(c, Packing.QuantizeCase(Escenarios.Build(c, name)), 16, out var ns);
            foreach (var layout in new[] { CpuLayout.S7, CpuLayout.S7F, CpuLayout.P, CpuLayout.PF, CpuLayout.PFc })
            {
                var hs = new List<string>(); long imb = 0, neg = 0;
                foreach (int th in new[] { 16, 1 })
                {
                    var cs = Packing.QuantizeCase(Escenarios.Build(c, name));
                    var m = new CpuCore(cs.G, c.agua, layout, cs.V0) { Threads = th };
                    double carry = 0;
                    for (int s = 0; s < ns.Count; s++)
                    {
                        if (cs.BeforeStep != null) { cs.BeforeStep(cs, s); m.Build(); }
                        m.Advance(ns[s], CanalWater.InflowUnits(ref carry, cs.Q, ns[s], c.agua.paso_mundo_s, c.agua.UnitM3));
                    }
                    hs.Add($"{m.HashV():x16}"); imb = Math.Max(imb, Math.Abs(m.Imbalance())); neg += m.Negatives;
                }
                log.Line($"DETCOSTE {name} {layout}: threads 16/1 hashV {string.Join(' ', hs)} identical={hs.Distinct().Count() == 1} canalwater_hashV={twin.HashV():x16} equals_canalwater={hs[0] == $"{twin.HashV():x16}"} max_abs_imbalance={imb} negatives={neg} canalwater_imbalance={twin.Imbalance()}");
            }
        }
    }
}
