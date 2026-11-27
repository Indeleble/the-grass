// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿qué método de agua único cabe a todas las velocidades? / Fecha: 2026-11-27
namespace SpikeAgua;

/// <summary>
/// Part C: the explicit local-inertial water of <see cref="Water"/> with the stored quantity as an integer number of water units
/// per cell (TR-agua-007, «cantidades discretas»). Each face moves a whole number of units per substep, with a fractional carry per
/// face so no volume is lost on average; the donor cap is an integer quarter of its units. The sum of units is therefore conserved
/// exactly (long arithmetic), independent of thread count. The momentum state stays float32 (not a conserved quantity).
/// </summary>
public sealed class WaterInt
{
    public readonly int Nx, Ny, TilesX, TilesY, T;
    public readonly float Dx;
    public readonly float[] Z, Qx, Qy, Rx, Ry;
    public readonly int[] V, Mx, My;
    public readonly AguaParams A;
    public int Threads;
    private readonly double _unitM3, _area;
    private readonly float[] _tileMax;
    private readonly byte[] _inP, _wasInP;
    private readonly long[] _tileSink;
    private readonly int[] _plist;
    private int _pcount;
    private readonly List<int> _inlet = new();
    private readonly HashSet<int> _forcedTiles = new();
    private byte[]? _outMask;
    private double _inCarry;
    public long UnitsIn, UnitsRain;
    public float MaxDepth;
    public long CellsProcessedLastTick, SubstepsTotal;

    public WaterInt(int nx, int ny, float cell, float[] z, AguaParams a, int threads)
    {
        A = a; Nx = nx; Ny = ny; Dx = cell; Z = z; Threads = threads <= 0 ? Environment.ProcessorCount : threads;
        _unitM3 = a.unidad_agua_l * 1e-3; _area = (double)cell * cell;
        T = a.tamano_trozo; TilesX = (Nx + T - 1) / T; TilesY = (Ny + T - 1) / T;
        long n = (long)Nx * Ny;
        V = new int[n]; Mx = new int[n]; My = new int[n]; Qx = new float[n]; Qy = new float[n]; Rx = new float[n]; Ry = new float[n];
        int nt = TilesX * TilesY;
        _tileMax = new float[nt]; _inP = new byte[nt]; _wasInP = new byte[nt]; _tileSink = new long[nt]; _plist = new int[nt];
        MaxDepth = a.profundidad_activa_m;
    }

    public void SetInlet(IEnumerable<int> cells)
    {
        _inlet.Clear(); _inlet.AddRange(cells);
        foreach (int c in _inlet) _forcedTiles.Add((c / Nx / T) * TilesX + (c % Nx) / T);
    }
    public void SetOutletColumn(int x) { _outMask ??= new byte[(long)Nx * Ny]; for (int y = 0; y < Ny; y++) _outMask[(long)y * Nx + x] = 1; }

    public float DepthOf(long i) => (float)(V[i] * _unitM3 / _area);
    public long UnitsOut() { long s = 0; foreach (var v in _tileSink) s += v; return s; }
    public long UnitsStored() { long s = 0; for (long i = 0; i < V.LongLength; i++) s += V[i]; return s; }
    /// <summary>Exact balance in units: in + rain − out − stored (must be 0).</summary>
    public long Imbalance() => UnitsIn + UnitsRain - UnitsOut() - UnitsStored();

    public void SetUnits(long i, int units)
    {
        V[i] = units; int t = (int)((i / Nx / T) * TilesX + (i % Nx) / T);
        float d = DepthOf(i); if (d > _tileMax[t]) _tileMax[t] = d;
    }

    public void AddUnitsFn(Func<int, int, int> f)
    {
        long added = 0; var tl = new long[TilesX * TilesY];
        Parallel.For(0, TilesY, new ParallelOptions { MaxDegreeOfParallelism = Threads }, ty =>
        {
            for (int tx = 0; tx < TilesX; tx++)
            {
                int t = ty * TilesX + tx; int x0 = tx * T, y0 = ty * T, x1 = Math.Min(x0 + T, Nx), y1 = Math.Min(y0 + T, Ny);
                float mx = _tileMax[t]; long sum = 0;
                for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++)
                { int u = f(x, y); if (u <= 0) continue; long i = (long)y * Nx + x; V[i] += u; sum += u; float d = DepthOf(i); if (d > mx) mx = d; }
                _tileMax[t] = mx; tl[t] = sum;
            }
        });
        foreach (var s in tl) added += s;
        UnitsRain += added;
        MaxDepth = 0; foreach (var m in _tileMax) if (m > MaxDepth) MaxDepth = m;
    }

    public float ChooseDt()
    {
        float h = MathF.Max(MaxDepth, 0.02f);
        return Math.Clamp(A.alfa_cfl * Dx / MathF.Sqrt(A.g * h), A.dt_min_s, A.dt_max_s);
    }

    public int Advance(float seconds, float inflowM3s)
    {
        float t = 0; int n = 0;
        while (t < seconds - 1e-4f) { float dt = MathF.Min(ChooseDt(), seconds - t); Step(dt, inflowM3s); t += dt; n++; }
        SubstepsTotal += n; return n;
    }

    public void Step(float dt, float inflowM3s)
    {
        BuildProcessList();
        var opt = new ParallelOptions { MaxDegreeOfParallelism = Threads };
        if (Threads == 1) { for (int k = 0; k < _pcount; k++) FluxTile(_plist[k], dt); for (int k = 0; k < _pcount; k++) VolumeTile(_plist[k]); }
        else { Parallel.For(0, _pcount, opt, k => FluxTile(_plist[k], dt)); Parallel.For(0, _pcount, opt, k => VolumeTile(_plist[k])); }
        if (inflowM3s > 0f && _inlet.Count > 0)
        {
            // whole units per substep with a carry; remainder units go to the first cells of the list (fixed order)
            _inCarry += (double)inflowM3s * dt / _unitM3;
            long u = (long)Math.Floor(_inCarry); _inCarry -= u; UnitsIn += u;
            long each = u / _inlet.Count, extra = u % _inlet.Count;
            for (int k = 0; k < _inlet.Count; k++)
            { int c = _inlet[k]; V[c] += (int)(each + (k < extra ? 1 : 0)); int tt = (c / Nx / T) * TilesX + (c % Nx) / T; float d = DepthOf(c); if (d > _tileMax[tt]) _tileMax[tt] = d; }
        }
        float m = 0; for (int k = 0; k < _pcount; k++) { float v = _tileMax[_plist[k]]; if (v > m) m = v; }
        MaxDepth = MathF.Max(m, A.profundidad_activa_m);
    }

    private void BuildProcessList()
    {
        int nt = TilesX * TilesY;
        Array.Copy(_inP, _wasInP, nt); Array.Clear(_inP, 0, nt);
        for (int ty = 0; ty < TilesY; ty++) for (int tx = 0; tx < TilesX; tx++)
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
            int tx = t % TilesX, ty = t / TilesX; int x0 = tx * T, y0 = ty * T, x1 = Math.Min(x0 + T, Nx), y1 = Math.Min(y0 + T, Ny);
            if (_inP[t] == 1) { _plist[n++] = t; cells += (long)(x1 - x0) * (y1 - y0); }
            else if (_wasInP[t] == 1)
                for (int y = y0; y < y1; y++) { long r = (long)y * Nx; Array.Clear(Qx, (int)r + x0, x1 - x0); Array.Clear(Qy, (int)r + x0, x1 - x0); Array.Clear(Mx, (int)r + x0, x1 - x0); Array.Clear(My, (int)r + x0, x1 - x0); }
        }
        _pcount = n; CellsProcessedLastTick = cells;
    }

    private void FluxTile(int t, float dt)
    {
        int tx = t % TilesX, ty = t / TilesX; int x0 = tx * T, y0 = ty * T, x1 = Math.Min(x0 + T, Nx), y1 = Math.Min(y0 + T, Ny);
        float g = A.g, n2 = A.manning_n * A.manning_n, hmin = A.profundidad_min_flujo_m, dx = Dx;
        bool eastOk = tx + 1 >= TilesX || _inP[t + 1] == 1, southOk = ty + 1 >= TilesY || _inP[t + TilesX] == 1;
        float toUnits = (float)(dx * dt / _unitM3);
        for (int y = y0; y < y1; y++)
        {
            long r = (long)y * Nx;
            for (int x = x0; x < x1; x++)
            {
                long i = r + x; float zi = Z[i], di = DepthOf(i), ei = zi + di;
                if (x + 1 < Nx && (x + 1 < x1 || eastOk)) Face(ref Qx[i], ref Rx[i], ref Mx[i], zi, di, ei, Z[i + 1], V[i], V[i + 1], DepthOf(i + 1), g, n2, hmin, dt, dx, toUnits);
                else { Qx[i] = 0f; Mx[i] = 0; Rx[i] = 0f; }
                if (y + 1 < Ny && (y + 1 < y1 || southOk)) Face(ref Qy[i], ref Ry[i], ref My[i], zi, di, ei, Z[i + Nx], V[i], V[i + Nx], DepthOf(i + Nx), g, n2, hmin, dt, dx, toUnits);
                else { Qy[i] = 0f; My[i] = 0; Ry[i] = 0f; }
            }
        }
    }

    private static void Face(ref float q, ref float rem, ref int mv, float zi, float di, float ei, float zj, int vi, int vj, float dj, float g, float n2, float hmin, float dt, float dx, float toUnits)
    {
        float ej = zj + dj;
        float hf = MathF.Max(ei, ej) - MathF.Max(zi, zj);
        if (hf <= hmin) { q = 0f; mv = 0; rem = 0f; return; }
        float slope = (ej - ei) / dx;
        float fr = 1f + g * dt * n2 * MathF.Abs(q) / (hf * hf * MathF.Cbrt(hf));
        float qn = (q - g * hf * dt * slope) / fr;
        float donorD = qn > 0f ? di : dj;
        float cap = donorD * dx / (4f * dt);
        if (qn > cap) qn = cap; else if (qn < -cap) qn = -cap;
        q = qn;
        float tot = rem + qn * toUnits;
        int m = (int)MathF.Truncate(tot);
        int capU = (qn > 0f ? vi : vj) / 4; // integer quarter of the donor units: the four faces of a cell can never take more than it holds
        if (m > capU) { m = capU; rem = 0f; } else if (m < -capU) { m = -capU; rem = 0f; } else rem = tot - m;
        mv = m;
    }

    private void VolumeTile(int t)
    {
        int tx = t % TilesX, ty = t / TilesX; int x0 = tx * T, y0 = ty * T, x1 = Math.Min(x0 + T, Nx), y1 = Math.Min(y0 + T, Ny);
        float mx = 0f; long sink = 0; var om = _outMask;
        for (int y = y0; y < y1; y++)
        {
            long r = (long)y * Nx;
            for (int x = x0; x < x1; x++)
            {
                long i = r + x;
                int v = V[i] + (x > 0 ? Mx[i - 1] : 0) + (y > 0 ? My[i - Nx] : 0) - Mx[i] - My[i];
                if (om != null && om[i] == 1 && v > 0) { sink += v; v = 0; }
                V[i] = v; float d = DepthOf(i); if (d > mx) mx = d;
            }
        }
        _tileMax[t] = mx; _tileSink[t] += sink;
    }

    public ulong Hash()
    {
        ulong h = 14695981039346656037UL;
        for (long i = 0; i < V.LongLength; i++)
        {
            h = (h ^ (uint)V[i]) * 1099511628211UL;
            h = (h ^ BitConverter.SingleToUInt32Bits(Qx[i])) * 1099511628211UL;
            h = (h ^ BitConverter.SingleToUInt32Bits(Qy[i])) * 1099511628211UL;
        }
        return h;
    }
}
