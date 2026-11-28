// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿cuánto gana un CFL local por caras (subciclado de las caras de las celdas profundas) con balance entero exacto y determinista? ¿Y la fricción totalmente implícita con α mayor? / Fecha: 2026-11-28
// CPU twin of G with LOCAL CFL BY FACES (option C of the ficha). Derived from IntWater (same face, units, carry, activation, outlet,
// substep lag R and even substeps), changes:
//  - n_g = global substeps from the deepest water of step k − R (as G); the coarse step uses n_c = ceil(n_g / m), rounded up to even.
//  - threshold thrU = the deepest water (in units) whose CFL admits dt_c, with the same margins as the global count.
//  - coarse substep: a face is FINE if one of its two cells holds more than thrU units (integer compare, same on the GPU); fine faces
//    move nothing in the coarse substep and keep q and carry. Coarse faces move with dt_c as always.
//  - then m fine substeps of dt_c/m on the fine faces only: (a) each fine face computes its move from the current V (cap 1/4 donor),
//    (b) each cell touched by a fine face adds its fine moves. Exact in integers, never negative, order-free.
//  - tile max = max(values after the coarse substep, values after each fine substep of touched cells) (= the GPU's atomicMax).
// With m = 1 and semi-implicit friction it is IntWater with SubstepLag = R and EvenSubsteps (same hash: checked by `det`).
// Part 3: Friction = fully implicit (Tanaka and Yoshioka 2017): q + a|q|q = b, closed form, same cost; and its own alpha.
using Base.Valle;

namespace Base;

public sealed class CflWater : IWater
{
    public string Name { get; }
    public int Threads { get; set; }
    public readonly int Nx, Ny, TilesX, TilesY, T, A, M, Lag;
    public readonly float Dx, Alpha;
    public readonly bool FullyImplicit;
    public readonly float[] Z, Qx, Qy, Rx, Ry;
    public readonly int[] V, Mx, My;
    private readonly byte[] _fE, _fS;
    private readonly AguaP P;
    private readonly Grid _t;
    private readonly double _unitM3, _area;
    private readonly int _activeU;
    private readonly int[] _tileMaxU;
    private readonly byte[] _proc, _wasProc, _forced;
    private readonly long[] _tileSink;
    private readonly int[] _plist;
    private int _pcount;
    private readonly int[] _inlet;
    private readonly int[] _ctl;
    private readonly long[] _ctlUnits;
    private double _inCarry;
    private float _lastWorldDt = 1;
    public long UnitsIn, UnitsRain;
    public int SubstepsLastStep, CoarseLastStep, ThrULastStep;
    public long CellSubstepsLastStep, FineFaceEvalsLastStep, FineFacesMaxLastStep, CapHits, CapHitsLastStep;
    public long CellSubstepsTotal, FineFaceEvalsTotal;
    public double MaxVelocity;
    public long Negatives; public string FirstNegative = "";
    private readonly List<int> _maxHist = new();
    private int _maxStart = -1;
    // per tile lists of fine faces (cell*2 + 0 east / 1 south) and touched cells; concatenated order does not change the result
    private readonly List<int>[] _tileFine, _tileTouched;
    private int[] _fineFaces = Array.Empty<int>(), _touched = Array.Empty<int>();
    private int _nFine, _nTouched;
    private int _thrU = int.MaxValue;
    /// <summary>Velocity rule margin: a coarse face is fine if |q| > Kappa · cap (1 = only when the cap clips).</summary>
    public float Kappa = 1f;

    public CflWater(string name, Grid t, AguaP p, int threads, int[] ctl, int m, int lag, float? alpha = null, bool fullyImplicit = false)
    {
        Name = name; _t = t; P = p; Threads = threads; Nx = t.Nx; Ny = t.Ny; Dx = t.Cell; Z = t.Z; T = p.tamano_trozo; A = p.activacion_cada_subpasos;
        M = Math.Max(1, m); Lag = Math.Max(1, lag); Alpha = alpha ?? p.alfa_cfl; FullyImplicit = fullyImplicit;
        if (T < A) throw new ArgumentException("tile must be >= activation interval");
        _unitM3 = p.UnitM3; _area = (double)Dx * Dx;
        _activeU = (int)Math.Ceiling(p.profundidad_activa_m * _area / _unitM3);
        TilesX = (Nx + T - 1) / T; TilesY = (Ny + T - 1) / T;
        long n = (long)Nx * Ny;
        V = new int[n]; Mx = new int[n]; My = new int[n]; Qx = new float[n]; Qy = new float[n]; Rx = new float[n]; Ry = new float[n];
        _fE = new byte[n]; _fS = new byte[n];
        int nt = TilesX * TilesY;
        _tileMaxU = new int[nt]; _proc = new byte[nt]; _wasProc = new byte[nt]; _forced = new byte[nt]; _tileSink = new long[nt]; _plist = new int[nt];
        _tileFine = new List<int>[nt]; _tileTouched = new List<int>[nt];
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

    /// <summary>Global substeps (same formula as AguaP.Substeps, with this method's alpha).</summary>
    private int Substeps(float worldDt, float maxDepth)
    {
        float h = MathF.Max(maxDepth * (1f + P.margen_cfl_relativo) + P.margen_cfl_m, 0.02f);
        float dt = Math.Clamp(Alpha * Dx / MathF.Sqrt(P.g * h), P.dt_min_s, P.dt_max_s);
        return Math.Max(1, (int)MathF.Ceiling(worldDt / dt));
    }

    /// <summary>Deepest water (units) whose CFL step, with the same margins, is at least dtCoarse.</summary>
    public static int ThresholdUnits(AguaP p, float alpha, float dx, float dtCoarse, double unitM3)
    {
        double hEff = Math.Pow(alpha * dx / dtCoarse, 2) / p.g;
        double h = (hEff - p.margen_cfl_m) / (1 + p.margen_cfl_relativo);
        if (h <= 0) return 0;
        return (int)Math.Floor(h * dx * dx / unitM3);
    }

    public void Advance(float worldDt, float q)
    {
        _lastWorldDt = worldDt; Array.Clear(_ctlUnits);
        if (_maxStart < 0) _maxStart = MaxUnits();
        int back = _maxHist.Count - Lag;
        int ng = Substeps(worldDt, DepthOfUnits(Lag <= 1 ? MaxUnits() : back < 0 ? _maxStart : _maxHist[back]));
        ng += ng & 1;
        int nc = M == 1 ? ng : (ng + M - 1) / M; nc += nc & 1;
        float dt = worldDt / nc;
        _thrU = M == 1 || nc >= ng ? int.MaxValue : ThresholdUnits(P, Alpha, Dx, dt, _unitM3);
        int mEff = _thrU == int.MaxValue ? 1 : M;
        long cs = 0, fe = 0, fmax = 0; long capBefore = CapHits;
        for (int k = 0; k < nc; k++)
        {
            if (k % A == 0) BuildProcessList();
            cs += Coarse(dt);
            AddInlet(InletUnits(q, dt));
            if (mEff > 1 && _nTouched > 0)
            {
                fmax = Math.Max(fmax, _nFine);
                for (int f = 0; f < mEff; f++) fe += Fine(dt / mEff, f, mEff);
            }
        }
        SubstepsLastStep = ng; CoarseLastStep = nc; ThrULastStep = _thrU == int.MaxValue ? -1 : _thrU;
        CellSubstepsLastStep = cs; FineFaceEvalsLastStep = fe; FineFacesMaxLastStep = fmax; CapHitsLastStep = CapHits - capBefore;
        CellSubstepsTotal += cs; FineFaceEvalsTotal += fe;
        _maxHist.Add(MaxUnits());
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

    private long Coarse(float dt)
    {
        var opt = new ParallelOptions { MaxDegreeOfParallelism = Threads };
        if (Threads == 1) { for (int k = 0; k < _pcount; k++) Flux(_plist[k], dt); for (int k = 0; k < _pcount; k++) Volume(_plist[k]); }
        else { Parallel.For(0, _pcount, opt, k => Flux(_plist[k], dt)); Parallel.For(0, _pcount, opt, k => Volume(_plist[k])); }
        for (int k = 0; k < _ctl.Length; k++) { long s = 0; int x = _ctl[k]; for (int y = 0; y < Ny; y++) s += Mx[(long)y * Nx + x]; _ctlUnits[k] += s; }
        // gather the per-tile lists in tile order (the order does not change the result; it keeps the run reproducible to read)
        _nFine = 0; _nTouched = 0;
        for (int k = 0; k < _pcount; k++) { int t = _plist[k]; _nFine += _tileFine[t]?.Count ?? 0; _nTouched += _tileTouched[t]?.Count ?? 0; }
        if (_fineFaces.Length < _nFine) _fineFaces = new int[Math.Max(_nFine, _fineFaces.Length * 2)];
        if (_touched.Length < _nTouched) _touched = new int[Math.Max(_nTouched, _touched.Length * 2)];
        int a = 0, b = 0;
        for (int k = 0; k < _pcount; k++)
        {
            int t = _plist[k];
            if (_tileFine[t] is { Count: > 0 } lf) { lf.CopyTo(_fineFaces, a); a += lf.Count; }
            if (_tileTouched[t] is { Count: > 0 } lt) { lt.CopyTo(_touched, b); b += lt.Count; }
        }
        return (long)_pcount * T * T;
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
        int n = 0;
        for (int t = 0; t < nt; t++)
        {
            if (_proc[t] == 1) _plist[n++] = t;
            else if (_wasProc[t] == 1) ZeroFaces(t);
        }
        _pcount = n;
    }

    private void ZeroFaces(int t)
    {
        int tx = t % TilesX, ty = t / TilesX, x0 = tx * T, y0 = ty * T, x1 = Math.Min(x0 + T, Nx), y1 = Math.Min(y0 + T, Ny);
        for (int y = y0; y < y1; y++)
        {
            int r = y * Nx + x0, w = x1 - x0;
            Array.Clear(Qx, r, w); Array.Clear(Qy, r, w); Array.Clear(Rx, r, w); Array.Clear(Ry, r, w); Array.Clear(Mx, r, w); Array.Clear(My, r, w);
            Array.Clear(_fE, r, w); Array.Clear(_fS, r, w);
        }
    }

    private void Flux(int t, float dt)
    {
        int tx = t % TilesX, ty = t / TilesX, x0 = tx * T, y0 = ty * T, x1 = Math.Min(x0 + T, Nx), y1 = Math.Min(y0 + T, Ny);
        float uToD = (float)(_unitM3 / _area);
        float toUnits = (float)(Dx * dt / _unitM3);
        bool eastOk = tx + 1 >= TilesX || _proc[t + 1] == 1, southOk = ty + 1 >= TilesY || _proc[t + TilesX] == 1;
        var lf = _tileFine[t] ??= new List<int>(); lf.Clear();
        int thr = _thrU;
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                int i = y * Nx + x; int vi = V[i];
                if (x + 1 < Nx && (x + 1 < x1 || eastOk))
                {
                    int vj = V[i + 1];
                    if (vi > thr || vj > thr || !CoarseFace(ref Qx[i], ref Rx[i], ref Mx[i], Z[i], vi * uToD, vi, Z[i + 1], vj * uToD, vj, dt, toUnits)) { Mx[i] = 0; _fE[i] = 1; lf.Add(i * 2); }
                    else _fE[i] = 0;
                }
                else { Qx[i] = 0f; Rx[i] = 0f; Mx[i] = 0; _fE[i] = 0; }
                if (y + 1 < Ny && (y + 1 < y1 || southOk))
                {
                    int vj = V[i + Nx];
                    if (vi > thr || vj > thr || !CoarseFace(ref Qy[i], ref Ry[i], ref My[i], Z[i], vi * uToD, vi, Z[i + Nx], vj * uToD, vj, dt, toUnits)) { My[i] = 0; _fS[i] = 1; lf.Add(i * 2 + 1); }
                    else _fS[i] = 0;
                }
                else { Qy[i] = 0f; Ry[i] = 0f; My[i] = 0; _fS[i] = 0; }
            }
    }

    private bool FineW(int i, int x) => x > 0 && _proc[TileOf(i - 1)] == 1 && _fE[i - 1] == 1;
    private bool FineN(int i, int y) => y > 0 && _proc[TileOf(i - Nx)] == 1 && _fS[i - Nx] == 1;

    /// <summary>Interleaved local CFL (-i): a touched cell applies its coarse moves in m integer parts, one per fine substep, so water
    /// that enters through a coarse face cannot leave through a fine face in the same fine substep (no extra hop per coarse substep).</summary>
    public bool Interleave;

    private void Volume(int t)
    {
        int tx = t % TilesX, ty = t / TilesX, x0 = tx * T, y0 = ty * T, x1 = Math.Min(x0 + T, Nx), y1 = Math.Min(y0 + T, Ny);
        int mx = 0; long sink = 0;
        var lt = _tileTouched[t] ??= new List<int>(); lt.Clear();
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                int i = y * Nx + x;
                bool touched = _thrU != int.MaxValue && (_fE[i] == 1 || _fS[i] == 1 || FineW(i, x) || FineN(i, y));
                if (touched) lt.Add(i);
                if (touched && Interleave) { if (V[i] > mx) mx = V[i]; continue; }
                int v = V[i] + (x > 0 ? Mx[i - 1] : 0) + (y > 0 ? My[i - Nx] : 0) - Mx[i] - My[i];
                if (x == Nx - 1 && v > 0) { sink += v; v = 0; }
                V[i] = v; if (v > mx) mx = v;
            }
        _tileMaxU[t] = mx; _tileSink[t] += sink;
    }

    /// <summary>Part f (0..m−1) of an integer coarse move split in m: exact, sums to the move.</summary>
    private static int Part(int mc, int f, int m) => mc >= 0 ? mc * (f + 1) / m - mc * f / m : -((-mc) * (f + 1) / m - (-mc) * f / m);
    private static int Done(int mc, int f, int m) => mc >= 0 ? mc * f / m : -((-mc) * f / m); // parts 0..f−1

    private bool CoarseE(int i) => _fE[i] == 0; // Mx of a face that was not computed is 0
    private bool CoarseW(int i, int x) => x > 0 && !(_proc[TileOf(i - 1)] == 1 && _fE[i - 1] == 1);
    private bool CoarseN(int i, int y) => y > 0 && !(_proc[TileOf(i - Nx)] == 1 && _fS[i - Nx] == 1);

    /// <summary>Coarse outflow of cell i still to be applied at the start of fine substep f (interleaved mode).</summary>
    private int PendingOut(int i, int f, int m)
    {
        int x = i % Nx, y = i / Nx, s = 0;
        if (CoarseE(i) && Mx[i] > 0) s += Mx[i] - Done(Mx[i], f, m);
        if (_fS[i] == 0 && My[i] > 0) s += My[i] - Done(My[i], f, m);
        if (CoarseW(i, x) && Mx[i - 1] < 0) s += -Mx[i - 1] - (-Done(Mx[i - 1], f, m));
        if (CoarseN(i, y) && My[i - Nx] < 0) s += -My[i - Nx] - (-Done(My[i - Nx], f, m));
        return s;
    }

    private int CoarsePart(int i, int f, int m)
    {
        int x = i % Nx, y = i / Nx, s = 0;
        if (CoarseE(i)) s -= Part(Mx[i], f, m);
        if (_fS[i] == 0) s -= Part(My[i], f, m);
        if (CoarseW(i, x)) s += Part(Mx[i - 1], f, m);
        if (CoarseN(i, y)) s += Part(My[i - Nx], f, m);
        return s;
    }

    /// <summary>One fine substep on the fine faces: (a) moves from the current V, (b) gather on the touched cells.</summary>
    private long Fine(float dtf, int fIdx, int mTot)
    {
        float uToD = (float)(_unitM3 / _area), toUnits = (float)(Dx * dtf / _unitM3);
        var opt = new ParallelOptions { MaxDegreeOfParallelism = Threads };
        int nf = _nFine, nt = _nTouched;
        int chunks = Math.Max(1, Math.Min(Threads * 4, nf / 256 + 1));
        Parallel.For(0, chunks, opt, c =>
        {
            int a = (int)((long)nf * c / chunks), b = (int)((long)nf * (c + 1) / chunks);
            for (int k = a; k < b; k++)
            {
                int f = _fineFaces[k], i = f >> 1, j = (f & 1) == 0 ? i + 1 : i + Nx;
                // interleaved: the caps use the water not yet committed to coarse outflows (never negative, exact)
                int ci = Interleave ? V[i] - PendingOut(i, fIdx, mTot) : V[i], cj = Interleave ? V[j] - PendingOut(j, fIdx, mTot) : V[j];
                if ((f & 1) == 0) Face(ref Qx[i], ref Rx[i], ref Mx[i], Z[i], V[i] * uToD, ci, Z[j], V[j] * uToD, cj, dtf, toUnits);
                else Face(ref Qy[i], ref Ry[i], ref My[i], Z[i], V[i] * uToD, ci, Z[j], V[j] * uToD, cj, dtf, toUnits);
            }
        });
        var newV = new int[nt];
        int chunks2 = Math.Max(1, Math.Min(Threads * 4, nt / 256 + 1));
        Parallel.For(0, chunks2, opt, c =>
        {
            int a = (int)((long)nt * c / chunks2), b = (int)((long)nt * (c + 1) / chunks2);
            for (int k = a; k < b; k++)
            {
                int i = _touched[k], x = i % Nx, y = i / Nx;
                int v = V[i] + (FineW(i, x) ? Mx[i - 1] : 0) + (FineN(i, y) ? My[i - Nx] : 0) - (_fE[i] == 1 ? Mx[i] : 0) - (_fS[i] == 1 ? My[i] : 0);
                if (Interleave) v += CoarsePart(i, fIdx, mTot);
                newV[k] = v;
            }
        });
        for (int k = 0; k < nt; k++)
        {
            int i = _touched[k], v = newV[k];
            if (v < 0 && Negatives++ == 0)
            {
                int x = i % Nx, y = i / Nx;
                FirstNegative = $"cell=({x},{y}) f={fIdx}/{mTot} V={V[i]} new={v} pending={PendingOut(i, fIdx, mTot)} coarsePart={CoarsePart(i, fIdx, mTot)} fE={_fE[i]} fS={_fS[i]} fW={FineW(i, x)} fN={FineN(i, y)} Mx={Mx[i]} My={My[i]} MxW={(x > 0 ? Mx[i - 1] : 0)} MyN={(y > 0 ? My[i - Nx] : 0)}";
            }
            if (i % Nx == Nx - 1 && v > 0)
            {
                // outlet: in interleaved mode the coarse outflow still to come stays in the cell until its last part
                int keep = Interleave && fIdx + 1 < mTot ? Math.Min(v, PendingOut(i, fIdx + 1, mTot)) : 0;
                _tileSink[TileOf(i)] += v - keep; v = keep;
            }
            V[i] = v; int t = TileOf(i); if (v > _tileMaxU[t]) _tileMaxU[t] = v;
        }
        for (int c = 0; c < _ctl.Length; c++) { long s = 0; int x = _ctl[c]; for (int y = 0; y < Ny; y++) { int i = y * Nx + x; if (_proc[TileOf(i)] == 1 && _fE[i] == 1) s += Mx[i]; } _ctlUnits[c] += s; }
        return nf;
    }

    /// <summary>
    /// Coarse face with the velocity rule (added 2026-11-28 after the first fidelity run, before the timing runs): with the local CFL
    /// on, a face whose coarse move would hit the 1/4-donor cap (float or integer) is not applied and goes to the fine substeps.
    /// The cap acts as a velocity CFL (u·dt ≤ Δx/4): the thin fast sheet flow on the valley sides hits it with dt_c. Returns false then.
    /// </summary>
    private bool CoarseFace(ref float q, ref float rem, ref int mv, float zi, float di, int vi, float zj, float dj, int vj, float dt, float toUnits)
    {
        if (_thrU == int.MaxValue || Kappa <= 0f) { Face(ref q, ref rem, ref mv, zi, di, vi, zj, dj, vj, dt, toUnits); return true; } // Kappa 0 = no velocity rule (diagnosis)
        float q0 = q, r0 = rem;
        if (!Face(ref q, ref rem, ref mv, zi, di, vi, zj, dj, vj, dt, toUnits, count: false)) return true;
        q = q0; rem = r0; mv = 0; return false;
    }

    /// <summary>Local-inertial face; returns true if the float 1/4-donor cap clipped the flux (CapHits counts float or integer clips).</summary>
    private bool Face(ref float q, ref float rem, ref int mv, float zi, float di, int vi, float zj, float dj, int vj, float dt, float toUnits, bool count = true)
    {
        float g = P.g, n2 = P.manning_n * P.manning_n, dx = Dx, ar = dx * dx;
        float ei = zi + di, ej = zj + dj;
        float hf = MathF.Max(ei, ej) - MathF.Max(zi, zj);
        if (hf <= P.profundidad_min_flujo_m) { q = 0f; rem = 0f; mv = 0; return false; }
        float slope = (ej - ei) / dx;
        float qn;
        if (!FullyImplicit) qn = (q - g * hf * dt * slope) / (1f + g * dt * n2 * MathF.Abs(q) / (hf * hf * MathF.Cbrt(hf)));
        else
        {
            // q + a|q|q = b  (Tanaka and Yoshioka 2017, fully implicit friction): closed form, no iteration
            float b = q - g * hf * dt * slope, a = g * dt * n2 / (hf * hf * MathF.Cbrt(hf));
            float ab = a * MathF.Abs(b);
            qn = ab < 1e-6f ? b : MathF.Sign(b) * (MathF.Sqrt(1f + 4f * ab) - 1f) / (2f * a);
        }
        // the cap uses the units the donor can give (vi, vj): = di, dj except in the interleaved fine substeps
        float uToD = (float)(_unitM3 / _area);
        float cap = qn > 0f ? vi * uToD * ar / (4 * dx * dt) : vj * uToD * ar / (4 * dx * dt);
        bool capped = false, floatCapped = !count && MathF.Abs(qn) > Kappa * cap; // classification margin (coarse evaluation only)
        if (qn > cap) { qn = cap; capped = floatCapped = true; } else if (qn < -cap) { qn = -cap; capped = floatCapped = true; }
        q = qn;
        float vel = MathF.Abs(qn) / hf; if (count && vel > MaxVelocity) MaxVelocity = vel; // racy max: diagnostic only, not state
        float tot = rem + qn * toUnits;
        int m = (int)MathF.Truncate(tot);
        int capU = qn > 0f ? vi / 4 : vj / 4;
        if (m > capU) { m = capU; rem = 0f; capped = true; } else if (m < -capU) { m = -capU; rem = 0f; capped = true; } else rem = tot - m;
        mv = m;
        if (capped && count) Interlocked.Increment(ref CapHits);
        // the classification uses the float cap only: the integer cap also clips nearly dry donors (< 4 units), a discretization
        // artefact that the global run has as well
        return floatCapped;
    }

    public long UnitsOut() { long s = 0; foreach (var v in _tileSink) s += v; return s; }
    public long UnitsStored() { long s = 0; foreach (var v in V) s += v; return s; }
    public long Imbalance() => UnitsIn + UnitsRain - UnitsOut() - UnitsStored();
    public double QAt(int k) => _ctlUnits[k] * _unitM3 / _lastWorldDt;
    public float DepthAt(int x, int y) => DepthOfUnits(V[(long)y * Nx + x]);
    public double TotalVolumeM3() => UnitsStored() * _unitM3;
    public ulong Hash() => Water2.Fnv(Water2.Fnv(Water2.Fnv(Water2.FnvSeed, V), Qx), Qy);
    public string Info() => $"substeps_global={SubstepsLastStep} coarse={CoarseLastStep} m={M} thr_m={(ThrULastStep < 0 ? "-" : DepthOfUnits(ThrULastStep).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture))} cell_substeps_last={CellSubstepsLastStep:N0} fine_face_evals_last={FineFaceEvalsLastStep:N0} fine_faces_max={FineFacesMaxLastStep:N0} cap_hits_last={CapHitsLastStep:N0} negatives={Negatives} [{FirstNegative}] max_vel={MaxVelocity:0.00} active_tiles={_pcount} imbalance_units={Imbalance()}";
}
