// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿agua en todo el mapa, mismo resultado a cualquier velocidad, hasta 10x (GPU o multirresolución)? / Fecha: 2026-11-27
// Derived from prototypes/spike-agua-metodo-unico/sim/WaterInt.cs (catalogue: «Agua entera», 0.1 L units, exact balance, hash
// independent of threads; known cost 1.42x float32). Changes for this spike, so that the GPU kernels can be the same algorithm:
//  - the substep count of a world step is fixed at its start from the deepest water of the previous step (AguaP.Substeps), so the
//    GPU does not need a read-back per substep;
//  - the process list (active tiles + halo) is rebuilt every A substeps (water moves at most one cell per substep, so a halo tile of
//    T ≥ A cells is never crossed in between);
//  - 16-cell tiles by default (the GPU workgroup).
// This is the CPU twin of candidate G and the single-resolution 2 m baseline.
// S-7g (2026-12-04): copied from prototypes/spike-agua-render-paso-local/sim (S-4) with the S-7f remedy (α · factor_cfl_2d, θ, th_h).
using Base.Valle;

namespace Base;

public sealed class IntWater : IWater
{
    public string Name { get; }
    public int Threads { get; set; }
    public readonly int Nx, Ny, TilesX, TilesY, T, A;
    public readonly float Dx;
    public readonly float[] Z, Qx, Qy, Rx, Ry;
    public readonly int[] V, Mx, My;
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
    public int SubstepsLastStep;
    /// <summary>Round the substep count up to even (twin of the fused GPU kernel, which ping-pongs its buffers).</summary>
    public bool EvenSubsteps;
    public long CellSubstepsLastStep, SubstepsTotal;
    /// <summary>Per-substep inflow units of the last world step (the GPU receives the same list).</summary>
    public int[] LastInletUnits = Array.Empty<int>();

    public IntWater(string name, Grid t, AguaP p, int threads, int[] ctl)
    {
        Name = name; _t = t; P = p; Threads = threads; Nx = t.Nx; Ny = t.Ny; Dx = t.Cell; Z = t.Z; T = p.tamano_trozo; A = p.activacion_cada_subpasos;
        if (T < A) throw new ArgumentException("tile must be >= activation interval");
        _unitM3 = p.UnitM3; _area = (double)Dx * Dx;
        _activeU = (int)Math.Ceiling(p.profundidad_activa_m * _area / _unitM3);
        TilesX = (Nx + T - 1) / T; TilesY = (Ny + T - 1) / T;
        long n = (long)Nx * Ny;
        V = new int[n]; Mx = new int[n]; My = new int[n]; Qx = new float[n]; Qy = new float[n]; Rx = new float[n]; Ry = new float[n];
        int nt = TilesX * TilesY;
        _tileMaxU = new int[nt]; _proc = new byte[nt]; _wasProc = new byte[nt]; _forced = new byte[nt]; _tileSink = new long[nt]; _plist = new int[nt];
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
        _lastWorldDt = worldDt; Array.Clear(_ctlUnits);
        // spike-agua-render-paso-local: step k takes its substep count from the max after step k − SubstepLag (1 = previous step,
        // as in spike 3; the GPU with asynchronous read-back uses 3)
        if (_maxStart < 0) _maxStart = MaxUnits();
        int back = _maxHist.Count - SubstepLag;
        float alpha = (Alpha > 0f ? Alpha : P.alfa_cfl) * AlphaScale; // S-7g
        int n = P.Substeps(worldDt, Dx, DepthOfUnits(SubstepLag <= 1 ? MaxUnits() : back < 0 ? _maxStart : _maxHist[back]), alpha);
        if (EvenSubsteps) n += n & 1;
        float dt = worldDt / n;
        if (LastInletUnits.Length != n) LastInletUnits = new int[n];
        long cs = 0;
        for (int k = 0; k < n; k++)
        {
            if (k % A == 0) BuildProcessList();
            cs += Substep(dt);
            int u = InletUnits(q, dt); LastInletUnits[k] = u; AddInlet(u);
        }
        SubstepsLastStep = n; SubstepsTotal += n; CellSubstepsLastStep = cs;
        _maxHist.Add(MaxUnits());
    }

    public int SubstepLag = 1;
    // S-7g (2026-12-04): the S-7f remedy. Alpha > 0 overrides alfa_cfl (ADR-0001: 0.85); AlphaScale = factor_cfl_2d (0.8);
    // Theta < 1: de Almeida θ diffusion on every face, ThetaMinH: only on faces whose flow depth is >= this (variant th_h).
    public float Alpha, AlphaScale = 1f, Theta = 1f, ThetaMinH;
    private float[]? _qxOld, _qyOld;
    private readonly List<int> _maxHist = new();
    private int _maxStart = -1;

    /// <summary>Whole units entering in one substep, with a carry (deterministic, the same list goes to the GPU).</summary>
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

    private long Substep(float dt)
    {
        var opt = new ParallelOptions { MaxDegreeOfParallelism = Threads };
        if (Theta < 1f)
        {
            // S-7g: θ reads the old flows of the neighbour faces (the flux pass writes Qx/Qy in place)
            _qxOld ??= new float[Qx.Length]; _qyOld ??= new float[Qy.Length];
            Array.Copy(Qx, _qxOld, Qx.Length); Array.Copy(Qy, _qyOld, Qy.Length);
        }
        if (Threads == 1) { for (int k = 0; k < _pcount; k++) Flux(_plist[k], dt); for (int k = 0; k < _pcount; k++) Volume(_plist[k]); }
        else { Parallel.For(0, _pcount, opt, k => Flux(_plist[k], dt)); Parallel.For(0, _pcount, opt, k => Volume(_plist[k])); }
        for (int k = 0; k < _ctl.Length; k++) { long s = 0; int x = _ctl[k]; for (int y = 0; y < Ny; y++) s += Mx[(long)y * Nx + x]; _ctlUnits[k] += s; }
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
        }
    }

    private void Flux(int t, float dt)
    {
        int tx = t % TilesX, ty = t / TilesX, x0 = tx * T, y0 = ty * T, x1 = Math.Min(x0 + T, Nx), y1 = Math.Min(y0 + T, Ny);
        float g = P.g, n2 = P.manning_n * P.manning_n, hmin = P.profundidad_min_flujo_m, dx = Dx;
        float toUnits = (float)(dx * dt / _unitM3), uToD = (float)(_unitM3 / _area), ar = dx * dx;
        bool eastOk = tx + 1 >= TilesX || _proc[t + 1] == 1, southOk = ty + 1 >= TilesY || _proc[t + TilesX] == 1;
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                int i = y * Nx + x; int vi = V[i]; float zi = Z[i], di = vi * uToD;
                if (x + 1 < Nx && (x + 1 < x1 || eastOk))
                {
                    float avg = 0f;
                    if (_qxOld != null) { float own = _qxOld[i]; avg = 0.5f * ((x > 0 ? _qxOld[i - 1] : own) + (x + 2 < Nx ? _qxOld[i + 1] : own)); }
                    Face(ref Qx[i], ref Rx[i], ref Mx[i], zi, di, vi, Z[i + 1], V[i + 1] * uToD, V[i + 1], MathF.Max(zi, Z[i + 1]), g, n2, hmin, dt, dx, dx, ar, ar, toUnits, 4, 4, Theta, avg, ThetaMinH);
                }
                else { Qx[i] = 0f; Rx[i] = 0f; Mx[i] = 0; }
                if (y + 1 < Ny && (y + 1 < y1 || southOk))
                {
                    float avg = 0f;
                    if (_qyOld != null) { float own = _qyOld[i]; avg = 0.5f * ((y > 0 ? _qyOld[i - Nx] : own) + (y + 2 < Ny ? _qyOld[i + Nx] : own)); }
                    Face(ref Qy[i], ref Ry[i], ref My[i], zi, di, vi, Z[i + Nx], V[i + Nx] * uToD, V[i + Nx], MathF.Max(zi, Z[i + Nx]), g, n2, hmin, dt, dx, dx, ar, ar, toUnits, 4, 4, Theta, avg, ThetaMinH);
                }
                else { Qy[i] = 0f; Ry[i] = 0f; My[i] = 0; }
            }
    }

    /// <summary>
    /// Local-inertial face (de Almeida and Bates 2012) with integer transport: q (m²/s) is float state, the moved volume is a whole
    /// number of units with a per-face carry; the donor can lose at most 1/capDiv of its units per face (so it never goes negative).
    /// <paramref name="dist"/> is the centre distance, <paramref name="width"/> is folded into toUnits.
    /// </summary>
    public static void Face(ref float q, ref float rem, ref int mv, float zi, float di, int vi, float zj, float dj, int vj, float g, float n2, float hmin, float dt, float dist, float width, float areaI, float areaJ, float toUnits, int capDivI, int capDivJ)
        => Face(ref q, ref rem, ref mv, zi, di, vi, zj, dj, vj, MathF.Max(zi, zj), g, n2, hmin, dt, dist, width, areaI, areaJ, toUnits, capDivI, capDivJ);

    /// <summary>Same, with an explicit bed height at the face (used where a coarse cell meets a fine one).</summary>
    public static void Face(ref float q, ref float rem, ref int mv, float zi, float di, int vi, float zj, float dj, int vj, float zFace, float g, float n2, float hmin, float dt, float dist, float width, float areaI, float areaJ, float toUnits, int capDivI, int capDivJ, float theta = 1f, float qAvg = 0f, float thetaMinH = 0f)
    {
        float ei = zi + di, ej = zj + dj;
        float hf = MathF.Max(ei, ej) - zFace;
        if (hf <= hmin) { q = 0f; rem = 0f; mv = 0; return; }
        float slope = (ej - ei) / dist;
        // S-7g: θ numerator of S-7f (same expression order as CanalWater.Inertial); θ = 1 keeps the original expression
        float th = hf >= thetaMinH ? theta : 1f;
        float num = th < 1f ? th * q + (1f - th) * qAvg - g * hf * dt * slope : q - g * hf * dt * slope;
        float qn = num / (1f + g * dt * n2 * MathF.Abs(q) / (hf * hf * MathF.Cbrt(hf)));
        // float cap: the donor gives at most 1/capDiv of its volume through this face per substep
        float cap = qn > 0f ? di * areaI / (capDivI * width * dt) : dj * areaJ / (capDivJ * width * dt);
        if (qn > cap) qn = cap; else if (qn < -cap) qn = -cap;
        q = qn;
        float tot = rem + qn * toUnits;
        int m = (int)MathF.Truncate(tot);
        int capU = qn > 0f ? vi / capDivI : vj / capDivJ;
        if (m > capU) { m = capU; rem = 0f; } else if (m < -capU) { m = -capU; rem = 0f; } else rem = tot - m;
        mv = m;
    }

    private void Volume(int t)
    {
        int tx = t % TilesX, ty = t / TilesX, x0 = tx * T, y0 = ty * T, x1 = Math.Min(x0 + T, Nx), y1 = Math.Min(y0 + T, Ny);
        int mx = 0; long sink = 0;
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                int i = y * Nx + x;
                int v = V[i] + (x > 0 ? Mx[i - 1] : 0) + (y > 0 ? My[i - Nx] : 0) - Mx[i] - My[i];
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
    public string Info() => $"substeps_last={SubstepsLastStep} substeps_total={SubstepsTotal} cell_substeps_last={CellSubstepsLastStep:N0} active_tiles={_pcount} imbalance_units={Imbalance()}";
    public int ProcessCount => _pcount;
}
