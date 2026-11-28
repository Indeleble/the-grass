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
                if (_channel[fy * NxF + fx] == 1) { int c = (fy / F) * Nx + fx / F; V[c] += u; UnitsRain += u; }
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
                for (int k = 0; k < M; k++) { float d = f(cx * F + k % F, cy * F + k / F); if (d > 0) add += (int)Math.Round(d * (double)_aF / _unitM3); }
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
        float dt = worldDt / n;
        long cs = 0, open = 0;
        for (int k = 0; k < n; k++)
        {
            if (k % A == 0) BuildProcessList();
            cs += (long)_pcount * T * T; open += _openCells;
            Substep(dt);
            AddInlet(InletUnits(q, dt));
        }
        if (L != null) EndNodes(worldDt);
        SubstepsLastStep = n; SubstepsTotal += n; CellSubstepsLastStep = cs; OpenCellSubstepsLastStep = open; HmaxLastStep = h;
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
                if (_tileMaxU[t] > _activeU || _forced[t] == 1 || _nodeTile[t] == 1)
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
                if (x + 1 < Nx && (x + 1 < x1 || eastOk)) Face(i, i + 1, Bx, Qx, ref Rx[i], ref Mx[i], dt, toUnits);
                else { ZeroStrips(Qx, i); Rx[i] = 0f; Mx[i] = 0; }
                if (y + 1 < Ny && (y + 1 < y1 || southOk)) Face(i, i + Nx, By, Qy, ref Ry[i], ref My[i], dt, toUnits);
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
        foreach (int c in coarse) { BuildCellTable(c); Eta[c] = EtaOfUnits(c, V[c]); }
        foreach (int c in faces) BuildFaces(c);
        foreach (int t in coarse.Select(c => TileOf(c)).Distinct()) RefreshTile(t, false);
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
    public long UnitsStored() { long s = 0; foreach (var v in V) s += v; return s; }
    public long Imbalance() => UnitsIn + UnitsRain - UnitsOut() - UnitsStored();
    public double QAt(int k) => _ctlUnits[k] * _unitM3 / _lastWorldDt;
    public float DepthAt(int x, int y) { int c = (y / F) * Nx + x / F; return V[c] <= 0 ? 0f : MathF.Max(0f, Eta[c] - _zf[y * NxF + x]); }
    public double TotalVolumeM3() => UnitsStored() * _unitM3;
    public ulong Hash() { var h = Water2.Fnv(Water2.Fnv(Water2.Fnv(Water2.FnvSeed, V), Qx), Qy); return L == null ? h : Water2.Fnv(h, _cool); }
    public long MemoryBytes() => (long)_zs.Length * 4 + _ps.Length * 8 + _zmin.Length * 4 + (Bx.Length + By.Length) * 4L;
    public long TableBytesGpu() => (long)_zs.Length * 4 + (Bx.Length + By.Length) * 4L; // a GPU needs sorted beds (+ prefix as float) and strip beds
    public string Info() => $"F={F} cell={Dx}m substeps_last={SubstepsLastStep} hmax_last={HmaxLastStep:0.000} cell_substeps_last={CellSubstepsLastStep:N0} open_cell_substeps_last={OpenCellSubstepsLastStep:N0} strip_substeps_last={OpenCellSubstepsLastStep * 2 * F:N0} active_tiles={_pcount} imbalance_units={Imbalance()}"
        + (L == null ? "" : $" nodes={St.Nodes} node_cells={St.NodeCells} transitions={St.Transitions} broken={St.Broken} hmax_all_cells={St.HmaxIfAllCells:0.000} node_ops={St.NodeOpsLastStep:N0}");
}
