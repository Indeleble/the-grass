// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿subrejilla (8/4 m sobre relieve de 2 m) y embalses de nivel horizontal automáticos? / Fecha: 2026-11-27
// Derived from prototypes/spike-agua-render-paso-local/sim/IntWater.cs (catalogue: «Agua entera con subpasos fijos», S3/S4 twin of G).
// What changes (candidate A, subgrid after Casulli 2009 / Volp et al. 2013 / 3Di):
//  - state (integer volume V, water level η, face discharge) lives on a coarse cell of F×F fine 2 m cells;
//  - volume↔level comes from the F² fine beds of the coarse cell, sorted, with prefix sums (exact piecewise-linear table, no binning);
//  - each coarse face keeps F strips of 2 m (one per fine row/column crossing it); strip bed = max of the two fine beds at the face; each
//    strip has its own local-inertial discharge, driven by the coarse slope (η_R − η_L)/Dx: the conveyance of the face follows the 2 m
//    relief, not the coarse mean (the defect of the aggregated 8 m of spike 3);
//  - wet extent is published on the 2 m raster: fine cell wet if η > z_fine (flat η inside the coarse cell).
// With F = 1 it is the same algorithm as IntWater, float for float (same face, same cap, same units): the check `sg2 == int` hashes.
// Candidate B (level-pool nodes, LagosP): at the start of each world step, connected sets of quiet, flat, deep cells become one node with
// one level; its internal faces are not computed and its cells leave the CFL count; the node's volume changes only through its boundary
// faces; at the end of the step the node's volume is spread back to its cells by level (exact integers). Between steps the state is per cell.
// spike-agua-refinado-local (2026-11-28, spike 8): LOCAL REFINEMENT (EnableRefinement). A coarse cell whose 2 m relief holds an interior
// barrier (a wall, parapet or row that splits it) keeps its water on its F² fine cells (G's face), coupled to coarse neighbours through
// integer interface strips; two-level time stepping (r fine substeps per coarse substep). Off by default: without refined cells the code
// path is the plain subgrid (same hash as sg8).
using Base.Valle;

namespace Base;

public sealed class SubWater : IWater
{
    public string Name { get; }
    public int Threads { get; set; }
    public readonly int F, M, Nx, Ny, NxF, NyF, TilesX, TilesY, T, A;
    public readonly float Dx, DxF;
    private readonly float[] _zf;            // fine bed (own copy: edits)
    private readonly float[] _zs;            // per coarse cell: its M fine beds, sorted ascending
    private readonly double[] _ps;           // prefix sums of _zs
    private readonly float[] _zmin;
    public readonly float[] Eta;
    public readonly int[] V, Mx, My;
    public readonly float[] Rx, Ry;          // per coarse face: carry of the integer transport
    public readonly float[] Qx, Qy, Bx, By;  // per strip (N·F): discharge per unit width, strip bed
    private readonly AguaP P;
    private readonly LagosP? L;
    private readonly double _unitM3;
    private readonly float _uToD, _aF;
    private readonly int _activeU;
    private readonly int[] _tileMaxU;
    private readonly float[] _tileMaxH;
    private readonly byte[] _proc, _wasProc, _forced, _nodeTile;
    private readonly long[] _tileSink;
    private readonly int[] _plist;
    private int _pcount;
    private readonly int[] _inlet;
    private readonly byte[] _noNode;
    private readonly int[] _ctl;
    private readonly long[] _ctlUnits;
    private double _inCarry;
    private float _lastWorldDt = 1;
    public long UnitsIn, UnitsRain;

    // ---- per-step statistics (cost is counted, not timed)
    public int SubstepsLastStep;
    public long CellSubstepsLastStep, OpenCellSubstepsLastStep;
    public float HmaxLastStep;
    public long SubstepsTotal;
    public readonly Stats St = new();
    public sealed class Stats
    {
        public int Nodes, NodeCells, Formed, Broken, Transitions; public long NodeOpsLastStep; public float HmaxIfAllCells;
        public float DiagHmax, DiagHmaxMoving, DiagUAtHmax; public long Edits; public string DiagPct = "";
    }

    public SubWater(string name, Grid fine, AguaP p, int factor, int threads, int[] ctlColumnsCoarse, LagosP? lagos = null)
    {
        Name = name; P = p; F = factor; M = F * F; L = lagos; Threads = threads;
        NxF = fine.Nx; NyF = fine.Ny; DxF = fine.Cell; Dx = fine.Cell * F;
        if (NxF % F != 0 || NyF % F != 0) throw new ArgumentException("fine grid must be a multiple of the factor");
        Nx = NxF / F; Ny = NyF / F;
        T = p.tamano_trozo; A = p.activacion_cada_subpasos;
        if (T < A) throw new ArgumentException("tile must be >= activation interval");
        _unitM3 = p.UnitM3; _aF = DxF * DxF; _uToD = (float)(_unitM3 / ((double)DxF * DxF));
        // activation: mean depth over the coarse cell above profundidad_activa_m (with F = 1, IntWater's rule)
        _activeU = (int)Math.Ceiling(p.profundidad_activa_m * (double)Dx * Dx / _unitM3);
        _zf = (float[])fine.Z.Clone(); _gridP = fine.P; _channel = fine.Channel;
        long n = (long)Nx * Ny;
        _zs = new float[n * M]; _ps = new double[n * M]; _zmin = new float[n];
        Eta = new float[n]; V = new int[n]; Mx = new int[n]; My = new int[n]; Rx = new float[n]; Ry = new float[n];
        Qx = new float[n * F]; Qy = new float[n * F]; Bx = new float[n * F]; By = new float[n * F];
        Parallel.For(0, Ny, new ParallelOptions { MaxDegreeOfParallelism = threads }, y => { for (int x = 0; x < Nx; x++) { BuildCellTable(y * Nx + x); BuildFaces(y * Nx + x); } });
        for (int i = 0; i < n; i++) Eta[i] = EtaOfUnits(i, 0);
        TilesX = (Nx + T - 1) / T; TilesY = (Ny + T - 1) / T;
        int nt = TilesX * TilesY;
        _tileMaxU = new int[nt]; _tileMaxH = new float[nt]; _proc = new byte[nt]; _wasProc = new byte[nt]; _forced = new byte[nt]; _nodeTile = new byte[nt];
        _tileSink = new long[nt]; _plist = new int[nt];
        var inl = new SortedSet<int>();
        for (int y = 0; y < NyF; y++) if (fine.IsChannel(0, y)) inl.Add((y / F) * Nx);
        _inlet = inl.ToArray();
        foreach (int c in _inlet) _forced[TileOf(c)] = 1;
        _noNode = new byte[n];
        foreach (int c in _inlet) _noNode[c] = 1;
        for (int y = 0; y < Ny; y++) { _noNode[y * Nx + Nx - 1] = 1; _noNode[y * Nx] = 1; }
        _ctl = ctlColumnsCoarse; _ctlUnits = new long[_ctl.Length];
        if (L != null) { _nodeOf = new int[n]; Array.Fill(_nodeOf, -1); _cool = new byte[n]; _vnot = new int[n]; _vis = new byte[n]; }
        else { _nodeOf = Array.Empty<int>(); _cool = Array.Empty<byte>(); _vnot = Array.Empty<int>(); _vis = Array.Empty<byte>(); }
    }

    private int TileOf(long i) => (int)((i / Nx / T) * TilesX + (i % Nx) / T);
    private int FineIdx(int c, int k) { int cx = c % Nx, cy = c / Nx; return (cy * F + k / F) * NxF + cx * F + k % F; }

    // ------------------------------------------------------------------ tables (built at start, rebuilt by edits)
    private void BuildCellTable(int c)
    {
        int o = c * M;
        for (int k = 0; k < M; k++) _zs[o + k] = _zf[FineIdx(c, k)];
        Array.Sort(_zs, o, M);
        double s = 0; for (int k = 0; k < M; k++) { s += _zs[o + k]; _ps[o + k] = s; }
        _zmin[c] = _zs[o];
    }

    /// <summary>East and south faces of coarse cell c: strip s crosses the face along fine row (east) or column (south) s.</summary>
    private void BuildFaces(int c)
    {
        int cx = c % Nx, cy = c / Nx;
        for (int s = 0; s < F; s++)
        {
            int fy = cy * F + s, fxL = cx * F + F - 1;
            Bx[c * F + s] = cx + 1 < Nx ? MathF.Max(_zf[fy * NxF + fxL], _zf[fy * NxF + fxL + 1]) : float.MaxValue;
            int fx = cx * F + s, fyT = cy * F + F - 1;
            By[c * F + s] = cy + 1 < Ny ? MathF.Max(_zf[fyT * NxF + fx], _zf[(fyT + 1) * NxF + fx]) : float.MaxValue;
            if (_wx.Length > 0) { Bx[c * F + s] = MathF.Max(Bx[c * F + s], _wx[c * F + s]); By[c * F + s] = MathF.Max(By[c * F + s], _wy[c * F + s]); }
        }
    }

    /// <summary>Level of a sorted bed table holding vm (sum of fine depths, m): smallest k with vm ≤ k·z_k − Σ_{&lt;k} z, η = (vm + Σ)/k.</summary>
    public static float EtaOf(float[] zs, double[] ps, long off, int m, double vm)
    {
        if (vm <= 0) return zs[off];
        int lo = 1, hi = m;
        while (lo < hi) { int mid = (lo + hi) >> 1; if (vm <= mid * (double)zs[off + mid] - ps[off + mid - 1]) hi = mid; else lo = mid + 1; }
        return (float)((vm + ps[off + lo - 1]) / lo);
    }

    /// <summary>Sum of fine depths (m) of a sorted bed table at level eta.</summary>
    public static double DepthSumAt(float[] zs, double[] ps, long off, int m, float eta)
    {
        int lo = 0, hi = m; // count of z < eta
        while (lo < hi) { int mid = (lo + hi) >> 1; if (zs[off + mid] < eta) lo = mid + 1; else hi = mid; }
        return lo == 0 ? 0 : lo * (double)eta - ps[off + lo - 1];
    }

    private float EtaOfUnits(int c, int u) => F == 1 ? _zf[c] + u * _uToD : EtaOf(_zs, _ps, (long)c * M, M, u * (double)_uToD);
    private int UnitsAtLevel(int c, float eta) => F == 1 ? Math.Max(0, (int)((eta - _zf[c]) / _uToD)) : (int)(DepthSumAt(_zs, _ps, (long)c * M, M, eta) / _uToD);
    private float DepthOf(int c) => V[c] <= 0 ? 0f : Eta[c] - _zmin[c];

    // ------------------------------------------------------------------ IWater
    public void InitChannel(float q)
    {
        // same initial state as IntWater on the fine grid: channel fine cells at normal depth; the coarse cell holds their sum
        float h = Water2.NormalDepth(_gridP, P, q);
        int u = (int)Math.Round(h * (double)_aF / _unitM3);
        for (int fy = 0; fy < NyF; fy++) for (int fx = 0; fx < NxF; fx++)
                if (_channel[fy * NxF + fx] == 1)
                {
                    int c = (fy / F) * Nx + fx / F;
                    if (_rfOn && _ref[c] == 1) _vf[fy * NxF + fx] += u; else V[c] += u;
                    UnitsRain += u;
                }
        RefreshAll();
    }

    private readonly ValleParams _gridP; private readonly byte[] _channel;

    public void Rain(Func<int, int, float> f)
    {
        var rows = new long[Ny];
        Parallel.For(0, Ny, new ParallelOptions { MaxDegreeOfParallelism = Threads }, cy =>
        {
            long sum = 0;
            for (int cx = 0; cx < Nx; cx++)
            {
                int c = cy * Nx + cx, add = 0;
                bool refined = _rfOn && _ref[c] == 1;
                for (int k = 0; k < M; k++)
                {
                    float d = f(cx * F + k % F, cy * F + k / F); if (d <= 0) continue;
                    int u = (int)Math.Round(d * (double)_aF / _unitM3);
                    if (refined) { _vf[FineIdx(c, k)] += u; sum += u; } else add += u;
                }
                if (add != 0) { V[c] += add; sum += add; }
            }
            rows[cy] = sum;
        });
        foreach (var s in rows) UnitsRain += s;
        RefreshAll();
    }

    private void RefreshAll()
    {
        Parallel.For(0, TilesY * TilesX, new ParallelOptions { MaxDegreeOfParallelism = Threads }, t => RefreshTile(t, true));
        if (_rfOn) RefreshFineAll();
    }

    private void RefreshTile(int t, bool eta)
    {
        int tx = t % TilesX, ty = t / TilesX, x0 = tx * T, y0 = ty * T, x1 = Math.Min(x0 + T, Nx), y1 = Math.Min(y0 + T, Ny);
        int mu = 0; float mh = 0;
        for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++)
            {
                int i = y * Nx + x;
                if (L != null && _nodeOf[i] >= 0) continue;
                if (eta) Eta[i] = EtaOfUnits(i, V[i]);
                if (V[i] > mu) mu = V[i];
                float d = DepthOf(i); if (d > mh) mh = d;
            }
        _tileMaxU[t] = mu; _tileMaxH[t] = mh;
    }

    public int MaxUnits() { int m = 0; foreach (var u in _tileMaxU) if (u > m) m = u; return m; }
    private float MaxDepth() { float m = 0; foreach (var h in _tileMaxH) if (h > m) m = h; return m; }
    /// <summary>CFL depth: with F = 1 exactly IntWater's (units of the fullest cell); otherwise the deepest point under η of any coarse cell.</summary>
    private float CflDepth() => F == 1 ? (float)(MaxUnits() * _unitM3 / _aF) : MaxDepth();

    public void Advance(float worldDt, float q)
    {
        _lastWorldDt = worldDt; Array.Clear(_ctlUnits);
        St.Formed = St.Broken = St.Transitions = 0; St.NodeOpsLastStep = 0;
        St.HmaxIfAllCells = CflDepth();
        if (Diag) Diagnose();
        if (L != null) Detect();
        float h = CflDepth();
        if (L != null) h = MathF.Max(h, _nodeFaceH);
        int n = P.Substeps(worldDt, Dx, h);
        // local refinement: the refined cells (and the coarse cells on the interface) need the 2 m CFL; they take r fine substeps per
        // coarse substep (two-level time stepping), or the whole map takes the finest count (variant GlobalSubsteps)
        _r = 1; RfNc = n; RfNf = 0; RfHf = 0;
        if (_rfOn && _refList.Length > 0)
        {
            RfHf = FineCflDepth();
            RfNf = P.Substeps(worldDt, DxF, RfHf);
            if (Rf!.Global) n = Math.Max(n, RfNf); else _r = Math.Max(1, (RfNf + n - 1) / n);
        }
        int every = _r <= F ? A : Math.Max(1, A * F / _r);
        float dt = worldDt / n;
        long cs = 0, open = 0; _fineCs = 0; _stripCs = 0;
        for (int k = 0; k < n; k++)
        {
            if (k % every == 0) BuildProcessList();
            cs += (long)_pcount * T * T; open += _openCells;
            Substep(dt);
            AddInlet(InletUnits(q, dt));
        }
        if (L != null) EndNodes(worldDt);
        SubstepsLastStep = n; SubstepsTotal += n; CellSubstepsLastStep = cs; OpenCellSubstepsLastStep = open; HmaxLastStep = h;
        FineCellSubstepsLastStep = _fineCs; StripSubstepsLastStep = _stripCs; RfR = _r;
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
        for (int k = 0; k < _inlet.Length; k++)
        {
            int c = _inlet[k]; V[c] += each + (k < extra ? 1 : 0); Eta[c] = EtaOfUnits(c, V[c]);
            int t = TileOf(c); if (V[c] > _tileMaxU[t]) _tileMaxU[t] = V[c]; float d = DepthOf(c); if (d > _tileMaxH[t]) _tileMaxH[t] = d;
        }
    }

    private void Substep(float dt)
    {
        var opt = new ParallelOptions { MaxDegreeOfParallelism = Threads };
        if (Threads == 1) { for (int k = 0; k < _pcount; k++) Flux(_plist[k], dt); for (int k = 0; k < _pcount; k++) Volume(_plist[k]); }
        else { Parallel.For(0, _pcount, opt, k => Flux(_plist[k], dt)); Parallel.For(0, _pcount, opt, k => Volume(_plist[k])); }
        if (_rfOn && _fwCount > 0) for (int j = 0; j < _r; j++) FineSubstep(dt / _r);
        if (L != null) NodeSubstep();
        for (int k = 0; k < _ctl.Length; k++) { long s = 0; int x = _ctl[k]; for (int y = 0; y < Ny; y++) s += Mx[(long)y * Nx + x]; _ctlUnits[k] += s; }
    }

    private long _openCells;
    private void BuildProcessList()
    {
        int nt = TilesX * TilesY; Array.Copy(_proc, _wasProc, nt); Array.Clear(_proc, 0, nt);
        for (int ty = 0; ty < TilesY; ty++) for (int tx = 0; tx < TilesX; tx++)
            {
                int t = ty * TilesX + tx;
                if (_tileMaxU[t] > _activeU || _forced[t] == 1 || _nodeTile[t] == 1 || (_rfOn && _tileMaxUf[t] > _activeUf))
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
        // cells a GPU kernel would really work on: processed cells minus node-interior cells (early exit)
        long open = (long)n * T * T;
        if (L != null && _nodes.Count > 0) open -= CountInteriorInProcessed();
        if (_rfOn) { BuildFineWork(); open -= _fwCount; }
        _openCells = open;
    }

    private long CountInteriorInProcessed()
    {
        long s = 0;
        foreach (var nd in _nodes) foreach (int c in nd.Interior) if (_proc[TileOf(c)] == 1) s++;
        return s;
    }

    private void ZeroFaces(int t)
    {
        int tx = t % TilesX, ty = t / TilesX, x0 = tx * T, y0 = ty * T, x1 = Math.Min(x0 + T, Nx), y1 = Math.Min(y0 + T, Ny);
        for (int y = y0; y < y1; y++)
        {
            int r = y * Nx + x0, w = x1 - x0;
            Array.Clear(Rx, r, w); Array.Clear(Ry, r, w); Array.Clear(Mx, r, w); Array.Clear(My, r, w);
            Array.Clear(Qx, r * F, w * F); Array.Clear(Qy, r * F, w * F);
            if (_rfOn) for (int x = x0; x < x1; x++) if (_ref[y * Nx + x] == 1) ZeroFineOwned(y * Nx + x);
        }
    }

    private void Flux(int t, float dt)
    {
        int tx = t % TilesX, ty = t / TilesX, x0 = tx * T, y0 = ty * T, x1 = Math.Min(x0 + T, Nx), y1 = Math.Min(y0 + T, Ny);
        bool eastOk = tx + 1 >= TilesX || _proc[t + 1] == 1, southOk = ty + 1 >= TilesY || _proc[t + TilesX] == 1;
        float toUnits = (float)(DxF * dt / _unitM3); // as IntWater (float product, double division)
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                int i = y * Nx + x;
                if (x + 1 < Nx && (x + 1 < x1 || eastOk))
                {
                    if (_rfOn && (_ref[i] | _ref[i + 1]) != 0) { ZeroStrips(Qx, i); Rx[i] = 0f; Mx[i] = 0; _budX[i] = _ref[i] == 0 ? V[i] / 4 : _ref[i + 1] == 0 ? V[i + 1] / 4 : 0; }
                    else Face(i, i + 1, Bx, Qx, ref Rx[i], ref Mx[i], dt, toUnits);
                }
                else { ZeroStrips(Qx, i); Rx[i] = 0f; Mx[i] = 0; }
                if (y + 1 < Ny && (y + 1 < y1 || southOk))
                {
                    if (_rfOn && (_ref[i] | _ref[i + Nx]) != 0) { ZeroStrips(Qy, i); Ry[i] = 0f; My[i] = 0; _budY[i] = _ref[i] == 0 ? V[i] / 4 : _ref[i + Nx] == 0 ? V[i + Nx] / 4 : 0; }
                    else Face(i, i + Nx, By, Qy, ref Ry[i], ref My[i], dt, toUnits);
                }
                else { ZeroStrips(Qy, i); Ry[i] = 0f; My[i] = 0; }
            }
    }

    private void ZeroStrips(float[] q, int i) { for (int s = 0; s < F; s++) q[i * F + s] = 0f; }

    private int Avail(int c) => L != null && _nodeOf[c] >= 0 ? _vnot[c] : V[c];

    /// <summary>
    /// Subgrid face: F strips of width DxF, each a local-inertial face (de Almeida and Bates 2012) with its own bed and discharge, all
    /// driven by the coarse slope. Integer transport as IntWater: the summed discharge moves whole units with a carry; the donor gives at
    /// most 1/4 of its units per face and substep (float cap scales all strips alike).
    /// </summary>
    private void Face(int i, int j, float[] b, float[] q, ref float rem, ref int mv, float dt, float toUnits)
    {
        if (L != null) { int ni = _nodeOf[i]; if (ni >= 0 && ni == _nodeOf[j]) { ZeroStrips(q, i); rem = 0f; mv = 0; return; } }
        float g = P.g, n2 = P.manning_n * P.manning_n, hmin = P.profundidad_min_flujo_m;
        float ei = Eta[i], ej = Eta[j], top = MathF.Max(ei, ej);
        // with F = 1 the dry test is IntWater's (hf against max(z_i, z_j), not the coarse level)
        if (V[i] <= 0 && V[j] <= 0 && Avail(i) <= 0 && Avail(j) <= 0) { ZeroStrips(q, i); rem = 0f; mv = 0; return; }
        float slope = (ej - ei) / Dx;
        float sum = 0f; bool wet = false;
        int o = i * F;
        bool east = j == i + 1;
        for (int s = 0; s < F; s++)
        {
            float hf = top - b[o + s];
            if (hf <= hmin) { q[o + s] = 0f; continue; }
            if (FrictionDepth) { hf = MathF.Min(hf, PathDepth(i, j, s, east)); if (hf <= hmin) { q[o + s] = 0f; continue; } }
            float qs = q[o + s];
            float qn = (qs - g * hf * dt * slope) / (1f + g * dt * n2 * MathF.Abs(qs) / (hf * hf * MathF.Cbrt(hf)));
            q[o + s] = qn; sum += qn; wet = true;
        }
        if (!wet) { rem = 0f; mv = 0; return; }
        int vd = sum > 0f ? Avail(i) : Avail(j);
        // float cap (per unit width of one strip, as IntWater): the donor gives at most 1/4 of its volume through this face per substep
        float cap = (vd * _uToD) * _aF / (4f * DxF * dt);
        if (F == 1) { if (sum > cap) { sum = cap; q[o] = cap; } else if (sum < -cap) { sum = -cap; q[o] = -cap; } }
        else if (MathF.Abs(sum) > cap) { float k = cap / MathF.Abs(sum); for (int s = 0; s < F; s++) q[o + s] *= k; sum = sum > 0f ? cap : -cap; }
        float tot = rem + sum * toUnits;
        int m = (int)MathF.Truncate(tot);
        int capU = vd / 4;
        if (m > capU) { m = capU; rem = 0f; } else if (m < -capU) { m = -capU; rem = 0f; } else rem = tot - m;
        mv = m;
    }

    /// <summary>
    /// Variant added after the first storm measurement (in the spirit of Volp et al. 2013's friction depth): the strip's depth is the mean
    /// depth of the 2 m cells the flow crosses between the two coarse centres (the half of each coarse cell along the strip's row or
    /// column), each with its own side's level. A sheet pooled at the low edge of a sloping coarse cell then flows with the sheet's depth.
    /// </summary>
    public bool FrictionDepth;
    private float PathDepth(int i, int j, int s, bool east)
    {
        int h = F / 2; float sum = 0f;
        int ci = i % Nx, ri = i / Nx, cj = j % Nx, rj = j / Nx;
        for (int k = 0; k < h; k++)
        {
            int fi = east ? (ri * F + s) * NxF + ci * F + F - 1 - k : (ri * F + F - 1 - k) * NxF + ci * F + s;
            int fj = east ? (rj * F + s) * NxF + cj * F + k : (rj * F + k) * NxF + cj * F + s;
            sum += MathF.Max(0f, Eta[i] - _zf[fi]) + MathF.Max(0f, Eta[j] - _zf[fj]);
        }
        return sum / F;
    }

    private void Volume(int t)
    {
        int tx = t % TilesX, ty = t / TilesX, x0 = tx * T, y0 = ty * T, x1 = Math.Min(x0 + T, Nx), y1 = Math.Min(y0 + T, Ny);
        int mx = 0; float mh = 0; long sink = 0;
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                int i = y * Nx + x;
                int v = V[i] + (x > 0 ? Mx[i - 1] : 0) + (y > 0 ? My[i - Nx] : 0) - Mx[i] - My[i];
                if (x == Nx - 1 && v > 0) { sink += v; v = 0; }
                V[i] = v;
                if (L != null && _nodeOf[i] >= 0) continue; // node cells: level set by the node
                Eta[i] = EtaOfUnits(i, v);
                if (v > mx) mx = v;
                float d = v <= 0 ? 0f : Eta[i] - _zmin[i]; if (d > mh) mh = d;
            }
        _tileMaxU[t] = mx; _tileMaxH[t] = mh; _tileSink[t] += sink;
    }

    // ------------------------------------------------------------------ candidate B: level-pool nodes
    private readonly int[] _nodeOf; private readonly byte[] _cool; private readonly int[] _vnot; private readonly byte[] _vis;
    private sealed class Node
    {
        public int[] Cells = Array.Empty<int>(), Tracked = Array.Empty<int>(), Interior = Array.Empty<int>();
        public float[] Zs = Array.Empty<float>(); public double[] Ps = Array.Empty<double>();
        public long Vol, SumTracked, AbsMoved; public float Eta;
    }
    private readonly List<Node> _nodes = new();
    private float _nodeFaceH;
    private int[] _prevNodeOf = Array.Empty<int>();

    /// <summary>Discharge (m³/s, sign east/south positive) and wet area of a face from its strips.</summary>
    private (float Q, float A) FaceQA(int i, int j, float[] b, float[] q)
    {
        float top = MathF.Max(Eta[i], Eta[j]), sq = 0f, sa = 0f; int o = i * F;
        for (int s = 0; s < F; s++) { float hf = top - b[o + s]; if (hf > P.profundidad_min_flujo_m) { sa += hf; sq += q[o + s]; } }
        return (sq * DxF, sa * DxF);
    }

    private float MaxSpeed(int c)
    {
        int x = c % Nx, y = c / Nx; float u = 0f;
        void Acc((float Q, float A) f) { if (f.A > 1e-6f) u = MathF.Max(u, MathF.Abs(f.Q) / f.A); }
        if (x + 1 < Nx) Acc(FaceQA(c, c + 1, Bx, Qx));
        if (x > 0) Acc(FaceQA(c - 1, c, Bx, Qx));
        if (y + 1 < Ny) Acc(FaceQA(c, c + Nx, By, Qy));
        if (y > 0) Acc(FaceQA(c - Nx, c, By, Qy));
        return u;
    }

    private bool Candidate(int c) =>
        V[c] > 0 && _noNode[c] == 0 && _cool[c] == 0 && Eta[c] - _zmin[c] >= L!.profundidad_min_m && MaxSpeed(c) < L.velocidad_max_ms;

    /// <summary>P0 of the state of the art: which depth sets the CFL, and the deepest water that is moving.</summary>
    public bool Diag;
    private void Diagnose()
    {
        var lp = L ?? new LagosP { profundidad_min_m = 0.1f, velocidad_max_ms = 0.05f };
        float hmax = -1, uAt = 0, hMov = 0;
        var depths = new List<float>();
        for (int t = 0; t < TilesX * TilesY; t++)
        {
            if (_tileMaxU[t] <= _activeU) continue;
            int tx = t % TilesX, ty = t / TilesX, x0 = tx * T, y0 = ty * T, x1 = Math.Min(x0 + T, Nx), y1 = Math.Min(y0 + T, Ny);
            for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++)
                {
                    int c = y * Nx + x; float d = DepthOf(c); if (d <= 0) continue;
                    depths.Add(d);
                    float u = MaxSpeed(c);
                    if (d > hmax) { hmax = d; uAt = u; }
                    if ((u >= lp.velocidad_max_ms || d < lp.profundidad_min_m) && d > hMov) hMov = d;
                }
        }
        St.DiagHmax = hmax; St.DiagUAtHmax = uAt; St.DiagHmaxMoving = hMov;
        // "CFL of few cells" (5th spike, finding 2): substeps the step would need if the deepest 0.01 / 0.1 / 1 % of the wet coarse cells
        // were left out of the global CFL (they would take their own substeps)
        depths.Sort();
        string Pct(double p) { if (depths.Count == 0) return "-"; int k = Math.Clamp((int)Math.Floor(p * (depths.Count - 1)), 0, depths.Count - 1); float h = depths[k]; return $"{h:0.00}m/{P.Substeps(_lastWorldDt, Dx, h)}ss(n_above={depths.Count - 1 - k})"; }
        St.DiagPct = depths.Count == 0 ? "" : $"wet={depths.Count} all={hmax:0.00}m/{P.Substeps(_lastWorldDt, Dx, hmax)}ss p99.99={Pct(0.9999)} p99.9={Pct(0.999)} p99={Pct(0.99)}";
    }

    private void Detect()
    {
        var lp = L!;
        long n = (long)Nx * Ny;
        if (_prevNodeOf.Length != n) { _prevNodeOf = new int[n]; Array.Fill(_prevNodeOf, -1); }
        Array.Fill(_nodeOf, -1); Array.Clear(_vis); Array.Clear(_nodeTile);
        _nodes.Clear(); _nodeFaceH = 0;
        long ops = 0;
        // candidate cells in active tiles, in tile order then row order (deterministic)
        var cand = new List<int>();
        for (int t = 0; t < TilesX * TilesY; t++)
        {
            if (_tileMaxU[t] <= _activeU) continue;
            int tx = t % TilesX, ty = t / TilesX, x0 = tx * T, y0 = ty * T, x1 = Math.Min(x0 + T, Nx), y1 = Math.Min(y0 + T, Ny);
            for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) { int c = y * Nx + x; ops++; if (Candidate(c)) { _vis[c] = 1; cand.Add(c); } }
        }
        // cooldown ticks down once per step
        for (long i = 0; i < n; i++) if (_cool[i] > 0) _cool[i]--;
        cand.Sort();
        var q = new Queue<int>(); var comp = new List<int>();
        foreach (int s in cand)
        {
            if (_vis[s] != 1) continue;
            comp.Clear(); q.Enqueue(s); _vis[s] = 2; float lo = Eta[s], hi = Eta[s];
            while (q.Count > 0)
            {
                int c = q.Dequeue(); comp.Add(c); ops++;
                int x = c % Nx, y = c / Nx;
                void Try(int j) { if (_vis[j] == 1 && MathF.Abs(Eta[j] - Eta[c]) < lp.desnivel_cara_max_m) { _vis[j] = 2; q.Enqueue(j); lo = MathF.Min(lo, Eta[j]); hi = MathF.Max(hi, Eta[j]); } }
                if (x + 1 < Nx) Try(c + 1); if (x > 0) Try(c - 1); if (y + 1 < Ny) Try(c + Nx); if (y > 0) Try(c - Nx);
            }
            if (comp.Count * (double)Dx * Dx < lp.area_min_m2 || hi - lo >= lp.desnivel_total_max_m) continue;
            comp.Sort();
            var nd = new Node { Cells = comp.ToArray() };
            int id = _nodes.Count;
            foreach (int c in nd.Cells) _nodeOf[c] = id;
            // node table: all fine beds of its cells, sorted
            nd.Zs = new float[nd.Cells.Length * M]; int k = 0;
            foreach (int c in nd.Cells) for (int m = 0; m < M; m++) nd.Zs[k++] = _zs[(long)c * M + m];
            Array.Sort(nd.Zs); nd.Ps = new double[nd.Zs.Length]; double ps = 0; for (int m = 0; m < nd.Zs.Length; m++) { ps += nd.Zs[m]; nd.Ps[m] = ps; }
            ops += (long)nd.Zs.Length * (1 + (int)Math.Log2(Math.Max(2, nd.Zs.Length)));
            foreach (int c in nd.Cells) nd.Vol += V[c];
            nd.Eta = EtaOf(nd.Zs, nd.Ps, 0, nd.Zs.Length, nd.Vol * (double)_uToD);
            // formation test: head loss of the through-flow across the node
            if (HeadLoss(nd, BoundaryAbsQ(nd, id) * 0.5) >= lp.perdida_formacion_m) { foreach (int c in nd.Cells) _nodeOf[c] = -1; continue; }
            _nodes.Add(nd);
        }
        // tracked (boundary) and interior cells, internal faces at rest, levels and caps
        foreach (var nd in _nodes)
        {
            int id = _nodeOf[nd.Cells[0]];
            var tr = new List<int>(); var inn = new List<int>();
            foreach (int c in nd.Cells)
            {
                int x = c % Nx, y = c / Nx;
                bool b = (x + 1 < Nx && _nodeOf[c + 1] != id) || (x > 0 && _nodeOf[c - 1] != id) || (y + 1 < Ny && _nodeOf[c + Nx] != id) || (y > 0 && _nodeOf[c - Nx] != id);
                if (b) tr.Add(c); else inn.Add(c);
                if (x + 1 < Nx && _nodeOf[c + 1] == id) { ZeroStrips(Qx, c); Rx[c] = 0f; Mx[c] = 0; }
                if (y + 1 < Ny && _nodeOf[c + Nx] == id) { ZeroStrips(Qy, c); Ry[c] = 0f; My[c] = 0; }
                Eta[c] = nd.Eta;
            }
            nd.Tracked = tr.ToArray(); nd.Interior = inn.ToArray();
            foreach (int c in nd.Tracked) { nd.SumTracked += V[c]; _vnot[c] = UnitsAtLevel(c, nd.Eta); _nodeTile[TileOf(c)] = 1; }
            _nodeFaceH = MathF.Max(_nodeFaceH, BoundaryFaceDepth(nd, id));
            ops += nd.Cells.Length * 4;
        }
        // tile maxima without node cells (CFL and activation)
        var touched = new SortedSet<int>(); foreach (var nd in _nodes) foreach (int c in nd.Cells) touched.Add(TileOf(c));
        foreach (int t in touched) RefreshTile(t, false);
        int cells = 0; foreach (var nd in _nodes) cells += nd.Cells.Length;
        int trans = 0; for (long i = 0; i < n; i++) if ((_prevNodeOf[i] >= 0) != (_nodeOf[i] >= 0)) trans++;
        St.Nodes = _nodes.Count; St.NodeCells = cells; St.Transitions = trans; St.NodeOpsLastStep += ops;
    }

    private double BoundaryAbsQ(Node nd, int id)
    {
        double s = 0;
        foreach (int c in nd.Cells)
        {
            int x = c % Nx, y = c / Nx;
            if (x + 1 < Nx && _nodeOf[c + 1] != id) s += MathF.Abs(FaceQA(c, c + 1, Bx, Qx).Q);
            if (x > 0 && _nodeOf[c - 1] != id) s += MathF.Abs(FaceQA(c - 1, c, Bx, Qx).Q);
            if (y + 1 < Ny && _nodeOf[c + Nx] != id) s += MathF.Abs(FaceQA(c, c + Nx, By, Qy).Q);
            if (y > 0 && _nodeOf[c - Nx] != id) s += MathF.Abs(FaceQA(c - Nx, c, By, Qy).Q);
        }
        return s;
    }

    /// <summary>Deepest strip on the node's boundary faces at the node level (the CFL of the neighbours sees it).</summary>
    private float BoundaryFaceDepth(Node nd, int id)
    {
        float h = 0;
        foreach (int c in nd.Tracked)
        {
            int x = c % Nx, y = c / Nx;
            void Acc(int a, int bb, float[] b) { float top = MathF.Max(Eta[a], Eta[bb]); for (int s = 0; s < F; s++) h = MathF.Max(h, top - b[a * F + s]); }
            if (x + 1 < Nx && _nodeOf[c + 1] != id) Acc(c, c + 1, Bx);
            if (x > 0 && _nodeOf[c - 1] != id) Acc(c - 1, c, Bx);
            if (y + 1 < Ny && _nodeOf[c + Nx] != id) Acc(c, c + Nx, By);
            if (y > 0 && _nodeOf[c - Nx] != id) Acc(c - Nx, c, By);
        }
        return h;
    }

    /// <summary>Friction head loss (m) of a through-flow Qt across a node taken as a square of side √area with its mean depth.</summary>
    private double HeadLoss(Node nd, double qt)
    {
        if (qt <= 0) return 0;
        double wet = 0; int k = 0; while (k < nd.Zs.Length && nd.Zs[k] < nd.Eta) k++;
        wet = k * (double)_aF; if (wet <= 0) return 0;
        double h = nd.Vol * _unitM3 / wet, side = Math.Sqrt(wet), u = qt / (side * h);
        double n2 = P.manning_n * (double)P.manning_n;
        return n2 * u * u / Math.Pow(h, 4.0 / 3.0) * side;
    }

    private void NodeSubstep()
    {
        foreach (var nd in _nodes)
        {
            int id = _nodeOf[nd.Cells[0]];
            long s = 0; foreach (int c in nd.Tracked) s += V[c];
            nd.Vol += s - nd.SumTracked; nd.SumTracked = s;
            nd.Eta = EtaOf(nd.Zs, nd.Ps, 0, nd.Zs.Length, nd.Vol * (double)_uToD);
            foreach (int c in nd.Tracked)
            {
                Eta[c] = nd.Eta; _vnot[c] = UnitsAtLevel(c, nd.Eta);
                int x = c % Nx, y = c / Nx;
                if (x + 1 < Nx && _nodeOf[c + 1] != id) nd.AbsMoved += Math.Abs(Mx[c]);
                if (x > 0 && _nodeOf[c - 1] != id) nd.AbsMoved += Math.Abs(Mx[c - 1]);
                if (y + 1 < Ny && _nodeOf[c + Nx] != id) nd.AbsMoved += Math.Abs(My[c]);
                if (y > 0 && _nodeOf[c - Nx] != id) nd.AbsMoved += Math.Abs(My[c - Nx]);
            }
            St.NodeOpsLastStep += nd.Tracked.Length * 6 + (int)Math.Log2(Math.Max(2, nd.Zs.Length));
        }
    }

    /// <summary>End of the world step: spread each node's volume back to its cells by level (exact), test the break criterion.</summary>
    private void EndNodes(float worldDt)
    {
        var lp = L!;
        foreach (var nd in _nodes)
        {
            if (nd.Vol < 0) throw new InvalidOperationException("negative node volume");
            var units = new int[nd.Cells.Length]; long sum = 0;
            for (int k = 0; k < nd.Cells.Length; k++) { units[k] = UnitsAtLevel(nd.Cells[k], nd.Eta); sum += units[k]; }
            long rem = nd.Vol - sum;
            // deterministic remainder: by (lowest bed, index); taking back if the float level overshot
            var order = Enumerable.Range(0, nd.Cells.Length).OrderBy(k => _zmin[nd.Cells[k]]).ThenBy(k => nd.Cells[k]).ToArray();
            int p = 0;
            while (rem > 0) { units[order[p % order.Length]]++; rem--; p++; }
            for (int k = order.Length - 1; rem < 0; k = k == 0 ? order.Length - 1 : k - 1) { int c = order[k]; int take = (int)Math.Min(-rem, units[c]); units[c] -= take; rem += take; }
            for (int k = 0; k < nd.Cells.Length; k++) { int c = nd.Cells[k]; V[c] = units[k]; Eta[c] = EtaOfUnits(c, units[k]); }
            St.NodeOpsLastStep += nd.Cells.Length * 3;
            double qt = nd.AbsMoved * _unitM3 / (2.0 * worldDt);
            if (HeadLoss(nd, qt) > lp.perdida_rotura_m) { St.Broken++; foreach (int c in nd.Cells) _cool[c] = (byte)lp.pasos_enfriamiento; }
        }
        // membership of this step, for counting transitions at the next detection
        Array.Copy(_nodeOf, _prevNodeOf, _nodeOf.Length);
        Array.Fill(_nodeOf, -1);
        var touched = new SortedSet<int>(); foreach (var nd in _nodes) foreach (int c in nd.Cells) touched.Add(TileOf(c));
        foreach (int t in touched) RefreshTile(t, false);
        Array.Clear(_nodeTile);
        _nodes.Clear();
    }

    // ------------------------------------------------------------------ local refinement (spike-agua-refinado-local, 2026-11-28)
    /// <summary>Detection and time-stepping options of the local refinement (technical, fixed before measuring fidelity).</summary>
    public sealed class RefineCfg
    {
        /// <summary>Refine a coarse cell whose interior barrier B (see BarrierOf) is at least this high (m).</summary>
        public float Barrier = 0.2f;
        /// <summary>Variant "e": also refine if two neighbouring fine cells inside the coarse cell differ by at least this (m).</summary>
        public float Step = float.PositiveInfinity;
        /// <summary>Framework check: refine every interior coarse cell.</summary>
        public bool All;
        /// <summary>Variant "g": no two-level stepping; the whole map takes the fine substep count.</summary>
        public bool Global;
    }
    public RefineCfg? Rf;
    private bool _rfOn;
    private byte[] _ref = Array.Empty<byte>();
    private int[] _vf = Array.Empty<int>();
    private float[] _qxf = Array.Empty<float>(), _qyf = Array.Empty<float>(), _rxf = Array.Empty<float>(), _ryf = Array.Empty<float>();
    private int[] _mxf = Array.Empty<int>(), _myf = Array.Empty<int>();
    private int[] _budX = Array.Empty<int>(), _budY = Array.Empty<int>();
    private int[] _refList = Array.Empty<int>(), _ifList = Array.Empty<int>();
    private int[] _fineWork = Array.Empty<int>(), _fwMaxU = Array.Empty<int>(); private float[] _fwMaxH = Array.Empty<float>();
    private int _fwCount, _fwStrips;
    private int[] _tileMaxUf = Array.Empty<int>(); private float[] _tileMaxHf = Array.Empty<float>();
    private int _activeUf, _r = 1;
    private float _dI;
    private bool _everRefined;
    private long _fineCs, _stripCs;
    public int RfR = 1, RfNc, RfNf; public float RfHf;
    public long FineCellSubstepsLastStep, StripSubstepsLastStep;
    public int RefinedCount => _refList.Length;
    public bool IsRefined(int c) => _rfOn && _ref[c] == 1;
    public int InterfaceCount => _ifList.Length;
    public sealed record RefineEdit(int Detected, int ToRefined, int ToCoarse, long UnitsMoved, long FacesZeroed, long DetectOps);
    public RefineEdit LastRefineEdit = new(0, 0, 0, 0, 0, 0);

    public void EnableRefinement(RefineCfg cfg)
    {
        if (F == 1) throw new ArgumentException("refinement needs a coarse factor > 1");
        Rf = cfg; _rfOn = true;
        long n = (long)Nx * Ny, nf = (long)NxF * NyF;
        _ref = new byte[n]; _vf = new int[nf];
        _qxf = new float[nf]; _qyf = new float[nf]; _rxf = new float[nf]; _ryf = new float[nf]; _mxf = new int[nf]; _myf = new int[nf];
        _budX = new int[n]; _budY = new int[n];
        int nt = TilesX * TilesY; _tileMaxUf = new int[nt]; _tileMaxHf = new float[nt];
        _activeUf = (int)Math.Ceiling(P.profundidad_activa_m * (double)_aF / _unitM3);
        _dI = (Dx + DxF) * 0.5f;
        var all = new int[n]; for (int i = 0; i < n; i++) all[i] = i;
        Redetect(all);
    }

    /// <summary>
    /// Interior barrier of coarse cell (cx, cy) on a fine bed raster: flood its F² fine cells from the lowest one (minimax path through
    /// faces, inside the coarse cell) and return max(pass height − own bed). 0 if every fine cell can be reached from the lowest one without
    /// climbing (one level represents it); the sill height of a wall, parapet or row that splits the cell otherwise. Also the largest step
    /// between neighbouring fine cells (variant "e"). Ops: relaxation sweeps × F² × 4.
    /// </summary>
    public static float BarrierOf(float[] zf, int nxf, int cx, int cy, int f, out float maxStep, out int ops)
    {
        int m = f * f; Span<float> z = stackalloc float[m]; Span<float> p = stackalloc float[m];
        int lo = 0;
        for (int k = 0; k < m; k++) { z[k] = zf[(cy * f + k / f) * nxf + cx * f + k % f]; p[k] = float.PositiveInfinity; if (z[k] < z[lo]) lo = k; }
        p[lo] = z[lo]; maxStep = 0; ops = 0;
        for (int k = 0; k < m; k++)
        {
            if (k % f + 1 < f) maxStep = MathF.Max(maxStep, MathF.Abs(z[k] - z[k + 1]));
            if (k + f < m) maxStep = MathF.Max(maxStep, MathF.Abs(z[k] - z[k + f]));
        }
        bool changed = true;
        while (changed)
        {
            changed = false;
            for (int k = 0; k < m; k++)
            {
                if (k == lo) continue;
                float best = float.PositiveInfinity; int lx = k % f;
                if (lx > 0) best = MathF.Min(best, p[k - 1]); if (lx + 1 < f) best = MathF.Min(best, p[k + 1]);
                if (k >= f) best = MathF.Min(best, p[k - f]); if (k + f < m) best = MathF.Min(best, p[k + f]);
                float cand = MathF.Max(z[k], best);
                if (cand < p[k]) { p[k] = cand; changed = true; }
            }
            ops += m * 4;
        }
        float b = 0; for (int k = 0; k < m; k++) b = MathF.Max(b, p[k] - z[k]);
        return b;
    }

    private bool WantRefined(int c, ref long ops)
    {
        int cx = c % Nx, cy = c / Nx;
        if (cx == 0 || cx == Nx - 1) return false; // inlet and outlet columns stay coarse
        if (Rf!.All) return true;
        float b = BarrierOf(_zf, NxF, cx, cy, F, out float step, out int o); ops += o;
        return b >= Rf.Barrier || step >= Rf.Step;
    }

    /// <summary>Re-detects the given coarse cells (any order; processed sorted) and switches the ones whose state changes. Exact in units.</summary>
    private void Redetect(IEnumerable<int> cells)
    {
        var sorted = cells as int[] ?? cells.Distinct().OrderBy(x => x).ToArray();
        long ops = 0, moved = 0, zeroed = 0; int toR = 0, toC = 0;
        var tiles = new SortedSet<int>();
        foreach (int c in sorted)
        {
            bool want = WantRefined(c, ref ops);
            if (want == (_ref[c] == 1)) continue;
            zeroed += ZeroBoundary(c);
            if (want) { moved += V[c]; ToRefined(c); toR++; } else { ToCoarse(c); moved += V[c]; toC++; }
            tiles.Add(TileOf(c));
        }
        if (toR + toC > 0) RebuildLists(); // O(map) scan in the spike; incremental lists are possible (only neighbours of switched cells change)
        foreach (int t in tiles) { RefreshTile(t, false); RefreshFineTile(t); }
        LastRefineEdit = new RefineEdit(sorted.Length, toR, toC, moved, zeroed, ops);
    }

    /// <summary>Spreads the coarse volume onto the fine cells by level (exact: floor per cell, remainder to the lowest by bed then index).</summary>
    private void ToRefined(int c)
    {
        int u = V[c]; float eta = Eta[c];
        var units = new int[M]; long sum = 0;
        for (int k = 0; k < M; k++) { float d = eta - _zf[FineIdx(c, k)]; units[k] = d > 0 && u > 0 ? (int)(d / _uToD) : 0; sum += units[k]; }
        long rem = u - sum;
        var order = Enumerable.Range(0, M).OrderBy(k => _zf[FineIdx(c, k)]).ThenBy(k => k).ToArray();
        for (int p = 0; rem > 0; p++) { units[order[p % M]]++; rem--; }
        for (int p = M - 1; rem < 0; p = p == 0 ? M - 1 : p - 1) { int take = (int)Math.Min(-rem, units[order[p]]); units[order[p]] -= take; rem += take; }
        for (int k = 0; k < M; k++) _vf[FineIdx(c, k)] = units[k];
        V[c] = 0; Eta[c] = EtaOfUnits(c, 0); _ref[c] = 1; _everRefined = true;
    }

    private void ToCoarse(int c)
    {
        long s = 0; for (int k = 0; k < M; k++) { int f = FineIdx(c, k); s += _vf[f]; _vf[f] = 0; }
        V[c] = (int)s; _ref[c] = 0; Eta[c] = EtaOfUnits(c, V[c]);
    }

    /// <summary>Zeroes every face on the boundary of coarse cell c (coarse strips and fine faces) and its interior fine faces.</summary>
    private long ZeroBoundary(int c)
    {
        int cx = c % Nx, cy = c / Nx; long z = 0;
        void Coarse(float[] q, float[] r, int[] m, int i) { for (int s = 0; s < F; s++) q[i * F + s] = 0f; r[i] = 0f; m[i] = 0; z += F; }
        Coarse(Qx, Rx, Mx, c); Coarse(Qy, Ry, My, c);
        if (cx > 0) Coarse(Qx, Rx, Mx, c - 1); if (cy > 0) Coarse(Qy, Ry, My, c - Nx);
        z += ZeroFineOwned(c, all: true);
        return z;
    }

    /// <summary>Fine faces a refined cell computes: east and south of each of its fine cells, plus the west / north boundary strips.</summary>
    private long ZeroFineOwned(int c, bool all = false)
    {
        int cx = c % Nx, cy = c / Nx; long z = 0;
        for (int k = 0; k < M; k++)
        {
            int f = FineIdx(c, k), lx = k % F, ly = k / F;
            _qxf[f] = 0f; _rxf[f] = 0f; _mxf[f] = 0; _qyf[f] = 0f; _ryf[f] = 0f; _myf[f] = 0; z += 2;
            if (lx == 0 && cx > 0 && (all || _ref[c - 1] == 0)) { _qxf[f - 1] = 0f; _rxf[f - 1] = 0f; _mxf[f - 1] = 0; z++; }
            if (ly == 0 && cy > 0 && (all || _ref[c - Nx] == 0)) { _qyf[f - NxF] = 0f; _ryf[f - NxF] = 0f; _myf[f - NxF] = 0; z++; }
        }
        return z;
    }

    private void RebuildLists()
    {
        var rl = new List<int>(); var il = new List<int>();
        for (int c = 0; c < _ref.Length; c++)
        {
            if (_ref[c] == 1) { rl.Add(c); continue; }
            int x = c % Nx, y = c / Nx;
            if ((x > 0 && _ref[c - 1] == 1) || (x + 1 < Nx && _ref[c + 1] == 1) || (y > 0 && _ref[c - Nx] == 1) || (y + 1 < Ny && _ref[c + Nx] == 1)) il.Add(c);
        }
        _refList = rl.ToArray(); _ifList = il.ToArray();
        _fineWork = new int[_refList.Length]; _fwMaxU = new int[_refList.Length]; _fwMaxH = new float[_refList.Length];
    }

    private bool Proc(int c) => _proc[TileOf(c)] == 1;

    private void BuildFineWork()
    {
        int n = 0, strips = 0;
        foreach (int c in _refList)
        {
            if (!Proc(c)) continue;
            _fineWork[n++] = c;
            int x = c % Nx, y = c / Nx;
            if (_ref[c - 1] == 0) strips += F; if (_ref[c + 1] == 0) strips += F;
            if (y > 0 && _ref[c - Nx] == 0) strips += F; if (y + 1 < Ny && _ref[c + Nx] == 0) strips += F;
        }
        _fwCount = n; _fwStrips = strips;
    }

    private void RefreshFineAll() { var tiles = new SortedSet<int>(); foreach (int c in _refList) tiles.Add(TileOf(c)); foreach (int t in tiles) RefreshFineTile(t); }

    private void RefreshFineTile(int t)
    {
        int tx = t % TilesX, ty = t / TilesX, x0 = tx * T, y0 = ty * T, x1 = Math.Min(x0 + T, Nx), y1 = Math.Min(y0 + T, Ny);
        int mu = 0;
        for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++)
            {
                int c = y * Nx + x; if (_ref[c] == 0) continue;
                for (int k = 0; k < M; k++) mu = Math.Max(mu, _vf[FineIdx(c, k)]);
            }
        _tileMaxUf[t] = mu; _tileMaxHf[t] = mu * _uToD;
    }

    /// <summary>CFL depth of the fine level: deepest refined fine cell, and the deepest coarse cell on the interface (its strips run fine).</summary>
    private float FineCflDepth()
    {
        float h = 0; foreach (var x in _tileMaxHf) h = MathF.Max(h, x);
        foreach (int c in _ifList) h = MathF.Max(h, DepthOf(c));
        return h;
    }

    private void FineSubstep(float dt)
    {
        var opt = new ParallelOptions { MaxDegreeOfParallelism = Threads };
        float toU = (float)(DxF * dt / _unitM3);
        if (Threads == 1) { for (int k = 0; k < _fwCount; k++) FineFlux(_fineWork[k], dt, toU); for (int k = 0; k < _fwCount; k++) FineVolume(k); foreach (int c in _ifList) IfaceVolume(c); }
        else
        {
            Parallel.For(0, _fwCount, opt, k => FineFlux(_fineWork[k], dt, toU));
            Parallel.For(0, _fwCount, opt, k => FineVolume(k));
            Parallel.For(0, _ifList.Length, opt, k => IfaceVolume(_ifList[k]));
        }
        // tile maxima (max is order independent: deterministic)
        for (int k = 0; k < _fwCount; k++) { int t = TileOf(_fineWork[k]); _tileMaxUf[t] = 0; _tileMaxHf[t] = 0; }
        for (int k = 0; k < _fwCount; k++) { int t = TileOf(_fineWork[k]); if (_fwMaxU[k] > _tileMaxUf[t]) { _tileMaxUf[t] = _fwMaxU[k]; _tileMaxHf[t] = _fwMaxU[k] * _uToD; } }
        foreach (int c in _ifList) { int t = TileOf(c); if (V[c] > _tileMaxU[t]) _tileMaxU[t] = V[c]; float d = DepthOf(c); if (d > _tileMaxH[t]) _tileMaxH[t] = d; }
        for (int k = 0; k < _ctl.Length; k++)
        {
            int fc = _ctl[k] * F + F - 1; long s = 0;
            for (int fy = 0; fy < NyF; fy++) s += _mxf[(long)fy * NxF + fc];
            _ctlUnits[k] += s;
        }
        _fineCs += (long)_fwCount * M; _stripCs += _fwStrips;
    }

    private void FineFlux(int c, float dt, float toU)
    {
        int cx = c % Nx, cy = c / Nx;
        float g = P.g, n2 = P.manning_n * P.manning_n, hmin = P.profundidad_min_flujo_m;
        for (int ly = 0; ly < F; ly++)
            for (int lx = 0; lx < F; lx++)
            {
                int fx = cx * F + lx, fy = cy * F + ly, f = fy * NxF + fx;
                // west / north boundary strips toward a coarse neighbour (stored on the neighbour's fine cell, computed here)
                if (lx == 0 && _ref[c - 1] == 0)
                    Strip(ref _qxf[f - 1], ref _rxf[f - 1], ref _mxf[f - 1], c - 1, f - 1, f, true, ref _budX[c - 1], dt, toU);
                if (ly == 0 && cy > 0 && _ref[c - Nx] == 0)
                    Strip(ref _qyf[f - NxF], ref _ryf[f - NxF], ref _myf[f - NxF], c - Nx, f - NxF, f, true, ref _budY[c - Nx], dt, toU);
                // east
                int ce = lx + 1 < F ? c : c + 1;
                if (ce == c || _ref[ce] == 1)
                {
                    if (ce != c && !Proc(ce)) { _qxf[f] = 0f; _rxf[f] = 0f; _mxf[f] = 0; }
                    else IntWater.Face(ref _qxf[f], ref _rxf[f], ref _mxf[f], _zf[f], _vf[f] * _uToD, _vf[f], _zf[f + 1], _vf[f + 1] * _uToD, _vf[f + 1], g, n2, hmin, dt, DxF, DxF, _aF, _aF, toU, 4, 4);
                }
                else Strip(ref _qxf[f], ref _rxf[f], ref _mxf[f], ce, f + 1, f, false, ref _budX[c], dt, toU);
                // south
                if (fy + 1 >= NyF) { _qyf[f] = 0f; _ryf[f] = 0f; _myf[f] = 0; continue; }
                int cs = ly + 1 < F ? c : c + Nx;
                if (cs == c || _ref[cs] == 1)
                {
                    if (cs != c && !Proc(cs)) { _qyf[f] = 0f; _ryf[f] = 0f; _myf[f] = 0; }
                    else IntWater.Face(ref _qyf[f], ref _ryf[f], ref _myf[f], _zf[f], _vf[f] * _uToD, _vf[f], _zf[f + NxF], _vf[f + NxF] * _uToD, _vf[f + NxF], g, n2, hmin, dt, DxF, DxF, _aF, _aF, toU, 4, 4);
                }
                else Strip(ref _qyf[f], ref _ryf[f], ref _myf[f], cs, f + NxF, f, false, ref _budY[c], dt, toU);
            }
    }

    /// <summary>
    /// Interface strip between coarse cell C (level η, fine cell fa on its side of the face) and refined fine cell fb. Bed = max of the two
    /// fine beds (the subgrid rule); centre distance (Dx + DxF)/2; local-inertial discharge with its own carry; whole units. Donor caps: the
    /// fine cell 1/4 per face and substep (G); the coarse cell spends a per-face budget of 1/4 of its volume at the start of the coarse
    /// substep, in strip order (deterministic). <paramref name="coarseFirst"/>: C is west / north (positive flow C → fb).
    /// </summary>
    private void Strip(ref float q, ref float rem, ref int mv, int C, int fa, int fb, bool coarseFirst, ref int budget, float dt, float toU)
    {
        if (!Proc(C)) { q = 0f; rem = 0f; mv = 0; return; }
        int vc = V[C], vb = _vf[fb];
        if (vc <= 0 && vb <= 0) { q = 0f; rem = 0f; mv = 0; return; }
        float g = P.g, n2 = P.manning_n * P.manning_n;
        float bed = MathF.Max(_zf[fa], _zf[fb]);
        float ec = Eta[C], eb = _zf[fb] + vb * _uToD;
        float e1 = coarseFirst ? ec : eb, e2 = coarseFirst ? eb : ec;
        float hf = MathF.Max(e1, e2) - bed;
        if (hf <= P.profundidad_min_flujo_m) { q = 0f; rem = 0f; mv = 0; return; }
        float slope = (e2 - e1) / _dI;
        float qn = (q - g * hf * dt * slope) / (1f + g * dt * n2 * MathF.Abs(q) / (hf * hf * MathF.Cbrt(hf)));
        bool donorCoarse = (qn > 0f) == coarseFirst;
        float cap = donorCoarse ? budget * _uToD * _aF / (DxF * dt) : vb * _uToD * _aF / (4f * DxF * dt);
        if (qn > cap) qn = cap; else if (qn < -cap) qn = -cap;
        q = qn;
        float tot = rem + qn * toU;
        int m = (int)MathF.Truncate(tot);
        int capU = donorCoarse ? budget : vb / 4;
        if (m > capU) { m = capU; rem = 0f; } else if (m < -capU) { m = -capU; rem = 0f; } else rem = tot - m;
        if (donorCoarse) budget -= Math.Abs(m);
        mv = m;
    }

    private void FineVolume(int k)
    {
        int c = _fineWork[k]; int mu = 0;
        for (int j = 0; j < M; j++)
        {
            int f = FineIdx(c, j), fx = f % NxF, fy = f / NxF;
            int v = _vf[f] + (fx > 0 ? _mxf[f - 1] : 0) + (fy > 0 ? _myf[f - NxF] : 0) - _mxf[f] - _myf[f];
            if (v < 0) throw new InvalidOperationException($"negative fine volume at {fx},{fy}");
            _vf[f] = v; if (v > mu) mu = v;
        }
        _fwMaxU[k] = mu;
    }

    private void IfaceVolume(int c)
    {
        if (!Proc(c)) return;
        int cx = c % Nx, cy = c / Nx, d = 0;
        if (cx > 0 && _ref[c - 1] == 1) for (int s = 0; s < F; s++) d += _mxf[(cy * F + s) * NxF + cx * F - 1];
        if (cx + 1 < Nx && _ref[c + 1] == 1) for (int s = 0; s < F; s++) d -= _mxf[(cy * F + s) * NxF + cx * F + F - 1];
        if (cy > 0 && _ref[c - Nx] == 1) for (int s = 0; s < F; s++) d += _myf[(cy * F - 1) * NxF + cx * F + s];
        if (cy + 1 < Ny && _ref[c + Nx] == 1) for (int s = 0; s < F; s++) d -= _myf[(cy * F + F - 1) * NxF + cx * F + s];
        if (d == 0) return;
        V[c] += d;
        if (V[c] < 0) throw new InvalidOperationException($"negative coarse volume at interface cell {c}");
        Eta[c] = EtaOfUnits(c, V[c]);
    }

    public string RefInfo() => !_rfOn ? "" : $" refined={_refList.Length} iface={_ifList.Length} r_last={RfR} n_fine_last={RfNf} h_fine_last={RfHf:0.00} fine_cell_substeps_last={FineCellSubstepsLastStep:N0} strip_substeps_last={StripSubstepsLastStep:N0}";

    // ------------------------------------------------------------------ edits (buildings, terraforming): tables of the touched cells and faces
    public sealed record EditCost(int CoarseCells, long ValuesSorted, int Strips);

    /// <summary>Sets fine beds (between steps = start of the next step). Water volume stays in its coarse cell; its level follows.</summary>
    public EditCost SetFine(IEnumerable<(int fx, int fy, float z)> cells)
    {
        var coarse = new SortedSet<int>(); var faces = new SortedSet<int>();
        foreach (var (fx, fy, z) in cells)
        {
            _zf[fy * NxF + fx] = z;
            int cx = fx / F, cy = fy / F, c = cy * Nx + cx; coarse.Add(c);
            if (fx % F == F - 1) faces.Add(c); if (fx % F == 0 && cx > 0) faces.Add(c - 1);
            if (fy % F == F - 1) faces.Add(c); if (fy % F == 0 && cy > 0) faces.Add(c - Nx);
        }
        foreach (int c in coarse) { BuildCellTable(c); if (!_rfOn || _ref[c] == 0) Eta[c] = EtaOfUnits(c, V[c]); }
        foreach (int c in faces) BuildFaces(c);
        foreach (int t in coarse.Select(c => TileOf(c)).Distinct()) RefreshTile(t, false);
        if (_rfOn) Redetect(coarse.ToArray()); // a coarse cell's barrier depends only on its own fine beds
        St.Edits++;
        return new EditCost(coarse.Count, (long)coarse.Count * M, faces.Count * 2 * F);
    }

    /// <summary>
    /// Mitigation 1 of the subgrid risk (agua-realismo-y-renuncias.md §2.1, added 2026-11-28 before measuring): an obstacle cell (wall,
    /// parapet, building) also raises, as a crest, the strip of its own fine row (column) on the nearest coarse face in x (in y). An obstacle
    /// inside a coarse cell then blocks the face it is closest to: it moves by up to F/2 fine cells, but it separates the two sides.
    /// </summary>
    public bool SnapWalls;
    /// <summary>Mitigation 1b (added 2026-11-28 after the diagonal wall leaked with SnapWalls): a coarse cell holding an obstacle is sealed (all
    /// its faces crowned at the obstacle top). Watertight for any wall shape; the wall becomes one coarse cell thick and moves up to F cells.</summary>
    public bool SealCells;
    private float[] _wx = Array.Empty<float>(), _wy = Array.Empty<float>();

    /// <summary>Obstacle cells: their fine bed, plus (with SnapWalls) the crest of the nearest coarse face strips. Same cost class as SetFine.</summary>
    public EditCost SetWall(List<(int fx, int fy, float z)> cells)
    {
        var cost = SetFine(cells);
        if ((!SnapWalls && !SealCells) || F == 1) return cost;
        if (_wx.Length == 0) { _wx = new float[Bx.Length]; _wy = new float[By.Length]; Array.Fill(_wx, float.NegativeInfinity); Array.Fill(_wy, float.NegativeInfinity); }
        var faces = new SortedSet<int>();
        if (SealCells)
        {
            // every coarse cell holding an obstacle gets all its F strips on its 4 faces crowned at the obstacle's top
            var top = new SortedDictionary<int, float>();
            foreach (var (fx, fy, z) in cells) { int c = (fy / F) * Nx + fx / F; top[c] = top.TryGetValue(c, out var t) ? MathF.Max(t, z) : z; }
            void Crown(float[] w, int c, float z) { for (int s = 0; s < F; s++) w[c * F + s] = MathF.Max(w[c * F + s], z); faces.Add(c); }
            foreach (var (c, z) in top)
            {
                int cx = c % Nx, cy = c / Nx;
                if (cx + 1 < Nx) Crown(_wx, c, z); if (cx > 0) Crown(_wx, c - 1, z);
                if (cy + 1 < Ny) Crown(_wy, c, z); if (cy > 0) Crown(_wy, c - Nx, z);
            }
            foreach (int c in faces) BuildFaces(c);
            return cost with { Strips = cost.Strips + faces.Count * 2 * F };
        }
        foreach (var (fx, fy, z) in cells)
        {
            int cx = fx / F, cy = fy / F;
            int fcx = fx % F < F / 2 ? cx - 1 : cx;   // x face: east face of coarse column fcx
            if (fcx >= 0 && fcx + 1 < Nx) { int c = cy * Nx + fcx; _wx[c * F + fy % F] = MathF.Max(_wx[c * F + fy % F], z); faces.Add(c); }
            int fcy = fy % F < F / 2 ? cy - 1 : cy;   // y face: south face of coarse row fcy
            if (fcy >= 0 && fcy + 1 < Ny) { int c = fcy * Nx + cx; _wy[c * F + fx % F] = MathF.Max(_wy[c * F + fx % F], z); faces.Add(c); }
        }
        foreach (int c in faces) BuildFaces(c);
        return cost with { Strips = cost.Strips + faces.Count * 2 * F };
    }

    public float FineZ(int fx, int fy) => _zf[fy * NxF + fx];

    public long UnitsOut() { long s = 0; foreach (var v in _tileSink) s += v; return s; }
    public long UnitsStored() { long s = 0; foreach (var v in V) s += v; foreach (var v in _vf) s += v; return s; }
    public long Imbalance() => UnitsIn + UnitsRain - UnitsOut() - UnitsStored();
    public double QAt(int k) => _ctlUnits[k] * _unitM3 / _lastWorldDt;
    public float DepthAt(int x, int y)
    {
        int c = (y / F) * Nx + x / F;
        if (_rfOn && _ref[c] == 1) return _vf[y * NxF + x] * _uToD;
        return V[c] <= 0 ? 0f : MathF.Max(0f, Eta[c] - _zf[y * NxF + x]);
    }
    public double TotalVolumeM3() => UnitsStored() * _unitM3;
    public ulong Hash()
    {
        var h = Water2.Fnv(Water2.Fnv(Water2.Fnv(Water2.FnvSeed, V), Qx), Qy);
        if (_everRefined) h = Water2.Fnv(Water2.Fnv(Water2.Fnv(h, _vf), _qxf), _qyf); // without refined cells: the sg hash
        return L == null ? h : Water2.Fnv(h, _cool);
    }
    public long MemoryBytes() => (long)_zs.Length * 4 + _ps.Length * 8 + _zmin.Length * 4 + (Bx.Length + By.Length) * 4L;
    public long TableBytesGpu() => (long)_zs.Length * 4 + (Bx.Length + By.Length) * 4L; // a GPU needs sorted beds (+ prefix as float) and strip beds
    public string Info() => $"F={F} cell={Dx}m substeps_last={SubstepsLastStep} hmax_last={HmaxLastStep:0.000} cell_substeps_last={CellSubstepsLastStep:N0} open_cell_substeps_last={OpenCellSubstepsLastStep:N0} strip_substeps_last={OpenCellSubstepsLastStep * 2 * F:N0} active_tiles={_pcount} imbalance_units={Imbalance()}" + RefInfo()
        + (L == null ? "" : $" nodes={St.Nodes} node_cells={St.NodeCells} transitions={St.Transitions} broken={St.Broken} hmax_all_cells={St.HmaxIfAllCells:0.000} node_ops={St.NodeOpsLastStep:N0}");
}
