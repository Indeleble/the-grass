// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿agua en todo el mapa, mismo resultado a cualquier velocidad, hasta 10x (GPU o multirresolución)? / Fecha: 2026-11-27
// Copied from prototypes/spike-agua-metodo-unico/sim/Water.cs (catalogue: «Agua 2D explícita», float32, adaptive CFL dt per substep).
// Used here only as the fine reference (0.5 m). Known defects: float32 (closure ~1e-9, not exact); sparse and dense differ in hash.
using Base.Valle;

namespace Base;

public sealed class RefWater : IWater
{
    public string Name { get; }
    public int Threads { get; set; }
    public readonly int Nx, Ny, TilesX, TilesY, T;
    public readonly float Dx;
    public readonly float[] Z, D, Qx, Qy;
    private readonly AguaP A;
    private readonly Grid _t;
    private readonly float[] _tileMax;
    private readonly byte[] _inP, _wasInP;
    private readonly double[] _tileSink;
    private readonly int[] _plist;
    private int _pcount;
    private readonly List<int> _inlet;
    private readonly HashSet<int> _forced = new();
    private readonly int[] _ctl;
    private readonly double[] _ctlAcc;
    private double _vin, _rain;
    private float _maxDepth;
    private long _substeps, _cells;
    private float _lastWorldDt = 1;

    public RefWater(string name, Grid t, AguaP a, int threads, int[] ctl, int tile = 32)
    {
        Name = name; _t = t; A = a; Threads = threads; Nx = t.Nx; Ny = t.Ny; Dx = t.Cell; Z = t.Z; T = tile;
        TilesX = (Nx + T - 1) / T; TilesY = (Ny + T - 1) / T;
        long n = (long)Nx * Ny; D = new float[n]; Qx = new float[n]; Qy = new float[n];
        int nt = TilesX * TilesY; _tileMax = new float[nt]; _inP = new byte[nt]; _wasInP = new byte[nt]; _tileSink = new double[nt]; _plist = new int[nt];
        _inlet = Water2.InletCells(t);
        foreach (int c in _inlet) _forced.Add((c / Nx / T) * TilesX + (c % Nx) / T);
        _ctl = ctl; _ctlAcc = new double[ctl.Length];
        _maxDepth = a.profundidad_activa_m;
    }

    public void InitChannel(float q)
    {
        float h = Water2.NormalDepth(_t.P, A, q);
        // the initial water enters the ledger as «rain» so that the closure counts it (the first fid run did not: closure −2.5e-2)
        for (int y = 0; y < Ny; y++) for (int x = 0; x < Nx; x++) if (_t.IsChannel(x, y)) { long i = (long)y * Nx + x; _rain += (h - D[i]) * (double)Dx * Dx; Set(i, h); }
    }

    private void Set(long i, float d) { D[i] = d; int t = (int)((i / Nx / T) * TilesX + (i % Nx) / T); if (d > _tileMax[t]) _tileMax[t] = d; if (d > _maxDepth) _maxDepth = d; }

    public void Rain(Func<int, int, float> f)
    {
        for (int y = 0; y < Ny; y++) for (int x = 0; x < Nx; x++) { float v = f(x, y); if (v > 0) { long i = (long)y * Nx + x; Set(i, D[i] + v); _rain += v * (double)Dx * Dx; } }
    }

    public void Advance(float worldDt, float q)
    {
        Array.Clear(_ctlAcc); _lastWorldDt = worldDt;
        float t = 0;
        while (t < worldDt - 1e-4f)
        {
            float h = MathF.Max(_maxDepth, 0.02f);
            float dt = MathF.Min(Math.Clamp(A.alfa_cfl * Dx / MathF.Sqrt(A.g * h), A.dt_min_s, A.dt_max_s), worldDt - t);
            Step(dt, q); t += dt; _substeps++;
        }
    }

    private void Step(float dt, float q)
    {
        BuildProcessList();
        var opt = new ParallelOptions { MaxDegreeOfParallelism = Threads };
        Parallel.For(0, _pcount, opt, k => Flux(_plist[k], dt));
        Parallel.For(0, _pcount, opt, k => Depth(_plist[k], dt));
        for (int k = 0; k < _ctl.Length; k++) { double s = 0; int x = _ctl[k]; for (int y = 0; y < Ny; y++) s += Qx[(long)y * Nx + x]; _ctlAcc[k] += s * Dx * dt; }
        if (q > 0)
        {
            float add = q * dt / (_inlet.Count * Dx * Dx);
            foreach (int c in _inlet) { D[c] += add; int tt = (c / Nx / T) * TilesX + (c % Nx) / T; if (D[c] > _tileMax[tt]) _tileMax[tt] = D[c]; }
            _vin += (double)q * dt;
        }
        float m = 0; for (int k = 0; k < _pcount; k++) m = MathF.Max(m, _tileMax[_plist[k]]);
        _maxDepth = MathF.Max(m, A.profundidad_activa_m);
    }

    private void BuildProcessList()
    {
        int nt = TilesX * TilesY; Array.Copy(_inP, _wasInP, nt); Array.Clear(_inP, 0, nt);
        for (int ty = 0; ty < TilesY; ty++) for (int tx = 0; tx < TilesX; tx++)
        {
            int t = ty * TilesX + tx;
            if (_tileMax[t] > A.profundidad_activa_m || _forced.Contains(t))
            {
                _inP[t] = 1; if (tx > 0) _inP[t - 1] = 1; if (tx + 1 < TilesX) _inP[t + 1] = 1; if (ty > 0) _inP[t - TilesX] = 1; if (ty + 1 < TilesY) _inP[t + TilesX] = 1;
            }
        }
        int n = 0; long cells = 0;
        for (int t = 0; t < nt; t++)
        {
            int tx = t % TilesX, ty = t / TilesX, x0 = tx * T, y0 = ty * T, x1 = Math.Min(x0 + T, Nx), y1 = Math.Min(y0 + T, Ny);
            if (_inP[t] == 1) { _plist[n++] = t; cells += (long)(x1 - x0) * (y1 - y0); }
            else if (_wasInP[t] == 1) for (int y = y0; y < y1; y++) { Array.Clear(Qx, y * Nx + x0, x1 - x0); Array.Clear(Qy, y * Nx + x0, x1 - x0); }
        }
        _pcount = n; _cells = cells;
    }

    private void Flux(int t, float dt)
    {
        int tx = t % TilesX, ty = t / TilesX, x0 = tx * T, y0 = ty * T, x1 = Math.Min(x0 + T, Nx), y1 = Math.Min(y0 + T, Ny);
        float g = A.g, n2 = A.manning_n * A.manning_n, hmin = A.profundidad_min_flujo_m, dx = Dx;
        bool eastOk = tx + 1 >= TilesX || _inP[t + 1] == 1, southOk = ty + 1 >= TilesY || _inP[t + TilesX] == 1;
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                long i = (long)y * Nx + x; float zi = Z[i], di = D[i];
                Qx[i] = x + 1 < Nx && (x + 1 < x1 || eastOk) ? Face(Qx[i], zi, di, Z[i + 1], D[i + 1], g, n2, hmin, dt, dx) : 0f;
                Qy[i] = y + 1 < Ny && (y + 1 < y1 || southOk) ? Face(Qy[i], zi, di, Z[i + Nx], D[i + Nx], g, n2, hmin, dt, dx) : 0f;
            }
    }

    private static float Face(float q, float zi, float di, float zj, float dj, float g, float n2, float hmin, float dt, float dx)
    {
        float ei = zi + di, ej = zj + dj, hf = MathF.Max(ei, ej) - MathF.Max(zi, zj);
        if (hf <= hmin) return 0f;
        float slope = (ej - ei) / dx;
        float qn = (q - g * hf * dt * slope) / (1f + g * dt * n2 * MathF.Abs(q) / (hf * hf * MathF.Cbrt(hf)));
        float cap = (qn > 0f ? di : dj) * dx / (4f * dt);
        return Math.Clamp(qn, -cap, cap);
    }

    private void Depth(int t, float dt)
    {
        int tx = t % TilesX, ty = t / TilesX, x0 = tx * T, y0 = ty * T, x1 = Math.Min(x0 + T, Nx), y1 = Math.Min(y0 + T, Ny);
        float k = dt / Dx, mx = 0f; double sink = 0;
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                long i = (long)y * Nx + x;
                float d = D[i] + k * ((x > 0 ? Qx[i - 1] : 0f) + (y > 0 ? Qy[i - Nx] : 0f) - Qx[i] - Qy[i]);
                if (d < 0f) d = 0f;
                if (x == Nx - 1 && d > 0f) { sink += d; d = 0f; }
                D[i] = d; if (d > mx) mx = d;
            }
        _tileMax[t] = mx; _tileSink[t] += sink * (double)Dx * Dx;
    }

    public double QAt(int k) => _ctlAcc[k] / _lastWorldDt;
    public float DepthAt(int x, int y) => D[(long)y * Nx + x];
    public double TotalVolumeM3() { double s = 0; foreach (var d in D) s += d; return s * Dx * Dx; }
    public long Imbalance() => long.MinValue;
    public double Closure() { double o = 0; foreach (var s in _tileSink) o += s; return (_vin + _rain - o - TotalVolumeM3()) / Math.Max(1, _vin + _rain); }
    public ulong Hash() => Water2.Fnv(Water2.Fnv(Water2.Fnv(Water2.FnvSeed, D), Qx), Qy);
    public string Info() => $"cells_processed={_cells:N0} substeps_total={_substeps} closure={Closure():0.0e+0}";
}
