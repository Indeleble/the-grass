// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿pueden terreno, agua y caminos funcionar juntos? / Fecha: 2026-11-27
using System.Numerics;

namespace Spike;

/// <summary>
/// Local-inertial shallow water (de Almeida and Bates 2012) on a single grid, with per-face discharge,
/// tile-based sparse activation and a deterministic gather update (no cross-thread float sums).
/// </summary>
public sealed class Water
{
    public readonly int Nx, Ny, TilesX, TilesY, T;
    public readonly float Dx;
    public readonly float[] Z, D, Qx, Qy;
    public readonly AguaParams A;
    public readonly int Threads;
    public bool Sparse = true;

    private readonly float[] _tileMax;
    private readonly byte[] _inP;      // tile is processed this tick
    private readonly byte[] _wasInP;   // tile was processed last tick
    private readonly double[] _tileSink; // volume that left through outlet or infiltration, per tile
    private int[] _plist = Array.Empty<int>();
    private int _pcount;
    private readonly List<int> _inletCells = new();
    private readonly List<int> _outletCells = new();
    private readonly HashSet<int> _forcedTiles = new();
    public double VolumeIn;          // ledger, double precision
    public double InfiltrationMps;   // m/s, optional sink
    public float MaxDepth;
    public long CellsProcessedLastTick;
    public int ActiveTilesLastTick;

    public Water(Terrain t, AguaParams a, int threads, float initialMaxDepth = 0.01f)
    {
        A = a; Nx = t.Nx; Ny = t.Ny; Dx = t.Cell; Z = t.Z; Threads = threads <= 0 ? Environment.ProcessorCount : threads;
        T = a.tamano_trozo;
        TilesX = (Nx + T - 1) / T; TilesY = (Ny + T - 1) / T;
        long n = (long)Nx * Ny;
        D = new float[n]; Qx = new float[n]; Qy = new float[n];
        int nt = TilesX * TilesY;
        _tileMax = new float[nt]; _inP = new byte[nt]; _wasInP = new byte[nt]; _tileSink = new double[nt];
        _plist = new int[nt];
        MaxDepth = initialMaxDepth;
        // Inlet: channel cells of column 0. Outlet: channel cells of last column.
        for (int y = 0; y < Ny; y++)
        {
            if (t.IsChannel(0, y)) { _inletCells.Add(y * Nx); _forcedTiles.Add((y / T) * TilesX); }
            if (t.IsChannel(Nx - 1, y)) { _outletCells.Add(y * Nx + Nx - 1); _forcedTiles.Add((y / T) * TilesX + TilesX - 1); }
        }
        _outletSet = new HashSet<int>(_outletCells);
    }

    public IReadOnlyList<int> InletCells => _inletCells;
    public IReadOnlyList<int> OutletCells => _outletCells;
    public bool TileActive(int tile) => _tileMax[tile] > A.profundidad_activa_m;
    public int InletCount => _inletCells.Count;
    public int OutletCount => _outletCells.Count;
    public void FinishSetup() => _outletSet = new HashSet<int>(_outletCells);
    public double VolumeOut() { double s = 0; foreach (var v in _tileSink) s += v; return s; }

    public double TotalVolume()
    {
        double s = 0;
        double a = (double)Dx * Dx;
        for (long i = 0; i < D.LongLength; i++) s += D[i];
        return s * a;
    }

    public void AddUniformDepth(float meters)
    {
        Parallel.For(0, TilesY, new ParallelOptions { MaxDegreeOfParallelism = Threads }, ty =>
        {
            for (int tx = 0; tx < TilesX; tx++)
            {
                int t = ty * TilesX + tx;
                ForCells(tx, ty, (i) => D[i] += meters);
                _tileMax[t] += meters;
            }
        });
        VolumeIn += (double)meters * Nx * Ny * Dx * Dx;
        RefreshMax();
    }

    private void ForCells(int tx, int ty, Action<long> f)
    {
        int x0 = tx * T, y0 = ty * T, x1 = Math.Min(x0 + T, Nx), y1 = Math.Min(y0 + T, Ny);
        for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) f((long)y * Nx + x);
    }

    private void RefreshMax()
    {
        float m = 0; for (int t = 0; t < _tileMax.Length; t++) if (_tileMax[t] > m) m = _tileMax[t];
        MaxDepth = m;
    }

    public float ChooseDt()
    {
        float h = MathF.Max(MaxDepth, 0.02f);
        float dt = A.alfa_cfl * Dx / MathF.Sqrt(A.g * h);
        return Math.Clamp(dt, A.dt_min_s, A.dt_max_s);
    }

    /// <summary>One substep. inflowM3s is added over the inlet cells.</summary>
    public void Step(float dt, float inflowM3s)
    {
        BuildProcessList();
        var opt = new ParallelOptions { MaxDegreeOfParallelism = Threads };
        Parallel.For(0, _pcount, opt, k => FluxTile(_plist[k], dt));
        Parallel.For(0, _pcount, opt, k => DepthTile(_plist[k], dt));
        if (inflowM3s > 0 && _inletCells.Count > 0)
        {
            float add = inflowM3s * dt / (_inletCells.Count * Dx * Dx);
            foreach (int c in _inletCells) { D[c] += add; int t = (c / Nx / T) * TilesX + (c % Nx) / T; if (D[c] > _tileMax[t]) _tileMax[t] = D[c]; }
            VolumeIn += (double)inflowM3s * dt;
        }
        float m = 0;
        for (int k = 0; k < _pcount; k++) { float v = _tileMax[_plist[k]]; if (v > m) m = v; }
        MaxDepth = Sparse ? m : m; // dormant tiles hold less than the activation threshold
        if (MaxDepth < A.profundidad_activa_m) MaxDepth = A.profundidad_activa_m;
    }

    private void BuildProcessList()
    {
        int nt = TilesX * TilesY;
        Array.Copy(_inP, _wasInP, nt);
        if (!Sparse)
        {
            for (int t = 0; t < nt; t++) { _inP[t] = 1; _plist[t] = t; }
            _pcount = nt; ActiveTilesLastTick = nt;
            CellsProcessedLastTick = (long)Nx * Ny;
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
            else if (_wasInP[t] == 1) ZeroFaces(t); // leaving: no stale flux may remain
        }
        _pcount = n; ActiveTilesLastTick = active; CellsProcessedLastTick = cells;
    }

    private long TileCells(int t)
    {
        int tx = t % TilesX, ty = t / TilesX;
        return (long)(Math.Min(T, Nx - tx * T)) * Math.Min(T, Ny - ty * T);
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
        // never move more than a quarter of the donor cell volume through one face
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
        double sink = 0; double cellA = (double)Dx * Dx;
        float inf = (float)(InfiltrationMps * dt);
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
                if (inf > 0f && d > 0f) { float l = MathF.Min(d, inf); d -= l; sink += l; }
                if (x == Nx - 1 && d > 0f && IsOutlet(i)) { sink += d; d = 0f; }
                D[i] = d;
                if (d > mx) mx = d;
            }
        }
        _tileMax[t] = mx;
        _tileSink[t] += sink * cellA;
    }

    private bool IsOutlet(long i) => _outletSet.Contains((int)i);
    private HashSet<int> _outletSet = new();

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
