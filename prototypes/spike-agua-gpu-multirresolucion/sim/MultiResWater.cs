// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿agua en todo el mapa, mismo resultado a cualquier velocidad, hasta 10x (GPU o multirresolución)? / Fecha: 2026-11-27
// Candidate M: explicit local-inertial water on a two-level grid that refines and coarsens by itself from the state (never by a
// declaration of the player). Blocks of R×R fine cells (8 m with R = 4 and 2 m cells) are either one coarse cell or R² fine cells.
//  - A block is fine if it holds a sheet (depth ≥ profundidad_lamina_m), or it is wet and rough (a channel: residual of the block
//    terrain to its best plane ≥ rugosidad_cauce_m), or it was edited (Edited mask, set by a terrain edit). Otherwise it coarsens
//    after pasos_para_engrosar world steps below histeresis·lámina. Levels change only between world steps.
//  - Volume is an integer number of units (0.1 L) per fine cell or per coarse block: refining distributes the block units by a
//    level fill with an exact integer remainder, coarsening sums them. The balance is exact.
//  - Faces: fine-fine (2 m), coarse-coarse (8 m) and coarse-fine (2 m wide, centres 5 m apart). Each face has one owner (the west or
//    north side) and a gather update, as in the single-resolution code, so the result does not depend on threads.
//  - Local time stepping: fine and interface faces move every fine substep; coarse-coarse faces every K fine substeps, with K from
//    the CFL of the (shallow) coarse cells.
using Base.Valle;

namespace Base;

public sealed class MultiResWater : IWater
{
    public string Name { get; }
    public int Threads { get; set; }
    private readonly AguaP P; private readonly MultiresP M; private readonly Grid _t;
    public readonly int Nx, Ny, R, Bx, By, TB, TX, TY;
    public readonly float Dx, Dc;
    private readonly float[] Z, Zc, Rough;
    public readonly int[] Vf, Vc, Mxf, Myf, Mxc, Myc;
    private readonly float[] Qxf, Qyf, Rxf, Ryf, Qxc, Qyc, Rxc, Ryc;
    public readonly byte[] Lvl; private readonly int[] _calm; public readonly byte[] Edited;
    private readonly float[] _tileMaxF, _tileMaxC;
    private readonly byte[] _proc, _wasProc, _forcedTile;
    private readonly long[] _tileSink; private readonly int[] _plist; private int _pcount;
    private readonly int[] _inlet; private readonly int[] _ctl; private readonly long[] _ctlUnits;
    private readonly double _u; private readonly float _af, _ac, _uToDf, _uToDc;
    private double _inCarry; private float _lastWorldDt = 1;
    public long UnitsIn, UnitsRain;
    public int SubstepsLastStep, KLast, Refined, Coarsened;
    public long CellSubstepsLastStep;

    public MultiResWater(string name, Grid t, AguaP p, MultiresP m, int threads, int[] ctl)
    {
        Name = name; _t = t; P = p; M = m; Threads = threads; Nx = t.Nx; Ny = t.Ny; Dx = t.Cell; R = m.factor; Dc = Dx * R; Z = t.Z;
        if (Nx % R != 0 || Ny % R != 0) throw new ArgumentException("grid must be a multiple of the block factor");
        Bx = Nx / R; By = Ny / R; TB = m.trozo_bloques; TX = (Bx + TB - 1) / TB; TY = (By + TB - 1) / TB;
        _u = p.UnitM3; _af = Dx * Dx; _ac = Dc * Dc; _uToDf = (float)(_u / _af); _uToDc = (float)(_u / _ac);
        long n = (long)Nx * Ny; int nb = Bx * By, nt = TX * TY;
        Vf = new int[n]; Mxf = new int[n]; Myf = new int[n]; Qxf = new float[n]; Qyf = new float[n]; Rxf = new float[n]; Ryf = new float[n];
        Vc = new int[nb]; Mxc = new int[nb]; Myc = new int[nb]; Qxc = new float[nb]; Qyc = new float[nb]; Rxc = new float[nb]; Ryc = new float[nb];
        Lvl = new byte[nb]; _calm = new int[nb]; Edited = new byte[nb]; Zc = new float[nb]; Rough = new float[nb];
        _tileMaxF = new float[nt]; _tileMaxC = new float[nt]; _proc = new byte[nt]; _wasProc = new byte[nt]; _forcedTile = new byte[nt]; _tileSink = new long[nt]; _plist = new int[nt];
        BuildBlockTerrain();
        _inlet = Water2.InletCells(t).ToArray();
        foreach (int c in _inlet) { int b = BlockOf(c); Edited[b] = 1; _forcedTile[TileOfBlock(b)] = 1; }
        _ctl = ctl; _ctlUnits = new long[ctl.Length];
        foreach (int c in ctl) if ((c + 1) % R != 0) throw new ArgumentException($"control column {c} is not on a block edge");
    }

    private int BlockOf(long i) => (int)((i / Nx) / R * Bx + (i % Nx) / R);
    private int TileOfBlock(int b) => (b / Bx) / TB * TX + (b % Bx) / TB;

    /// <summary>Coarse bed = mean of the fine beds (keeps the volume–level relation when submerged); roughness = residual to the best plane.</summary>
    private void BuildBlockTerrain()
    {
        float c = (R - 1) * 0.5f; float sxx = 0; for (int k = 0; k < R; k++) sxx += (k - c) * (k - c); sxx *= R;
        Parallel.For(0, By, by =>
        {
            for (int bx = 0; bx < Bx; bx++)
            {
                int b = by * Bx + bx; double s = 0, sx = 0, sy = 0;
                for (int j = 0; j < R; j++) for (int i = 0; i < R; i++) { float z = Z[(by * R + j) * Nx + bx * R + i]; s += z; sx += (i - c) * z; sy += (j - c) * z; }
                float a = (float)(s / (R * R)), gx = (float)(sx / sxx), gy = (float)(sy / sxx), res = 0;
                for (int j = 0; j < R; j++) for (int i = 0; i < R; i++) res = MathF.Max(res, MathF.Abs(Z[(by * R + j) * Nx + bx * R + i] - (a + gx * (i - c) + gy * (j - c))));
                Zc[b] = a; Rough[b] = res;
            }
        });
    }

    public void InitChannel(float q)
    {
        int u = (int)Math.Round(Water2.NormalDepth(_t.P, P, q) * _af / _u);
        for (int y = 0; y < Ny; y++) for (int x = 0; x < Nx; x++) if (_t.IsChannel(x, y)) { int b = BlockOf((long)y * Nx + x); if (Lvl[b] == 1) Vf[y * Nx + x] += u; else Vc[b] += u; UnitsRain += u; }
        RefreshTileMax(); CheckLevels(); RefreshTileMax();
    }

    public void Rain(Func<int, int, float> f)
    {
        var sums = new long[By];
        Parallel.For(0, By, new ParallelOptions { MaxDegreeOfParallelism = Threads }, by =>
        {
            long s = 0;
            for (int y = by * R; y < by * R + R; y++)
                for (int x = 0; x < Nx; x++)
                {
                    float d = f(x, y); if (d <= 0) continue;
                    int u = (int)Math.Round(d * _af / _u); int b = by * Bx + x / R;
                    if (Lvl[b] == 1) Vf[y * Nx + x] += u; else Vc[b] += u; s += u;
                }
            sums[by] = s;
        });
        foreach (var s in sums) UnitsRain += s;
        RefreshTileMax();
    }

    /// <summary>Marks blocks whose terrain was edited (they stay fine while the mark lasts) and rebuilds their coarse bed.</summary>
    public void MarkEdited(IEnumerable<int> fineCells) { foreach (int c in fineCells) Edited[BlockOf(c)] = 1; BuildBlockTerrain(); }

    private void RefreshTileMax()
    {
        Array.Clear(_tileMaxF); Array.Clear(_tileMaxC);
        for (int b = 0; b < Bx * By; b++)
        {
            int t = TileOfBlock(b);
            if (Lvl[b] == 0) _tileMaxC[t] = MathF.Max(_tileMaxC[t], Vc[b] * _uToDc);
            else { int x0 = (b % Bx) * R, y0 = (b / Bx) * R; for (int j = 0; j < R; j++) for (int i = 0; i < R; i++) _tileMaxF[t] = MathF.Max(_tileMaxF[t], Vf[(y0 + j) * Nx + x0 + i] * _uToDf); }
        }
    }

    public void Advance(float worldDt, float q)
    {
        _lastWorldDt = worldDt; Array.Clear(_ctlUnits);
        float hf = 0, hc = 0; foreach (var v in _tileMaxF) hf = MathF.Max(hf, v); foreach (var v in _tileMaxC) hc = MathF.Max(hc, v);
        int n = P.Substeps(worldDt, Dx, hf);
        float dtf = worldDt / n;
        float hcb = MathF.Max(hc, M.profundidad_lamina_m) * (1f + P.margen_cfl_relativo) + P.margen_cfl_m;
        float dtcCfl = P.alfa_cfl * Dc / MathF.Sqrt(P.g * hcb);
        int K = Math.Clamp((int)MathF.Floor(dtcCfl / dtf), 1, M.max_subpasos_gruesos);
        int aEff = Math.Max(1, Math.Min(P.activacion_cada_subpasos, TB * K / 2));
        int lastCoarse = 0; long cs = 0;
        var opt = new ParallelOptions { MaxDegreeOfParallelism = Threads };
        for (int k = 0; k < n; k++)
        {
            if (k % aEff == 0) BuildProcessList();
            bool coarseNow = (k + 1) % K == 0 || k == n - 1;
            float dtc = (k + 1 - lastCoarse) * dtf; if (coarseNow) lastCoarse = k + 1;
            if (Threads == 1) { for (int i = 0; i < _pcount; i++) FluxTile(_plist[i], dtf, coarseNow, dtc); for (int i = 0; i < _pcount; i++) VolumeTile(_plist[i], coarseNow); }
            else { Parallel.For(0, _pcount, opt, i => FluxTile(_plist[i], dtf, coarseNow, dtc)); Parallel.For(0, _pcount, opt, i => VolumeTile(_plist[i], coarseNow)); }
            for (int c = 0; c < _ctl.Length; c++) _ctlUnits[c] += ControlMoves(_ctl[c], coarseNow);
            AddInlet(q, dtf);
        }
        SubstepsLastStep = n; KLast = K;
        CheckLevels();
        RefreshTileMax();
        cs = CountCellUpdates() * n; CellSubstepsLastStep = cs;
    }

    private long CountCellUpdates()
    {
        long c = 0;
        for (int k = 0; k < _pcount; k++)
        {
            int t = _plist[k], tbx = t % TX, tby = t / TX;
            for (int by = tby * TB; by < Math.Min(By, tby * TB + TB); by++) for (int bx = tbx * TB; bx < Math.Min(Bx, tbx * TB + TB); bx++) c += Lvl[by * Bx + bx] == 1 ? R * R : 1;
        }
        return c;
    }

    private void AddInlet(float q, float dt)
    {
        if (q <= 0f || _inlet.Length == 0) return;
        _inCarry += (double)q * dt / _u; long u = (long)Math.Floor(_inCarry); _inCarry -= u; if (u == 0) return;
        UnitsIn += u; long each = u / _inlet.Length, extra = u % _inlet.Length;
        for (int k = 0; k < _inlet.Length; k++)
        {
            int c = _inlet[k]; int add = (int)(each + (k < extra ? 1 : 0)); int b = BlockOf(c);
            if (Lvl[b] == 1) { Vf[c] += add; int t = TileOfBlock(b); _tileMaxF[t] = MathF.Max(_tileMaxF[t], Vf[c] * _uToDf); }
            else { Vc[b] += add; int t = TileOfBlock(b); _tileMaxC[t] = MathF.Max(_tileMaxC[t], Vc[b] * _uToDc); }
        }
    }

    private long ControlMoves(int c, bool coarseNow)
    {
        long s = 0; int bc = c / R;
        for (int by = 0; by < By; by++)
        {
            int b = by * Bx + bc;
            if (bc + 1 < Bx && Lvl[b] == 0 && Lvl[b + 1] == 0) { if (coarseNow) s += Mxc[b]; }
            else for (int k = 0; k < R; k++) s += Mxf[(by * R + k) * Nx + c];
        }
        return s;
    }

    private void BuildProcessList()
    {
        int nt = TX * TY; Array.Copy(_proc, _wasProc, nt); Array.Clear(_proc, 0, nt);
        float act = P.profundidad_activa_m;
        for (int ty = 0; ty < TY; ty++) for (int tx = 0; tx < TX; tx++)
        {
            int t = ty * TX + tx;
            if (_tileMaxF[t] > act || _tileMaxC[t] > act || _forcedTile[t] == 1)
            { _proc[t] = 1; if (tx > 0) _proc[t - 1] = 1; if (tx + 1 < TX) _proc[t + 1] = 1; if (ty > 0) _proc[t - TX] = 1; if (ty + 1 < TY) _proc[t + TX] = 1; }
        }
        int n = 0;
        for (int t = 0; t < nt; t++) { if (_proc[t] == 1) _plist[n++] = t; else if (_wasProc[t] == 1) ZeroFaces(t); }
        _pcount = n;
    }

    private void ZeroFaces(int t)
    {
        int tbx = t % TX, tby = t / TX;
        for (int by = tby * TB; by < Math.Min(By, tby * TB + TB); by++)
            for (int bx = tbx * TB; bx < Math.Min(Bx, tbx * TB + TB); bx++)
            {
                int b = by * Bx + bx; Qxc[b] = Qyc[b] = Rxc[b] = Ryc[b] = 0; Mxc[b] = Myc[b] = 0;
                for (int j = 0; j < R; j++) { int r = (by * R + j) * Nx + bx * R; Array.Clear(Qxf, r, R); Array.Clear(Qyf, r, R); Array.Clear(Rxf, r, R); Array.Clear(Ryf, r, R); Array.Clear(Mxf, r, R); Array.Clear(Myf, r, R); }
            }
    }

    private bool Processed(int b) => _proc[TileOfBlock(b)] == 1;

    private void FluxTile(int t, float dtf, bool coarseNow, float dtc)
    {
        int tbx = t % TX, tby = t / TX;
        float g = P.g, n2 = P.manning_n * P.manning_n, hmin = P.profundidad_min_flujo_m;
        float toUf = (float)(Dx * dtf / _u), toUc = (float)(Dc * dtc / _u), distI = (Dx + Dc) * 0.5f;
        for (int by = tby * TB; by < Math.Min(By, tby * TB + TB); by++)
            for (int bx = tbx * TB; bx < Math.Min(Bx, tbx * TB + TB); bx++)
            {
                int b = by * Bx + bx, x0 = bx * R, y0 = by * R;
                bool hasE = bx + 1 < Bx && Processed(b + 1), hasS = by + 1 < By && Processed(b + Bx);
                int e = b + 1, s = b + Bx;
                if (Lvl[b] == 1)
                {
                    for (int j = 0; j < R; j++)
                        for (int i = 0; i < R; i++)
                        {
                            int x = x0 + i, y = y0 + j, c = y * Nx + x; int vi = Vf[c]; float zi = Z[c], di = vi * _uToDf;
                            // east face
                            if (i + 1 < R || (hasE && Lvl[e] == 1))
                                IntWater.Face(ref Qxf[c], ref Rxf[c], ref Mxf[c], zi, di, vi, Z[c + 1], Vf[c + 1] * _uToDf, Vf[c + 1], g, n2, hmin, dtf, Dx, Dx, _af, _af, toUf, 4, 4);
                            else if (hasE)
                                IntWater.Face(ref Qxf[c], ref Rxf[c], ref Mxf[c], zi, di, vi, Zc[e], Vc[e] * _uToDc, Vc[e], MathF.Max(zi, Z[c + 1]), g, n2, hmin, dtf, distI, Dx, _af, _ac, toUf, 4, 32);
                            else { Qxf[c] = 0; Rxf[c] = 0; Mxf[c] = 0; }
                            // south face
                            if (j + 1 < R || (hasS && Lvl[s] == 1))
                                IntWater.Face(ref Qyf[c], ref Ryf[c], ref Myf[c], zi, di, vi, Z[c + Nx], Vf[c + Nx] * _uToDf, Vf[c + Nx], g, n2, hmin, dtf, Dx, Dx, _af, _af, toUf, 4, 4);
                            else if (hasS)
                                IntWater.Face(ref Qyf[c], ref Ryf[c], ref Myf[c], zi, di, vi, Zc[s], Vc[s] * _uToDc, Vc[s], MathF.Max(zi, Z[c + Nx]), g, n2, hmin, dtf, distI, Dx, _af, _ac, toUf, 4, 32);
                            else { Qyf[c] = 0; Ryf[c] = 0; Myf[c] = 0; }
                        }
                }
                else
                {
                    int vb = Vc[b]; float zb = Zc[b], db = vb * _uToDc;
                    // east side
                    if (!hasE) { Qxc[b] = 0; Rxc[b] = 0; Mxc[b] = 0; for (int j = 0; j < R; j++) { int c = (y0 + j) * Nx + x0 + R - 1; Qxf[c] = 0; Rxf[c] = 0; Mxf[c] = 0; } }
                    else if (Lvl[e] == 0) { if (coarseNow) IntWater.Face(ref Qxc[b], ref Rxc[b], ref Mxc[b], zb, db, vb, Zc[e], Vc[e] * _uToDc, Vc[e], g, n2, hmin, dtc, Dc, Dc, _ac, _ac, toUc, 32, 32); }
                    else
                        for (int j = 0; j < R; j++)
                        {
                            int c = (y0 + j) * Nx + x0 + R - 1, cj = c + 1;
                            IntWater.Face(ref Qxf[c], ref Rxf[c], ref Mxf[c], zb, db, vb, Z[cj], Vf[cj] * _uToDf, Vf[cj], MathF.Max(Z[c], Z[cj]), g, n2, hmin, dtf, distI, Dx, _ac, _af, toUf, 32, 4);
                        }
                    // south side
                    if (!hasS) { Qyc[b] = 0; Ryc[b] = 0; Myc[b] = 0; for (int i = 0; i < R; i++) { int c = (y0 + R - 1) * Nx + x0 + i; Qyf[c] = 0; Ryf[c] = 0; Myf[c] = 0; } }
                    else if (Lvl[s] == 0) { if (coarseNow) IntWater.Face(ref Qyc[b], ref Ryc[b], ref Myc[b], zb, db, vb, Zc[s], Vc[s] * _uToDc, Vc[s], g, n2, hmin, dtc, Dc, Dc, _ac, _ac, toUc, 32, 32); }
                    else
                        for (int i = 0; i < R; i++)
                        {
                            int c = (y0 + R - 1) * Nx + x0 + i, cj = c + Nx;
                            IntWater.Face(ref Qyf[c], ref Ryf[c], ref Myf[c], zb, db, vb, Z[cj], Vf[cj] * _uToDf, Vf[cj], MathF.Max(Z[c], Z[cj]), g, n2, hmin, dtf, distI, Dx, _ac, _af, toUf, 32, 4);
                        }
                }
            }
    }

    private void VolumeTile(int t, bool coarseNow)
    {
        int tbx = t % TX, tby = t / TX; float mf = 0, mc = 0; long sink = 0;
        for (int by = tby * TB; by < Math.Min(By, tby * TB + TB); by++)
            for (int bx = tbx * TB; bx < Math.Min(Bx, tbx * TB + TB); bx++)
            {
                int b = by * Bx + bx, x0 = bx * R, y0 = by * R;
                if (Lvl[b] == 1)
                {
                    for (int j = 0; j < R; j++)
                        for (int i = 0; i < R; i++)
                        {
                            int x = x0 + i, y = y0 + j, c = y * Nx + x;
                            int v = Vf[c] + (x > 0 ? Mxf[c - 1] : 0) + (y > 0 ? Myf[c - Nx] : 0) - Mxf[c] - Myf[c];
                            if (x == Nx - 1 && v > 0) { sink += v; v = 0; }
                            Vf[c] = v; float d = v * _uToDf; if (d > mf) mf = d;
                        }
                }
                else
                {
                    long v = Vc[b];
                    if (bx > 0) { int w = b - 1; if (Lvl[w] == 0) { if (coarseNow) v += Mxc[w]; } else for (int j = 0; j < R; j++) v += Mxf[(y0 + j) * Nx + x0 - 1]; }
                    if (bx + 1 < Bx) { if (Lvl[b + 1] == 0) { if (coarseNow) v -= Mxc[b]; } else for (int j = 0; j < R; j++) v -= Mxf[(y0 + j) * Nx + x0 + R - 1]; }
                    if (by > 0) { int nb = b - Bx; if (Lvl[nb] == 0) { if (coarseNow) v += Myc[nb]; } else for (int i = 0; i < R; i++) v += Myf[(y0 - 1) * Nx + x0 + i]; }
                    if (by + 1 < By) { if (Lvl[b + Bx] == 0) { if (coarseNow) v -= Myc[b]; } else for (int i = 0; i < R; i++) v -= Myf[(y0 + R - 1) * Nx + x0 + i]; }
                    if (bx == Bx - 1 && v > 0) { sink += v; v = 0; }
                    Vc[b] = (int)v; float d = (float)v * _uToDc; if (d > mc) mc = d;
                }
            }
        _tileMaxF[t] = mf; _tileMaxC[t] = mc; _tileSink[t] += sink;
    }

    // ------------------------------------------------------------------ automatic refinement / coarsening
    private void CheckLevels()
    {
        int nb = Bx * By; var want = new byte[nb];
        float lam = M.profundidad_lamina_m, act = P.profundidad_activa_m;
        Parallel.For(0, By, by =>
        {
            for (int bx = 0; bx < Bx; bx++)
            {
                int b = by * Bx + bx; float maxD; bool wet;
                if (Lvl[b] == 0) { maxD = Vc[b] * _uToDc; wet = maxD > act; }
                else { maxD = 0; int x0 = bx * R, y0 = by * R; for (int j = 0; j < R; j++) for (int i = 0; i < R; i++) maxD = MathF.Max(maxD, Vf[(y0 + j) * Nx + x0 + i] * _uToDf); wet = maxD > act; }
                bool fine = Edited[b] == 1 || maxD >= lam || (wet && Rough[b] >= M.rugosidad_cauce_m);
                if (Lvl[b] == 0) want[b] = (byte)(fine ? 1 : 0);
                else if (fine) { want[b] = 1; _calm[b] = 0; }
                else { _calm[b]++; want[b] = (byte)(_calm[b] >= M.pasos_para_engrosar && maxD < lam * M.histeresis_engrosar ? 0 : 1); }
            }
        });
        var changed = new List<int>();
        for (int b = 0; b < nb; b++) if (want[b] != Lvl[b]) changed.Add(b);
        if (changed.Count == 0) return;
        // faces touching a changed block: (owner, dir) with dir 0 = east, 1 = south; read with the old levels
        var faces = new SortedDictionary<long, float[]>();
        foreach (int b in changed)
        {
            int bx = b % Bx, by = b / Bx;
            if (bx + 1 < Bx) faces[(long)b * 2] = null!; if (bx > 0) faces[(long)(b - 1) * 2] = null!;
            if (by + 1 < By) faces[(long)b * 2 + 1] = null!; if (by > 0) faces[(long)(b - Bx) * 2 + 1] = null!;
        }
        foreach (var key in faces.Keys.ToList()) faces[key] = ReadFace((int)(key / 2), (int)(key % 2));
        foreach (int b in changed)
        {
            if (want[b] == 1) { Refine(b); Refined++; } else { Coarsen(b); Coarsened++; }
            Lvl[b] = want[b]; _calm[b] = 0; ZeroInterior(b);
        }
        foreach (var kv in faces) WriteFace((int)(kv.Key / 2), (int)(kv.Key % 2), kv.Value);
    }

    private float[] ReadFace(int o, int dir)
    {
        int nbk = dir == 0 ? o + 1 : o + Bx; var q = new float[R];
        int x0 = (o % Bx) * R, y0 = (o / Bx) * R;
        if (Lvl[o] == 0 && Lvl[nbk] == 0) { float v = dir == 0 ? Qxc[o] : Qyc[o]; for (int k = 0; k < R; k++) q[k] = v; }
        else for (int k = 0; k < R; k++) q[k] = dir == 0 ? Qxf[(y0 + k) * Nx + x0 + R - 1] : Qyf[(y0 + R - 1) * Nx + x0 + k];
        return q;
    }

    private void WriteFace(int o, int dir, float[] q)
    {
        int nbk = dir == 0 ? o + 1 : o + Bx; int x0 = (o % Bx) * R, y0 = (o / Bx) * R;
        bool coarse = Lvl[o] == 0 && Lvl[nbk] == 0;
        float mean = 0; foreach (var v in q) mean += v; mean /= R;
        if (dir == 0) { Qxc[o] = coarse ? mean : 0; Rxc[o] = 0; Mxc[o] = 0; }
        else { Qyc[o] = coarse ? mean : 0; Ryc[o] = 0; Myc[o] = 0; }
        for (int k = 0; k < R; k++)
        {
            int c = dir == 0 ? (y0 + k) * Nx + x0 + R - 1 : (y0 + R - 1) * Nx + x0 + k;
            if (dir == 0) { Qxf[c] = coarse ? 0 : q[k]; Rxf[c] = 0; Mxf[c] = 0; } else { Qyf[c] = coarse ? 0 : q[k]; Ryf[c] = 0; Myf[c] = 0; }
        }
    }

    private void ZeroInterior(int b)
    {
        int x0 = (b % Bx) * R, y0 = (b / Bx) * R;
        for (int j = 0; j < R; j++) for (int i = 0; i < R; i++)
        {
            int c = (y0 + j) * Nx + x0 + i;
            if (i + 1 < R) { Qxf[c] = 0; Rxf[c] = 0; Mxf[c] = 0; }
            if (j + 1 < R) { Qyf[c] = 0; Ryf[c] = 0; Myf[c] = 0; }
        }
    }

    private void Coarsen(int b)
    {
        int x0 = (b % Bx) * R, y0 = (b / Bx) * R; long s = 0;
        for (int j = 0; j < R; j++) for (int i = 0; i < R; i++) { int c = (y0 + j) * Nx + x0 + i; s += Vf[c]; Vf[c] = 0; }
        Vc[b] = (int)s;
    }

    /// <summary>Distributes the block units over its fine cells by a level fill, with the integer remainder to the lowest cells (exact).</summary>
    private void Refine(int b)
    {
        int x0 = (b % Bx) * R, y0 = (b / Bx) * R; int U = Vc[b]; Vc[b] = 0;
        Span<int> cells = stackalloc int[R * R];
        for (int j = 0; j < R; j++) for (int i = 0; i < R; i++) cells[j * R + i] = (y0 + j) * Nx + x0 + i;
        if (U <= 0) return;
        var order = cells.ToArray(); Array.Sort(order, (p, q) => Z[p] != Z[q] ? Z[p].CompareTo(Z[q]) : p.CompareTo(q));
        double level = FillLevel(order, U); long given = 0; int m = 0;
        foreach (int c in order) { double d = level - Z[c]; if (d <= 0) break; int u = (int)Math.Floor(d * _af / _u); Vf[c] = u; given += u; m++; }
        long rest = U - given; if (m == 0) m = 1;
        for (int k = 0; rest > 0; k = (k + 1) % m) { Vf[order[k]]++; rest--; }
    }

    private double FillLevel(int[] sortedCells, long units)
    {
        double vol = units * _u / _af, sum = 0; int n = sortedCells.Length;
        for (int m = 1; m <= n; m++)
        {
            sum += Z[sortedCells[m - 1]];
            double level = (vol + sum) / m;
            if (m == n || level <= Z[sortedCells[m]]) return level;
        }
        return Z[sortedCells[n - 1]];
    }

    // ------------------------------------------------------------------ read-outs
    public long UnitsOut() { long s = 0; foreach (var v in _tileSink) s += v; return s; }
    public long UnitsStored() { long s = 0; foreach (var v in Vf) s += v; foreach (var v in Vc) s += v; return s; }
    public long Imbalance() => UnitsIn + UnitsRain - UnitsOut() - UnitsStored();
    public double QAt(int k) => _ctlUnits[k] * _u / _lastWorldDt;
    public double TotalVolumeM3() => UnitsStored() * _u;

    public float DepthAt(int x, int y)
    {
        int b = (y / R) * Bx + x / R;
        if (Lvl[b] == 1) return Vf[y * Nx + x] * _uToDf;
        if (Vc[b] <= 0) return 0f;
        int x0 = (b % Bx) * R, y0 = (b / Bx) * R; var cells = new int[R * R];
        for (int j = 0; j < R; j++) for (int i = 0; i < R; i++) cells[j * R + i] = (y0 + j) * Nx + x0 + i;
        Array.Sort(cells, (p, q) => Z[p] != Z[q] ? Z[p].CompareTo(Z[q]) : p.CompareTo(q));
        return (float)Math.Max(0, FillLevel(cells, Vc[b]) - Z[y * Nx + x]);
    }

    public int FineBlocks() { int n = 0; foreach (var l in Lvl) n += l; return n; }
    public ulong Hash() => Water2.Fnv(Water2.Fnv(Water2.Fnv(Water2.Fnv(Water2.Fnv(Water2.Fnv(Water2.Fnv(Water2.FnvSeed, Vf), Vc), Qxf), Qyf), Qxc), Qyc), Lvl);
    public string Info() => $"substeps_last={SubstepsLastStep} K={KLast} fine_blocks={FineBlocks():N0}/{Bx * By:N0} cell_updates_last_step={CellSubstepsLastStep:N0} active_tiles={_pcount} refined={Refined} coarsened={Coarsened} imbalance_units={Imbalance()}";
}
