// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿qué método de agua único cabe a todas las velocidades? / Fecha: 2026-11-27
namespace SpikeAgua;

/// <summary>
/// Explicit local-inertial shallow water (de Almeida and Bates 2012) on a generic grid: per-face discharge, tile-based sparse
/// activation, deterministic gather update. Copied from the first spike and generalised (grid from raw arrays, inlet and outlet
/// lists, control columns, volume injection) so it can serve as reference, as candidate 2 and as the 2D patch of candidate 1.
/// </summary>
public sealed class Water
{
    public readonly int Nx, Ny, TilesX, TilesY, T;
    public readonly float Dx;
    public readonly float[] Z, D, Qx, Qy;
    public readonly AguaParams A;
    public int Threads;
    public bool Sparse = true;

    private readonly float[] _tileMax;
    private readonly byte[] _inP, _wasInP;
    private readonly double[] _tileSink;
    private readonly int[] _plist;
    private int _pcount;
    private readonly List<int> _inlet = new();
    private readonly HashSet<int> _forcedTiles = new();
    private byte[]? _outMask;
    private int[] _ctl = Array.Empty<int>();
    private double[] _ctlAcc = Array.Empty<double>();
    public double VolumeIn;
    public float MaxDepth;
    public long CellsProcessedLastTick;
    public int ActiveTilesLastTick;
    public long SubstepsTotal;

    public Water(int nx, int ny, float cell, float[] z, AguaParams a, int threads)
    {
        A = a; Nx = nx; Ny = ny; Dx = cell; Z = z; Threads = threads <= 0 ? Environment.ProcessorCount : threads;
        T = a.tamano_trozo;
        TilesX = (Nx + T - 1) / T; TilesY = (Ny + T - 1) / T;
        long n = (long)Nx * Ny;
        D = new float[n]; Qx = new float[n]; Qy = new float[n];
        int nt = TilesX * TilesY;
        _tileMax = new float[nt]; _inP = new byte[nt]; _wasInP = new byte[nt]; _tileSink = new double[nt];
        _plist = new int[nt];
        MaxDepth = a.profundidad_activa_m;
    }

    public void SetInlet(IEnumerable<int> cells)
    {
        _inlet.Clear(); _inlet.AddRange(cells);
        foreach (int c in _inlet) _forcedTiles.Add((c / Nx / T) * TilesX + (c % Nx) / T);
    }

    public void SetOutletColumn(int x)
    {
        _outMask ??= new byte[(long)Nx * Ny];
        for (int y = 0; y < Ny; y++) _outMask[(long)y * Nx + x] = 1;
    }

    public void SetOutletCells(IEnumerable<int> cells)
    {
        _outMask ??= new byte[(long)Nx * Ny];
        foreach (int c in cells) _outMask[c] = 1;
    }

    public void SetControlColumns(int[] cols) { _ctl = cols; _ctlAcc = new double[cols.Length]; }
    public double ControlQ(int k, double seconds) => _ctlAcc[k] / seconds;
    public void ResetControl() { Array.Clear(_ctlAcc); }

    public double VolumeOut() { double s = 0; foreach (var v in _tileSink) s += v; return s; }

    public double TotalVolume()
    {
        double s = 0;
        for (long i = 0; i < D.LongLength; i++) s += D[i];
        return s * (double)Dx * Dx;
    }

    public void SetDepth(long i, float d)
    {
        D[i] = d;
        int t = (int)((i / Nx / T) * TilesX + (i % Nx) / T);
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
                for (int y = y0; y < y1; y++)
                    for (int x = x0; x < x1; x++)
                    {
                        float v = f(x, y);
                        if (v <= 0f) continue;
                        long i = (long)y * Nx + x; D[i] += v; if (D[i] > mx) mx = D[i];
                    }
                _tileMax[t] = mx;
            }
        });
        double s = 0; for (long i = 0; i < D.LongLength; i++) s += D[i];
        MaxDepth = 0; foreach (var m in _tileMax) if (m > MaxDepth) MaxDepth = m;
    }

    public float ChooseDt()
    {
        float h = MathF.Max(MaxDepth, 0.02f);
        float dt = A.alfa_cfl * Dx / MathF.Sqrt(A.g * h);
        return Math.Clamp(dt, A.dt_min_s, A.dt_max_s);
    }

    /// <summary>Advance <paramref name="seconds"/> of world time with CFL substeps; returns the number of substeps.</summary>
    public int Advance(float seconds, float inflowM3s)
    {
        float t = 0; int n = 0;
        while (t < seconds - 1e-4f)
        {
            float dt = MathF.Min(ChooseDt(), seconds - t);
            Step(dt, inflowM3s); t += dt; n++;
        }
        SubstepsTotal += n;
        return n;
    }

    public void Step(float dt, float inflowM3s)
    {
        BuildProcessList();
        var opt = new ParallelOptions { MaxDegreeOfParallelism = Threads };
        if (Threads == 1) { for (int k = 0; k < _pcount; k++) FluxTile(_plist[k], dt); for (int k = 0; k < _pcount; k++) DepthTile(_plist[k], dt); }
        else
        {
            Parallel.For(0, _pcount, opt, k => FluxTile(_plist[k], dt));
            Parallel.For(0, _pcount, opt, k => DepthTile(_plist[k], dt));
        }
        for (int k = 0; k < _ctl.Length; k++)
        {
            double s = 0; int x = _ctl[k];
            for (int y = 0; y < Ny; y++) s += Qx[(long)y * Nx + x];
            _ctlAcc[k] += s * Dx * dt;
        }
        if (inflowM3s > 0 && _inlet.Count > 0)
        {
            float add = inflowM3s * dt / (_inlet.Count * Dx * Dx);
            foreach (int c in _inlet) { D[c] += add; int t = (c / Nx / T) * TilesX + (c % Nx) / T; if (D[c] > _tileMax[t]) _tileMax[t] = D[c]; }
            VolumeIn += (double)inflowM3s * dt;
        }
        float m = 0;
        for (int k = 0; k < _pcount; k++) { float v = _tileMax[_plist[k]]; if (v > m) m = v; }
        MaxDepth = MathF.Max(m, A.profundidad_activa_m);
    }

    private void BuildProcessList()
    {
        int nt = TilesX * TilesY;
        Array.Copy(_inP, _wasInP, nt);
        if (!Sparse)
        {
            for (int t = 0; t < nt; t++) { _inP[t] = 1; _plist[t] = t; }
            _pcount = nt; ActiveTilesLastTick = nt; CellsProcessedLastTick = (long)Nx * Ny;
            return;
        }
        Array.Clear(_inP, 0, nt);
        int active = 0;
        for (int ty = 0; ty < TilesY; ty++)
            for (int tx = 0; tx < TilesX; tx++)
            {
                int t = ty * TilesX + tx;
                if (_tileMax[t] > A.profundidad_activa_m || _forcedTiles.Contains(t))
                {
                    active++;
                    _inP[t] = 1;
                    if (tx > 0) _inP[t - 1] = 1;
                    if (tx + 1 < TilesX) _inP[t + 1] = 1;
                    if (ty > 0) _inP[t - TilesX] = 1;
                    if (ty + 1 < TilesY) _inP[t + TilesX] = 1;
                }
            }
        int n = 0; long cells = 0;
        for (int t = 0; t < nt; t++)
        {
            if (_inP[t] == 1) { _plist[n++] = t; cells += TileCells(t); }
            else if (_wasInP[t] == 1) ZeroFaces(t);
        }
        _pcount = n; ActiveTilesLastTick = active; CellsProcessedLastTick = cells;
    }

    private long TileCells(int t)
    {
        int tx = t % TilesX, ty = t / TilesX;
        return (long)Math.Min(T, Nx - tx * T) * Math.Min(T, Ny - ty * T);
    }

    private void ZeroFaces(int t)
    {
        int tx = t % TilesX, ty = t / TilesX;
        int x0 = tx * T, y0 = ty * T, x1 = Math.Min(x0 + T, Nx), y1 = Math.Min(y0 + T, Ny);
        for (int y = y0; y < y1; y++)
        {
            long r = (long)y * Nx;
            Array.Clear(Qx, (int)r + x0, x1 - x0);
            Array.Clear(Qy, (int)r + x0, x1 - x0);
        }
    }

    private void FluxTile(int t, float dt)
    {
        int tx = t % TilesX, ty = t / TilesX;
        int x0 = tx * T, y0 = ty * T, x1 = Math.Min(x0 + T, Nx), y1 = Math.Min(y0 + T, Ny);
        float g = A.g, n2 = A.manning_n * A.manning_n, hmin = A.profundidad_min_flujo_m, dx = Dx;
        bool eastOk = tx + 1 >= TilesX || _inP[t + 1] == 1;
        bool southOk = ty + 1 >= TilesY || _inP[t + TilesX] == 1;
        for (int y = y0; y < y1; y++)
        {
            long r = (long)y * Nx;
            for (int x = x0; x < x1; x++)
            {
                long i = r + x;
                float zi = Z[i], di = D[i], ei = zi + di;
                if (x + 1 < Nx && (x + 1 < x1 || eastOk))
                    Qx[i] = Face(Qx[i], zi, di, ei, Z[i + 1], D[i + 1], g, n2, hmin, dt, dx);
                else Qx[i] = 0f;
                if (y + 1 < Ny && (y + 1 < y1 || southOk))
                    Qy[i] = Face(Qy[i], zi, di, ei, Z[i + Nx], D[i + Nx], g, n2, hmin, dt, dx);
                else Qy[i] = 0f;
            }
        }
    }

    private static float Face(float q, float zi, float di, float ei, float zj, float dj, float g, float n2, float hmin, float dt, float dx)
    {
        float ej = zj + dj;
        float hf = MathF.Max(ei, ej) - MathF.Max(zi, zj);
        if (hf <= hmin) return 0f;
        float slope = (ej - ei) / dx;
        float fr = 1f + g * dt * n2 * MathF.Abs(q) / (hf * hf * MathF.Cbrt(hf));
        float qn = (q - g * hf * dt * slope) / fr;
        float donor = qn > 0f ? di : dj;
        float cap = donor * dx / (4f * dt);
        if (qn > cap) qn = cap; else if (qn < -cap) qn = -cap;
        return qn;
    }

    private void DepthTile(int t, float dt)
    {
        int tx = t % TilesX, ty = t / TilesX;
        int x0 = tx * T, y0 = ty * T, x1 = Math.Min(x0 + T, Nx), y1 = Math.Min(y0 + T, Ny);
        float k = dt / Dx, mx = 0f;
        double sink = 0;
        var om = _outMask;
        for (int y = y0; y < y1; y++)
        {
            long r = (long)y * Nx;
            for (int x = x0; x < x1; x++)
            {
                long i = r + x;
                float inflow = (x > 0 ? Qx[i - 1] : 0f) + (y > 0 ? Qy[i - Nx] : 0f);
                float outflow = Qx[i] + Qy[i];
                float d = D[i] + k * (inflow - outflow);
                if (d < 0f) d = 0f;
                if (om != null && om[i] == 1 && d > 0f) { sink += d; d = 0f; }
                D[i] = d;
                if (d > mx) mx = d;
            }
        }
        _tileMax[t] = mx;
        _tileSink[t] += sink * (double)Dx * Dx;
    }

    public ulong Hash()
    {
        ulong h = 14695981039346656037UL;
        for (long i = 0; i < D.LongLength; i++)
        {
            h = (h ^ BitConverter.SingleToUInt32Bits(D[i])) * 1099511628211UL;
            h = (h ^ BitConverter.SingleToUInt32Bits(Qx[i])) * 1099511628211UL;
            h = (h ^ BitConverter.SingleToUInt32Bits(Qy[i])) * 1099511628211UL;
        }
        return h;
    }
}
