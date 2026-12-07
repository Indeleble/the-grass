// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-6b ¿cumplen D3, D6, D7, D8, D11 y D12 de ADR-0014 los criterios 3 a 6 y el reparto 2+1+1? / Fecha: 2026-12-06
// Sectors, regions (connected components inside a sector), region graph and global components, updated per edited sector.
// SP-6b: canonical seed per region (min cell index), representative cell (nearest to the centroid) and directed edge costs
// (Centroid = SP-6 model; Exact = A* between representatives inside the two sectors; Estimate = O(1) from the representatives).
namespace Rutas;

public enum EdgeMode { Centroid, Exact, Estimate }

public sealed class Sectors
{
    public readonly Nav G; public readonly int S, Shift, SW, NS; public readonly EdgeMode Mode;
    public readonly byte[] Local;                 // per cell: 0 = not walkable, else region number inside its sector
    public readonly int[] SecFirst, SecCount, SecCap;
    public int RCount, RCap; public int[] RSec, RComp, RCx, RCy, RSlow, RSize, RSeed, RRep, RSlowLow; public List<int>[] Adj, AdjCost;
    public int Components; public int SlowMin;
    readonly int[] stack; readonly long[] sx = new long[256], sy = new long[256], ss = new long[256]; readonly int[] sn = new int[256], sseed = new int[256];
    readonly Queue<int> bfs = new();
    readonly Searcher edgeSearch; readonly ushort[] slowBuf = new ushort[256 * 4];
    public double LastEdgeCostMs;   // time spent recomputing directed edge costs in the last Update/Build

    public Sectors(Nav g, int size, EdgeMode mode = EdgeMode.Centroid)
    {
        G = g; S = size; Mode = mode; Shift = size == 16 ? 4 : size == 32 ? 5 : throw new ArgumentException("sector must be 16 or 32");
        SW = (g.W + S - 1) / S; NS = SW * SW; Local = new byte[g.N]; SecFirst = new int[NS]; SecCount = new int[NS]; SecCap = new int[NS];
        RCap = NS + NS / 4; RSec = new int[RCap]; RComp = new int[RCap]; RCx = new int[RCap]; RCy = new int[RCap]; RSlow = new int[RCap]; RSize = new int[RCap];
        RSeed = new int[RCap]; RRep = new int[RCap]; RSlowLow = new int[RCap];
        Adj = new List<int>[RCap]; AdjCost = new List<int>[RCap]; stack = new int[S * S];
        SlowMin = (int)Math.Floor(1024 / Math.Max(g.Rp.factor_camino_tierra, g.Rp.factor_sustrato.Max()));
        edgeSearch = new Searcher(g);
    }

    public int SecOf(int c) => ((c / G.W) >> Shift) * SW + ((c % G.W) >> Shift);
    public int RegionOf(int c) { int l = Local[c]; return l == 0 ? -1 : SecFirst[SecOf(c)] + l - 1; }
    public bool Reachable(int a, int b) { int ra = RegionOf(a), rb = RegionOf(b); return ra >= 0 && rb >= 0 && RComp[ra] == RComp[rb]; }

    public void Build(int threads = 1)
    {
        for (int s = 0; s < NS; s++) Flood(s);
        for (int s = 0; s < NS; s++) Edges(s);
        Relabel();
        var t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        if (Mode != EdgeMode.Centroid)
        {
            // pure function per edge: parallel build is deterministic
            var ss = new ThreadLocal<Searcher>(() => new Searcher(G));
            Parallel.For(0, RCount, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, threads) }, r =>
            {
                if (RSize[r] == 0) return; var a = Adj[r]; var ac = AdjCost[r];
                for (int i = 0; i < a.Count; i++) ac[i] = EdgeCost(ss.Value!, r, a[i]);
            });
        }
        LastEdgeCostMs = System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
    }

    /// <summary>Recomputes the given sectors (sorted, unique), their directed edge costs, and relabels the global components.</summary>
    public void Update(List<int> dirty)
    {
        foreach (int s in dirty)
            for (int r = SecFirst[s]; r < SecFirst[s] + SecCount[s]; r++)
            {
                var a = Adj[r];
                for (int i = 0; i < a.Count; i++) { var b = Adj[a[i]]; int j = b.IndexOf(r); b.RemoveAt(j); AdjCost[a[i]].RemoveAt(j); }
                a.Clear(); AdjCost[r].Clear(); RSize[r] = 0;
            }
        foreach (int s in dirty) Flood(s);
        foreach (int s in dirty) Edges(s);
        var t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        if (Mode != EdgeMode.Centroid)
            foreach (int s in dirty)
                for (int r = SecFirst[s]; r < SecFirst[s] + SecCount[s]; r++)
                {
                    var a = Adj[r];
                    for (int i = 0; i < a.Count; i++)
                    {
                        int n = a[i]; AdjCost[r][i] = EdgeCost(edgeSearch, r, n);
                        int j = Adj[n].IndexOf(r); AdjCost[n][j] = EdgeCost(edgeSearch, n, r);
                    }
                }
        LastEdgeCostMs = System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
        Relabel();
    }

    public List<int> DirtyOf(List<int> cells)
    {
        var set = new SortedSet<int>(); foreach (int c in cells) set.Add(SecOf(c)); return set.ToList();
    }

    /// <summary>Directed cost r→n (ms). Exact: A* between representatives restricted to the two sectors. Estimate: octile distance between
    /// representatives × mean of the low-quartile slowness of both regions × Tobler of the slope between representatives.</summary>
    public int EdgeCost(Searcher s, int r, int n)
    {
        if (Mode == EdgeMode.Exact)
        {
            s.StampSectors(this, RSec[r], RSec[n]);
            int c = s.AStar(RRep[r], RRep[n], 100, true);
            if (c >= 0) return c;
            // representatives not joined inside the two sectors (should not happen: both regions are connected and adjacent)
            return EstimateCost(r, n);
        }
        return EstimateCost(r, n);
    }

    int EstimateCost(int r, int n)
    {
        var g = G; int a = RRep[r], b = RRep[n];
        int dx = Math.Abs(a % g.W - b % g.W), dy = Math.Abs(a / g.W - b / g.W);
        long mm = dx > dy ? 2000L * (dx - dy) + 2828L * dy : 2000L * (dy - dx) + 2828L * dx; if (mm == 0) mm = 1;
        long sp = (long)(g.H[b] - g.H[a]) * 100 / mm; sp = Math.Clamp(sp, -1000, 1000);   // H in 0.1 mm → per mille
        long slow = (RSlowLow[r] + RSlowLow[n]) / 2;
        return (int)((mm * g.KPerMm1000 / 1000 * slow * g.TobInv[sp + 1000]) >> 20) + 1;
    }

    void Flood(int s)
    {
        var g = G; int W = g.W; int x0 = (s % SW) << Shift, y0 = (s / SW) << Shift; int n = 0;
        int x1 = Math.Min(x0 + S, W), y1 = Math.Min(y0 + S, W);   // the last row/column of sectors may be partial
        for (int y = y0; y < y1; y++) Array.Clear(Local, y * W + x0, x1 - x0);
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                int c = y * W + x; if (Local[c] != 0 || g.Slow[c] == 0) continue;
                if (++n > 255) throw new InvalidOperationException("more than 255 regions in a sector");
                byte lab = (byte)n; int sp = 0; stack[sp++] = c; Local[c] = lab;
                long ax = 0, ay = 0, asl = 0; int cnt = 0;
                while (sp > 0)
                {
                    int q = stack[--sp]; int qx = q % W, qy = q / W; ax += qx; ay += qy; asl += g.Slow[q]; cnt++;
                    for (int d = 0; d < 8; d++)
                    {
                        int nx = qx + Nav.DX[d], ny = qy + Nav.DY[d];
                        if (nx < x0 || ny < y0 || nx >= x1 || ny >= y1) continue;
                        int m = ny * W + nx; if (Local[m] != 0 || g.Step(q, qx, qy, d) == 0) continue;
                        Local[m] = lab; stack[sp++] = m;
                    }
                }
                sx[n] = ax; sy[n] = ay; ss[n] = asl; sn[n] = cnt; sseed[n] = c;   // row-major scan: the seed is the min cell index
            }
        if (n > SecCap[s])
        {
            if (RCount + n > RCap) Grow(RCount + n);
            SecFirst[s] = RCount; SecCap[s] = n; RCount += n;
        }
        SecCount[s] = n;
        for (int i = 1; i <= n; i++)
        {
            int r = SecFirst[s] + i - 1; RSec[r] = s; RSize[r] = sn[i]; RCx[r] = (int)(sx[i] / sn[i]); RCy[r] = (int)(sy[i] / sn[i]); RSlow[r] = (int)(ss[i] / sn[i]);
            RSeed[r] = sseed[i]; RRep[r] = -1;
            Adj[r] ??= new List<int>(8); AdjCost[r] ??= new List<int>(8);
        }
        if (n == 0) return;
        // representative (nearest cell to the centroid, ties by min index) and low-quartile slowness, per region
        var best = new long[n + 1]; Array.Fill(best, long.MaxValue);
        for (int i = 1; i <= n; i++)
        {
            int r = SecFirst[s] + i - 1, k = 0;
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    int c = y * W + x; if (Local[c] != i) continue;
                    long ddx = x - RCx[r], ddy = y - RCy[r], d2 = ddx * ddx + ddy * ddy;
                    if (d2 < best[i]) { best[i] = d2; RRep[r] = c; }
                    slowBuf[k++] = g.Slow[c];
                }
            Array.Sort(slowBuf, 0, k); RSlowLow[r] = slowBuf[k / 4];
        }
    }

    void Grow(int need)
    {
        RCap = Math.Max(need, RCap * 2);
        Array.Resize(ref RSec, RCap); Array.Resize(ref RComp, RCap); Array.Resize(ref RCx, RCap); Array.Resize(ref RCy, RCap); Array.Resize(ref RSlow, RCap); Array.Resize(ref RSize, RCap);
        Array.Resize(ref RSeed, RCap); Array.Resize(ref RRep, RCap); Array.Resize(ref RSlowLow, RCap);
        Array.Resize(ref Adj, RCap); Array.Resize(ref AdjCost, RCap);
    }

    void Edges(int s)
    {
        var g = G; int W = g.W; int x0 = (s % SW) << Shift, y0 = (s / SW) << Shift;
        int x1 = Math.Min(x0 + S, W), y1 = Math.Min(y0 + S, W);
        for (int y = y0; y < y1; y++)
        {
            bool edgeRow = y == y0 || y == y1 - 1;
            for (int x = x0; x < x1; x += edgeRow ? 1 : Math.Max(1, x1 - 1 - x0))
            {
                int c = y * W + x; int l = Local[c]; if (l == 0) continue; int ra = SecFirst[s] + l - 1;
                for (int d = 0; d < 8; d++)
                {
                    int nx = x + Nav.DX[d], ny = y + Nav.DY[d];
                    if (nx >= x0 && ny >= y0 && nx < x1 && ny < y1) continue;
                    if (g.Step(c, x, y, d) == 0) continue;
                    int rb = RegionOf(ny * W + nx); if (rb < 0) continue;
                    if (!Adj[ra].Contains(rb)) { Adj[ra].Add(rb); AdjCost[ra].Add(0); Adj[rb].Add(ra); AdjCost[rb].Add(0); }
                }
            }
        }
    }

    public void Relabel()
    {
        Array.Fill(RComp, -1, 0, RCount); int comp = 0;
        for (int r = 0; r < RCount; r++)
        {
            if (RSize[r] == 0 || RComp[r] >= 0) continue;
            RComp[r] = comp; bfs.Enqueue(r);
            while (bfs.Count > 0)
            {
                var a = Adj[bfs.Dequeue()];
                for (int i = 0; i < a.Count; i++) { int n = a[i]; if (RComp[n] < 0) { RComp[n] = comp; bfs.Enqueue(n); } }
            }
            comp++;
        }
        Components = comp;
    }

    public long Edges_() { long e = 0; for (int r = 0; r < RCount; r++) if (Adj[r] != null) e += Adj[r].Count; return e / 2; }
    public long Bytes => G.N + NS * 12L + RCount * (9 * 4L + 2 * 56) + Edges_() * 16;   // Local, sector tables, region tables + 2 list headers, adjacency + costs

    /// <summary>Reference for TR-cam-007: label the components of the whole grid cell by cell. Returns the number of components.</summary>
    public static int FullGridLabel(Nav g, int[] label)
    {
        int W = g.W; Array.Fill(label, -1); int comp = 0; var st = new Stack<int>(1 << 16);
        for (int c0 = 0; c0 < g.N; c0++)
        {
            if (label[c0] >= 0 || g.Slow[c0] == 0) continue;
            label[c0] = comp; st.Push(c0);
            while (st.Count > 0)
            {
                int q = st.Pop(); int qx = q % W, qy = q / W;
                for (int d = 0; d < 8; d++)
                {
                    if (g.Step(q, qx, qy, d) == 0) continue;
                    int m = q + g.Off[d]; if (label[m] >= 0) continue;
                    label[m] = comp; st.Push(m);
                }
            }
            comp++;
        }
        return comp;
    }
}
