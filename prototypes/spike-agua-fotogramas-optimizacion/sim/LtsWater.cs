// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿el paso local en el tiempo por clase de profundidad hace caber la tormenta, con balance entero exacto y determinista? / Fecha: 2026-11-27
// Candidate L (S5): the 2 m integer water of IntWater (CPU twin of G) with LOCAL TIME STEPPING per tile.
//  - The world step is split into n fine substeps (global CFL from the deepest water, as G), rounded up to a multiple of 2^Lmax.
//  - Every A fine substeps (the activation window, A = 2^Lmax) each processed tile gets a level L in 0..Lmax from its own deepest
//    water: its CFL step allows 2^L fine substeps. The level is then lowered to the minimum of the 3×3 tile neighbourhood (a deep tile
//    makes its neighbours fine too), so a face between tiles of different levels is always handled at the finer rate.
//  - A face of level Lf (interior: the tile's level; border: the min of both tiles) is evaluated at fine substeps k with
//    k % 2^Lf == 0, with dt·2^Lf, and moves a whole number of units between its two cells at once.
//  - All faces evaluated at substep k read the same snapshot of V (gather update afterwards), and each takes at most 1/4 of the donor:
//    no cell goes negative, the balance is exact in integers and the result does not depend on the thread count.
// Same face function, units, carry, activation and outlet as IntWater; only when (and with which dt) a face moves changes.
using Base.Valle;

namespace Base;

public sealed class LtsWater : IWater
{
    public string Name { get; }
    public int Threads { get; set; }
    public readonly int Nx, Ny, TilesX, TilesY, T, A, Lmax;
    public readonly float Dx;
    public readonly float[] Z, Qx, Qy, Rx, Ry;
    public readonly int[] V, Mx, My;
    private readonly AguaP P;
    private readonly Grid _t;
    private readonly double _unitM3, _area;
    private readonly int _activeU;
    private readonly int[] _tileMaxU;
    private readonly byte[] _proc, _wasProc, _forced, _lvRaw, _lv;
    private readonly long[] _tileSink;
    private readonly int[] _plist;
    private readonly long[] _tileEvals;
    private int _pcount;
    private readonly int[] _inlet;
    private readonly int[] _ctl;
    private readonly long[] _ctlUnits;
    private double _inCarry;
    private float _lastWorldDt = 1;
    public long UnitsIn, UnitsRain;
    public int SubstepsLastStep;
    public long CellFaceEvalsLastStep, CellSubstepsEquivLastStep;
    private readonly long[] _levelHist;

    /// <summary>Absolute CFL margin (m) used for the tile levels; the global count keeps margen_cfl_m.</summary>
    public readonly float LevelMarginM;

    public LtsWater(string name, Grid t, AguaP p, int levels, int threads, int[] ctl, float? levelMarginM = null)
    {
        Name = name; _t = t; P = p; Threads = threads; Nx = t.Nx; Ny = t.Ny; Dx = t.Cell; Z = t.Z; T = p.tamano_trozo; Lmax = levels;
        LevelMarginM = levelMarginM ?? p.margen_cfl_m;
        A = 1 << Lmax;
        if (T < A) throw new ArgumentException("tile must be >= activation window 2^Lmax");
        _unitM3 = p.UnitM3; _area = (double)Dx * Dx;
        _activeU = (int)Math.Ceiling(p.profundidad_activa_m * _area / _unitM3);
        TilesX = (Nx + T - 1) / T; TilesY = (Ny + T - 1) / T;
        long n = (long)Nx * Ny;
        V = new int[n]; Mx = new int[n]; My = new int[n]; Qx = new float[n]; Qy = new float[n]; Rx = new float[n]; Ry = new float[n];
        int nt = TilesX * TilesY;
        _tileMaxU = new int[nt]; _proc = new byte[nt]; _wasProc = new byte[nt]; _forced = new byte[nt]; _tileSink = new long[nt]; _plist = new int[nt];
        _lvRaw = new byte[nt]; _lv = new byte[nt]; _tileEvals = new long[nt]; _levelHist = new long[Lmax + 1];
        _inlet = Water2.InletCells(t).ToArray();
        foreach (int c in _inlet) _forced[TileOf(c)] = 1;
        _ctl = ctl; _ctlUnits = new long[ctl.Length];
    }

    private int TileOf(long i) => (int)((i / Nx / T) * TilesX + (i % Nx) / T);
    public float DepthOfUnits(int u) => (float)(u * _unitM3 / _area);
    public int UnitsOfDepth(float d) => (int)Math.Round(d * _area / _unitM3);

    public void InitChannel(float q)
    {
        int u = UnitsOfDepth(Water2.NormalDepth(_t.P, P, q));
        for (int y = 0; y < Ny; y++) for (int x = 0; x < Nx; x++) if (_t.IsChannel(x, y)) { long i = (long)y * Nx + x; UnitsRain += u - V[i]; SetUnits(i, u); }
    }

    public void SetUnits(long i, int u) { V[i] = u; int t = TileOf(i); if (u > _tileMaxU[t]) _tileMaxU[t] = u; }

    public void Rain(Func<int, int, float> f)
    {
        var tl = new long[TilesY];
        Parallel.For(0, TilesY, new ParallelOptions { MaxDegreeOfParallelism = Threads }, ty =>
        {
            long sum = 0;
            for (int y = ty * T; y < Math.Min(Ny, ty * T + T); y++)
                for (int x = 0; x < Nx; x++)
                {
                    float d = f(x, y); if (d <= 0) continue;
                    int u = (int)Math.Round(d * _area / _unitM3); long i = (long)y * Nx + x; V[i] += u; sum += u;
                    int t = TileOf(i); if (V[i] > _tileMaxU[t]) _tileMaxU[t] = V[i];
                }
            tl[ty] = sum;
        });
        foreach (var s in tl) UnitsRain += s;
    }

    public int MaxUnits() { int m = 0; foreach (var u in _tileMaxU) if (u > m) m = u; return m; }

    public void Advance(float worldDt, float q)
    {
        _lastWorldDt = worldDt; Array.Clear(_ctlUnits); Array.Clear(_tileEvals);
        int n = P.Substeps(worldDt, Dx, DepthOfUnits(MaxUnits()));
        n = (n + A - 1) / A * A; // whole activation windows: a coarse tile never steps past the end of the world step
        float dt = worldDt / n;
        long evals = 0;
        for (int k = 0; k < n; k++)
        {
            if (k % A == 0) { BuildProcessList(); AssignLevels(dt); }
            evals += Substep(k, dt);
            AddInlet(InletUnits(q, dt));
        }
        SubstepsLastStep = n; CellFaceEvalsLastStep = evals;
        long tileSub = 0; foreach (var e in _tileEvals) tileSub += e; CellSubstepsEquivLastStep = tileSub * T * T;
    }

    public int InletUnits(float q, float dt)
    {
        if (q <= 0f || _inlet.Length == 0) return 0;
        _inCarry += (double)q * dt / _unitM3; long u = (long)Math.Floor(_inCarry); _inCarry -= u; return (int)u;
    }

    private void AddInlet(int u)
    {
        if (u == 0) return;
        UnitsIn += u; int each = u / _inlet.Length, extra = u % _inlet.Length;
        for (int k = 0; k < _inlet.Length; k++) { int c = _inlet[k]; V[c] += each + (k < extra ? 1 : 0); int t = TileOf(c); if (V[c] > _tileMaxU[t]) _tileMaxU[t] = V[c]; }
    }

    private void BuildProcessList()
    {
        int nt = TilesX * TilesY; Array.Copy(_proc, _wasProc, nt); Array.Clear(_proc, 0, nt);
        for (int ty = 0; ty < TilesY; ty++) for (int tx = 0; tx < TilesX; tx++)
        {
            int t = ty * TilesX + tx;
            if (_tileMaxU[t] > _activeU || _forced[t] == 1)
            {
                _proc[t] = 1; if (tx > 0) _proc[t - 1] = 1; if (tx + 1 < TilesX) _proc[t + 1] = 1; if (ty > 0) _proc[t - TilesX] = 1; if (ty + 1 < TilesY) _proc[t + TilesX] = 1;
            }
        }
        int c = 0;
        for (int t = 0; t < nt; t++)
        {
            if (_proc[t] == 1) _plist[c++] = t;
            else if (_wasProc[t] == 1) ZeroFaces(t);
        }
        _pcount = c;
    }

    /// <summary>Level per processed tile from its own CFL (same formula and margins as the global count), then min over the 3×3 tiles.</summary>
    private void AssignLevels(float dtFine)
    {
        for (int k = 0; k < _pcount; k++)
        {
            int t = _plist[k];
            // own CFL step with the same formula as the global count; the absolute margin can be set apart (sensitivity run)
            float h = MathF.Max(DepthOfUnits(_tileMaxU[t]) * (1f + P.margen_cfl_relativo) + LevelMarginM, 0.02f);
            float dtOwn = Math.Clamp(P.alfa_cfl * Dx / MathF.Sqrt(P.g * h), P.dt_min_s, P.dt_max_s);
            int allowed = (int)MathF.Floor(dtOwn / dtFine);                   // fine substeps per own step
            int lv = 0; while (lv < Lmax && (2 << lv) <= allowed) lv++;
            _lvRaw[t] = (byte)lv;
        }
        for (int k = 0; k < _pcount; k++)
        {
            int t = _plist[k], tx = t % TilesX, ty = t / TilesX; int m = _lvRaw[t];
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
            {
                int x = tx + dx, y = ty + dy; if (x < 0 || y < 0 || x >= TilesX || y >= TilesY) continue;
                int u = y * TilesX + x; if (_proc[u] == 1 && _lvRaw[u] < m) m = _lvRaw[u];
            }
            _lv[t] = (byte)m; _levelHist[m]++;
        }
    }

    private static bool Due(int k, int level) => (k & ((1 << level) - 1)) == 0;

    private long Substep(int k, float dt)
    {
        var opt = new ParallelOptions { MaxDegreeOfParallelism = Threads };
        long[] ev = new long[_pcount];
        if (Threads == 1) { for (int j = 0; j < _pcount; j++) ev[j] = Flux(_plist[j], k, dt); for (int j = 0; j < _pcount; j++) Volume(_plist[j], k); }
        else { Parallel.For(0, _pcount, opt, j => ev[j] = Flux(_plist[j], k, dt)); Parallel.For(0, _pcount, opt, j => Volume(_plist[j], k)); }
        for (int c = 0; c < _ctl.Length; c++)
        {
            long s = 0; int x = _ctl[c]; int tx = x / T;
            for (int y = 0; y < Ny; y++) { int t = (y / T) * TilesX + tx; if (_proc[t] == 1 && FaceDueE(t, x, k)) s += Mx[(long)y * Nx + x]; }
            _ctlUnits[c] += s;
        }
        long sum = 0; foreach (var e in ev) sum += e; return sum;
    }

    /// <summary>Level of the east face of column x in tile t (−1 = closed), and whether it moves at fine substep k.</summary>
    private int LevelE(int t, int x)
    {
        int tx = t % TilesX; if (x + 1 >= Nx) return -1;
        if (x + 1 < Math.Min(tx * T + T, Nx)) return _lv[t];
        return _proc[t + 1] == 1 ? Math.Min(_lv[t], _lv[t + 1]) : -1;
    }
    private int LevelS(int t, int y)
    {
        int ty = t / TilesX; if (y + 1 >= Ny) return -1;
        if (y + 1 < Math.Min(ty * T + T, Ny)) return _lv[t];
        return _proc[t + TilesX] == 1 ? Math.Min(_lv[t], _lv[t + TilesX]) : -1;
    }
    private bool FaceDueE(int t, int x, int k) { int l = LevelE(t, x); return l >= 0 && Due(k, l); }

    private void ZeroFaces(int t)
    {
        int tx = t % TilesX, ty = t / TilesX, x0 = tx * T, y0 = ty * T, x1 = Math.Min(x0 + T, Nx), y1 = Math.Min(y0 + T, Ny);
        for (int y = y0; y < y1; y++)
        {
            int r = y * Nx + x0, w = x1 - x0;
            Array.Clear(Qx, r, w); Array.Clear(Qy, r, w); Array.Clear(Rx, r, w); Array.Clear(Ry, r, w); Array.Clear(Mx, r, w); Array.Clear(My, r, w);
        }
    }

    private long Flux(int t, int k, float dt)
    {
        int tx = t % TilesX, ty = t / TilesX, x0 = tx * T, y0 = ty * T, x1 = Math.Min(x0 + T, Nx), y1 = Math.Min(y0 + T, Ny);
        int lIn = _lv[t], lE = LevelE(t, x1 - 1), lS = LevelS(t, y1 - 1);
        bool dIn = Due(k, lIn), dE = lE >= 0 && Due(k, lE), dS = lS >= 0 && Due(k, lS);
        if (!dIn && !dE && !dS) return 0;
        if (dIn) _tileEvals[t]++;
        float g = P.g, n2 = P.manning_n * P.manning_n, hmin = P.profundidad_min_flujo_m, dx = Dx, ar = dx * dx, uToD = (float)(_unitM3 / _area);
        float dtIn = dt * (1 << lIn), dtE = dt * (1 << Math.Max(0, lE)), dtS = dt * (1 << Math.Max(0, lS));
        float tuIn = (float)(dx * dtIn / _unitM3), tuE = (float)(dx * dtE / _unitM3), tuS = (float)(dx * dtS / _unitM3);
        bool eastClosed = lE < 0, southClosed = lS < 0;
        long ev = 0;
        for (int y = y0; y < y1; y++)
        {
            bool southBorder = y + 1 == y1;
            if (!dIn && !(southBorder && dS) && !dE) continue;
            for (int x = x0; x < x1; x++)
            {
                int i = y * Nx + x; bool eastBorder = x + 1 == x1;
                int vi = V[i]; float zi = Z[i], di = vi * uToD;
                if (!eastBorder) { if (dIn) { IntWater.Face(ref Qx[i], ref Rx[i], ref Mx[i], zi, di, vi, Z[i + 1], V[i + 1] * uToD, V[i + 1], g, n2, hmin, dtIn, dx, dx, ar, ar, tuIn, 4, 4); ev++; } }
                else if (eastClosed) { Qx[i] = 0f; Rx[i] = 0f; Mx[i] = 0; }
                else if (dE) { IntWater.Face(ref Qx[i], ref Rx[i], ref Mx[i], zi, di, vi, Z[i + 1], V[i + 1] * uToD, V[i + 1], g, n2, hmin, dtE, dx, dx, ar, ar, tuE, 4, 4); ev++; }
                if (!southBorder) { if (dIn) { IntWater.Face(ref Qy[i], ref Ry[i], ref My[i], zi, di, vi, Z[i + Nx], V[i + Nx] * uToD, V[i + Nx], g, n2, hmin, dtIn, dx, dx, ar, ar, tuIn, 4, 4); ev++; } }
                else if (southClosed) { Qy[i] = 0f; Ry[i] = 0f; My[i] = 0; }
                else if (dS) { IntWater.Face(ref Qy[i], ref Ry[i], ref My[i], zi, di, vi, Z[i + Nx], V[i + Nx] * uToD, V[i + Nx], g, n2, hmin, dtS, dx, dx, ar, ar, tuS, 4, 4); ev++; }
            }
        }
        return ev;
    }

    private void Volume(int t, int k)
    {
        int tx = t % TilesX, ty = t / TilesX, x0 = tx * T, y0 = ty * T, x1 = Math.Min(x0 + T, Nx), y1 = Math.Min(y0 + T, Ny);
        int lIn = _lv[t], lE = LevelE(t, x1 - 1), lS = LevelS(t, y1 - 1);
        int lW = tx > 0 && _proc[t - 1] == 1 ? Math.Min(_lv[t], _lv[t - 1]) : -1;
        int lN = ty > 0 && _proc[t - TilesX] == 1 ? Math.Min(_lv[t], _lv[t - TilesX]) : -1;
        bool dIn = Due(k, lIn), dE = lE >= 0 && Due(k, lE), dS = lS >= 0 && Due(k, lS), dW = lW >= 0 && Due(k, lW), dN = lN >= 0 && Due(k, lN);
        if (!dIn && !dE && !dS && !dW && !dN) return;
        int mx = 0; long sink = 0;
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                int i = y * Nx + x;
                bool inW = x > x0 ? dIn : dW, inN = y > y0 ? dIn : dN, outE = x + 1 < x1 ? dIn : dE, outS = y + 1 < y1 ? dIn : dS;
                int v = V[i] + (inW && x > 0 ? Mx[i - 1] : 0) + (inN && y > 0 ? My[i - Nx] : 0) - (outE ? Mx[i] : 0) - (outS ? My[i] : 0);
                if (x == Nx - 1 && v > 0) { sink += v; v = 0; }
                V[i] = v; if (v > mx) mx = v;
            }
        _tileMaxU[t] = mx; _tileSink[t] += sink;
    }

    public long UnitsOut() { long s = 0; foreach (var v in _tileSink) s += v; return s; }
    public long UnitsStored() { long s = 0; foreach (var v in V) s += v; return s; }
    public long Imbalance() => UnitsIn + UnitsRain - UnitsOut() - UnitsStored();
    public double QAt(int k) => _ctlUnits[k] * _unitM3 / _lastWorldDt;
    public float DepthAt(int x, int y) => DepthOfUnits(V[(long)y * Nx + x]);
    public double TotalVolumeM3() => UnitsStored() * _unitM3;
    public ulong Hash() => Water2.Fnv(Water2.Fnv(Water2.Fnv(Water2.FnvSeed, V), Qx), Qy);
    public string Info()
    {
        long tot = 0; foreach (var h in _levelHist) tot += h;
        string hist = string.Join('/', _levelHist.Select(h => tot == 0 ? "0" : (100.0 * h / tot).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)));
        return $"substeps_last={SubstepsLastStep} face_evals_last={CellFaceEvalsLastStep:N0} cell_substeps_equiv_last={CellSubstepsEquivLastStep:N0} active_tiles={_pcount} levels%(0..{Lmax})={hist} imbalance_units={Imbalance()}";
    }
}
