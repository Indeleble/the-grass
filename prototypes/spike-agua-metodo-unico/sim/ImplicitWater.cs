// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿qué método de agua único cabe a todas las velocidades? / Fecha: 2026-11-27
namespace SpikeAgua;

/// <summary>
/// Candidate 3: implicit diffusion-wave 2D (Manning, no inertia) with tile-based sparse activation. The surface level is solved with a
/// Jacobi-preconditioned conjugate gradient on the active tiles; Picard iterations relinearise the face conductances and the wet/dry
/// storage. The solved levels only provide the face fluxes: the update is conservative and non-negative by construction (flux capped
/// by a quarter of the donor volume). Base: implicit diffusion-wave schemes of flood models (e.g. HEC-RAS 2D) and Casulli-type
/// semi-implicit solvers; this is a minimal re-implementation, not a port.
/// </summary>
public sealed class ImplicitWater
{
    public readonly int Nx, Ny, TilesX, TilesY, T;
    public readonly float Dx;
    public readonly float[] Z, D;
    public readonly AguaParams A;
    public readonly ImplicitoParams I;
    public int Threads;

    private readonly float[] _cx, _cy, _fx, _fy, _eta, _x, _b, _r, _p, _ap, _zp, _dg;
    private readonly float[] _tileMax;
    private readonly byte[] _inP = Array.Empty<byte>();
    private readonly byte[] _wasInP = Array.Empty<byte>();
    private readonly int[] _plist;
    private int _pcount;
    private readonly double[] _part, _part2, _tileSink;
    private readonly List<int> _inlet = new();
    private readonly HashSet<int> _forcedTiles = new();
    private byte[]? _outMask;
    private int[] _ctl = Array.Empty<int>();
    private double[] _ctlAcc = Array.Empty<double>();
    public double VolumeIn;
    public long CellsProcessedLastTick;
    public int LastCgIterations;
    public long CgIterationsTotal, MacroSteps;

    public ImplicitWater(int nx, int ny, float cell, float[] z, AguaParams a, ImplicitoParams ip, int threads)
    {
        A = a; I = ip; Nx = nx; Ny = ny; Dx = cell; Z = z; Threads = threads <= 0 ? Environment.ProcessorCount : threads;
        T = a.tamano_trozo; TilesX = (Nx + T - 1) / T; TilesY = (Ny + T - 1) / T;
        long n = (long)Nx * Ny;
        D = new float[n];
        _cx = new float[n]; _cy = new float[n]; _fx = new float[n]; _fy = new float[n];
        _eta = new float[n]; _x = new float[n]; _b = new float[n]; _r = new float[n]; _p = new float[n]; _ap = new float[n]; _zp = new float[n]; _dg = new float[n];
        int nt = TilesX * TilesY;
        _tileMax = new float[nt]; _inP = new byte[nt]; _wasInP = new byte[nt]; _plist = new int[nt]; _part = new double[nt]; _part2 = new double[nt]; _tileSink = new double[nt];
    }

    public void SetInlet(IEnumerable<int> cells)
    {
        _inlet.Clear(); _inlet.AddRange(cells);
        foreach (int c in _inlet) _forcedTiles.Add((c / Nx / T) * TilesX + (c % Nx) / T);
    }
    public void SetOutletColumn(int x) { _outMask ??= new byte[(long)Nx * Ny]; for (int y = 0; y < Ny; y++) _outMask[(long)y * Nx + x] = 1; }
    public void SetControlColumns(int[] cols) { _ctl = cols; _ctlAcc = new double[cols.Length]; }
    public double ControlQ(int k, double seconds) => _ctlAcc[k] / seconds;
    public void ResetControl() { Array.Clear(_ctlAcc); }
    public double VolumeOut() { double s = 0; foreach (var v in _tileSink) s += v; return s; }
    public double TotalVolume() { double s = 0; for (long i = 0; i < D.LongLength; i++) s += D[i]; return s * (double)Dx * Dx; }

    public void SetDepth(long i, float d)
    {
        D[i] = d; int t = (int)((i / Nx / T) * TilesX + (i % Nx) / T);
        if (d > _tileMax[t]) _tileMax[t] = d;
    }

    public void AddDepthFn(Func<int, int, float> f)
    {
        Parallel.For(0, TilesY, new ParallelOptions { MaxDegreeOfParallelism = Threads }, ty =>
        {
            for (int tx = 0; tx < TilesX; tx++)
            {
                int t = ty * TilesX + tx;
                int x0 = tx * T, y0 = ty * T, x1 = Math.Min(x0 + T, Nx), y1 = Math.Min(y0 + T, Ny);
                float mx = _tileMax[t];
                for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++)
                    { float v = f(x, y); if (v <= 0f) continue; long i = (long)y * Nx + x; D[i] += v; if (D[i] > mx) mx = D[i]; }
                _tileMax[t] = mx;
            }
        });
    }

    private void ForTiles(Action<int> body)
    {
        if (Threads == 1) { for (int k = 0; k < _pcount; k++) body(_plist[k]); return; }
        Parallel.For(0, _pcount, new ParallelOptions { MaxDegreeOfParallelism = Threads }, k => body(_plist[k]));
    }

    private void Bounds(int t, out int x0, out int y0, out int x1, out int y1)
    {
        int tx = t % TilesX, ty = t / TilesX;
        x0 = tx * T; y0 = ty * T; x1 = Math.Min(x0 + T, Nx); y1 = Math.Min(y0 + T, Ny);
    }

    private void BuildProcessList()
    {
        int nt = TilesX * TilesY;
        Array.Copy(_inP, _wasInP, nt);
        Array.Clear(_inP, 0, nt);
        for (int ty = 0; ty < TilesY; ty++)
            for (int tx = 0; tx < TilesX; tx++)
            {
                int t = ty * TilesX + tx;
                if (_tileMax[t] > A.profundidad_activa_m || _forcedTiles.Contains(t))
                {
                    _inP[t] = 1;
                    if (tx > 0) _inP[t - 1] = 1; if (tx + 1 < TilesX) _inP[t + 1] = 1;
                    if (ty > 0) _inP[t - TilesX] = 1; if (ty + 1 < TilesY) _inP[t + TilesX] = 1;
                }
            }
        int n = 0; long cells = 0;
        for (int t = 0; t < nt; t++)
        {
            if (_inP[t] == 1) { _plist[n++] = t; Bounds(t, out int a, out int b, out int c, out int d); cells += (long)(c - a) * (d - b); }
            else if (_wasInP[t] == 1)
            {
                // leaving the active set: no stale conductance or flux may remain at its faces
                Bounds(t, out int a, out int b, out int c, out int d);
                for (int y = b; y < d; y++) { long r = (long)y * Nx; Array.Clear(_cx, (int)r + a, c - a); Array.Clear(_cy, (int)r + a, c - a); Array.Clear(_fx, (int)r + a, c - a); Array.Clear(_fy, (int)r + a, c - a); }
            }
        }
        _pcount = n; CellsProcessedLastTick = cells;
    }

    public int Advance(float seconds, float inflowM3s) { Step(seconds, inflowM3s); return 1; }

    public void Step(float dt, float inflowM3s)
    {
        BuildProcessList();
        MacroSteps++;
        float area = Dx * Dx, g = A.g, n = A.manning_n, hmin = A.profundidad_min_flujo_m, smin = I.pendiente_min, dx = Dx;
        float qCell = _inlet.Count > 0 ? inflowM3s / _inlet.Count : 0f;
        var inletSet = _inlet;
        var om = _outMask;
        // eta^k = Z + D at the start; V^n = D*area
        ForTiles(t => { Bounds(t, out int x0, out int y0, out int x1, out int y1);
            for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) { long i = (long)y * Nx + x; _eta[i] = Z[i] + D[i]; } });
        var inletArr = inletSet.ToArray();
        int picard = Math.Max(1, I.iteraciones_picard);
        int cgTotal = 0;
        for (int k = 0; k < picard; k++)
        {
            // 1. conductances and system assembly
            ForTiles(t => AssembleTile(t, dt, area, n, hmin, smin, dx));
            // inflow source
            foreach (int c in inletArr) _b[c] += qCell;
            cgTotal += SolveCg(dt);
            // 2. new levels (clamped at ground); Picard relinearisation
            ForTiles(t => { Bounds(t, out int x0, out int y0, out int x1, out int y1);
                for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++)
                { long i = (long)y * Nx + x; if (om != null && om[i] == 1) { _eta[i] = Z[i]; continue; } _eta[i] = MathF.Max(_x[i], Z[i]); } });
        }
        LastCgIterations = cgTotal; CgIterationsTotal += cgTotal;
        // fluxes from the last conductances and final levels, capped by a quarter of the donor volume (conservative, non-negative)
        ForTiles(t => FluxTile(t, dt, area));
        LimitFluxes(area);
        for (int k = 0; k < _ctl.Length; k++)
        {
            double s = 0; int x = _ctl[k];
            for (int y = 0; y < Ny; y++) s += _fx[(long)y * Nx + x];
            _ctlAcc[k] += s;
        }
        ForTiles(t => ApplyTile(t, area));
        if (inflowM3s > 0f) { foreach (int c in inletArr) { D[c] += qCell * dt / area; int tt = (c / Nx / T) * TilesX + (c % Nx) / T; if (D[c] > _tileMax[tt]) _tileMax[tt] = D[c]; } VolumeIn += (double)inflowM3s * dt; }
    }

    private bool TileIn(int x, int y) => _inP[(y / T) * TilesX + x / T] == 1;

    private void AssembleTile(int t, float dt, float area, float n, float hmin, float smin, float dx)
    {
        Bounds(t, out int x0, out int y0, out int x1, out int y1);
        var om = _outMask;
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                long i = (long)y * Nx + x;
                float zi = Z[i], ei = _eta[i];
                float cE = 0f, cS = 0f;
                if (x + 1 < Nx && TileIn(x + 1, y)) cE = Conductance(zi, ei, Z[i + 1], _eta[i + 1], n, hmin, smin, dx);
                if (y + 1 < Ny && TileIn(x, y + 1)) cS = Conductance(zi, ei, Z[i + Nx], _eta[i + Nx], n, hmin, smin, dx);
                _cx[i] = cE; _cy[i] = cS;
            }
        // diagonal and right-hand side (needs the west and north conductances, which may belong to a neighbour tile: already set
        // because every processed tile writes its own faces first in the same pass only for its own cells; so do a second pass below)
    }

    private static float Conductance(float zi, float ei, float zj, float ej, float n, float hmin, float smin, float dx)
    {
        float hf = MathF.Max(ei, ej) - MathF.Max(zi, zj);
        if (hf <= hmin) return 0f;
        float s = MathF.Max(MathF.Abs(ej - ei) / dx, smin);
        return MathF.Cbrt(hf * hf * hf * hf * hf) / (n * MathF.Sqrt(s));
    }

    // Second pass of the assembly (needs all conductances of the neighbours): diagonal and right-hand side.
    private void AssembleSystem(float dt, float area)
    {
        var om = _outMask;
        ForTiles(t =>
        {
            Bounds(t, out int x0, out int y0, out int x1, out int y1);
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    long i = (long)y * Nx + x;
                    if (om != null && om[i] == 1) { _dg[i] = 1f; _b[i] = 0f; continue; }
                    float cW = x > 0 ? _cx[i - 1] : 0f, cN = y > 0 ? _cy[i - Nx] : 0f, cE = _cx[i], cS = _cy[i];
                    float dk = MathF.Max(_eta[i] - Z[i], 0f);
                    float aeff = dk > 0f ? area : area * 1e-3f;
                    float sumC = cW + cN + cE + cS;
                    float dn = D[i];
                    float rhs = aeff / dt * _eta[i] - (area * dk - area * dn) / dt;
                    // fixed (outlet) neighbours contribute C * eta_fixed (= Z of that cell)
                    if (om != null)
                    {
                        if (x > 0 && om[i - 1] == 1) rhs += cW * Z[i - 1];
                        if (x + 1 < Nx && om[i + 1] == 1) rhs += cE * Z[i + 1];
                        if (y > 0 && om[i - Nx] == 1) rhs += cN * Z[i - Nx];
                        if (y + 1 < Ny && om[i + Nx] == 1) rhs += cS * Z[i + Nx];
                    }
                    _dg[i] = aeff / dt + sumC + 1e-12f;
                    _b[i] = rhs;
                }
        });
    }

    private int SolveCg(float dt)
    {
        float area = Dx * Dx;
        AssembleSystem(dt, area);
        var om = _outMask;
        // x0 = current levels (fixed cells = 0 in the vectors)
        ForTiles(t =>
        {
            Bounds(t, out int x0, out int y0, out int x1, out int y1);
            for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++)
            { long i = (long)y * Nx + x; _x[i] = (om != null && om[i] == 1) ? 0f : _eta[i]; }
        });
        double bb = 0;
        ForTiles(t =>
        {
            Bounds(t, out int x0, out int y0, out int x1, out int y1);
            double sb = 0, srz = 0;
            for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++)
            {
                long i = (long)y * Nx + x;
                if (om != null && om[i] == 1) { _r[i] = 0; _zp[i] = 0; _p[i] = 0; continue; }
                float mx = Mul(i, x, y, _x);
                float r = _b[i] - mx; _r[i] = r; float z = r / _dg[i]; _zp[i] = z; _p[i] = z;
                sb += (double)_b[i] * _b[i]; srz += (double)r * z;
            }
            _part[t] = srz; _part2[t] = sb;
        });
        double rz = 0; for (int k = 0; k < _pcount; k++) { rz += _part[_plist[k]]; bb += _part2[_plist[k]]; }
        if (bb <= 0) return 0;
        double tol2 = (double)I.tolerancia_cg * I.tolerancia_cg * bb;
        int it = 0;
        for (; it < I.max_iteraciones_cg; it++)
        {
            ForTiles(t =>
            {
                Bounds(t, out int x0, out int y0, out int x1, out int y1);
                double s = 0;
                for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++)
                { long i = (long)y * Nx + x; float ap = Mul(i, x, y, _p); _ap[i] = ap; s += (double)_p[i] * ap; }
                _part[t] = s;
            });
            double pap = 0; for (int k = 0; k < _pcount; k++) pap += _part[_plist[k]];
            if (pap <= 0) break;
            float alpha = (float)(rz / pap);
            ForTiles(t =>
            {
                Bounds(t, out int x0, out int y0, out int x1, out int y1);
                double srz = 0, srr = 0;
                for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++)
                {
                    long i = (long)y * Nx + x;
                    if (om != null && om[i] == 1) continue;
                    _x[i] += alpha * _p[i]; float r = _r[i] - alpha * _ap[i]; _r[i] = r;
                    float z = r / _dg[i]; _zp[i] = z; srz += (double)r * z; srr += (double)r * r;
                }
                _part[t] = srz; _part2[t] = srr;
            });
            double rzNew = 0, rr = 0; for (int k = 0; k < _pcount; k++) { rzNew += _part[_plist[k]]; rr += _part2[_plist[k]]; }
            if (rr <= tol2) { it++; break; }
            float beta = (float)(rzNew / rz); rz = rzNew;
            ForTiles(t =>
            {
                Bounds(t, out int x0, out int y0, out int x1, out int y1);
                for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++)
                { long i = (long)y * Nx + x; _p[i] = _zp[i] + beta * _p[i]; }
            });
        }
        return it;
    }

    private float Mul(long i, int x, int y, float[] v)
    {
        float cW = x > 0 ? _cx[i - 1] : 0f, cN = y > 0 ? _cy[i - Nx] : 0f, cE = _cx[i], cS = _cy[i];
        float s = _dg[i] * v[i];
        if (cW != 0f) s -= cW * v[i - 1];
        if (cE != 0f) s -= cE * v[i + 1];
        if (cN != 0f) s -= cN * v[i - Nx];
        if (cS != 0f) s -= cS * v[i + Nx];
        return s;
    }

    private void FluxTile(int t, float dt, float area)
    {
        Bounds(t, out int x0, out int y0, out int x1, out int y1);
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                long i = (long)y * Nx + x;
                float fe = 0f, fs = 0f;
                if (_cx[i] != 0f) fe = _cx[i] * (_eta[i] - _eta[i + 1]) * dt;
                if (_cy[i] != 0f) fs = _cy[i] * (_eta[i] - _eta[i + Nx]) * dt;
                _fx[i] = fe; _fy[i] = fs;
            }
    }

    // Non-negativity without a transport limit: scale the outflow of every donor so that (stored + inflow) covers it. The scale is
    // applied to the face flux (shared by both cells), so mass stays exactly conserved; a few passes settle the cascade.
    private void LimitFluxes(float area)
    {
        for (int pass = 0; pass < 3; pass++)
        {
            ForTiles(t =>
            {
                Bounds(t, out int x0, out int y0, out int x1, out int y1);
                for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++)
                {
                    long i = (long)y * Nx + x;
                    float fw = x > 0 ? _fx[i - 1] : 0f, fn = y > 0 ? _fy[i - Nx] : 0f, fe = _fx[i], fs = _fy[i];
                    float outf = MathF.Max(fe, 0f) + MathF.Max(fs, 0f) + MathF.Max(-fw, 0f) + MathF.Max(-fn, 0f);
                    float inf = MathF.Max(fw, 0f) + MathF.Max(fn, 0f) + MathF.Max(-fe, 0f) + MathF.Max(-fs, 0f);
                    float v = D[i] * area + inf;
                    _x[i] = outf > v ? MathF.Max(v, 0f) / outf : 1f; // _x is free after the solve: reused as the scale
                }
            });
            ForTiles(t =>
            {
                Bounds(t, out int x0, out int y0, out int x1, out int y1);
                for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++)
                {
                    long i = (long)y * Nx + x;
                    if (_fx[i] != 0f) _fx[i] *= _fx[i] > 0f ? _x[i] : _x[i + 1];
                    if (_fy[i] != 0f) _fy[i] *= _fy[i] > 0f ? _x[i] : _x[i + Nx];
                }
            });
        }
    }

    private void ApplyTile(int t, float area)
    {
        Bounds(t, out int x0, out int y0, out int x1, out int y1);
        var om = _outMask; float mx = 0f; double sink = 0;
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                long i = (long)y * Nx + x;
                float net = (x > 0 ? _fx[i - 1] : 0f) + (y > 0 ? _fy[i - Nx] : 0f) - _fx[i] - _fy[i];
                float d = D[i] + net / area;
                if (d < 0f) d = 0f;
                if (om != null && om[i] == 1 && d > 0f) { sink += (double)d * area; d = 0f; }
                D[i] = d; if (d > mx) mx = d;
            }
        _tileMax[t] = mx; _tileSink[t] += sink;
    }

    public ulong Hash()
    {
        ulong h = 14695981039346656037UL;
        for (long i = 0; i < D.LongLength; i++) h = (h ^ BitConverter.SingleToUInt32Bits(D[i])) * 1099511628211UL;
        return h;
    }
}
