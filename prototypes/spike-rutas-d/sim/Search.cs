// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-6 ¿qué algoritmo, vecindad y caché sostienen las rutas de 1.000 colonos en 4 M y 16 M de celdas? / Fecha: 2026-12-02
// Binary heap with (f, id) keys, paged node storage, A* (optionally weighted and restricted to a sector corridor) and JPS.
namespace Rutas;

public sealed class Heap
{
    ulong[] a = new ulong[4096];
    public int Count;
    public void Clear() => Count = 0;
    public void Push(ulong k)
    {
        if (Count == a.Length) Array.Resize(ref a, Count * 2);
        int i = Count++;
        while (i > 0) { int p = (i - 1) >> 1; if (a[p] <= k) break; a[i] = a[p]; i = p; }
        a[i] = k;
    }
    public ulong Pop()
    {
        ulong top = a[0], last = a[--Count]; int i = 0;
        while (true)
        {
            int l = 2 * i + 1; if (l >= Count) break;
            if (l + 1 < Count && a[l + 1] < a[l]) l++;
            if (a[l] >= last) break;
            a[i] = a[l]; i = l;
        }
        a[i] = last; return top;
    }
}

/// <summary>Per-search node data in 16x16 pages allocated on first touch, so memory follows the explored area and not the map.</summary>
public sealed class NodeStore
{
    readonly int W, PW; readonly int[] stamp, idx; int gen;
    public int[] G = new int[256 * 64], Aux = new int[256 * 64]; public byte[] Par = new byte[256 * 64];
    public int Used, Peak;
    public NodeStore(int w) { W = w; PW = (w + 15) >> 4; stamp = new int[PW * PW]; idx = new int[PW * PW]; }
    public void Reset() { gen++; Peak = Math.Max(Peak, Used); Used = 0; }
    public int Index(int x, int y)
    {
        int p = (y >> 4) * PW + (x >> 4);
        if (stamp[p] != gen)
        {
            stamp[p] = gen; idx[p] = Used++;
            if (Used * 256 > G.Length) { Array.Resize(ref G, G.Length * 2); Array.Resize(ref Aux, G.Length); Array.Resize(ref Par, G.Length); }
            Array.Fill(G, int.MaxValue, idx[p] << 8, 256); Array.Clear(Aux, idx[p] << 8, 256);
        }
        return (idx[p] << 8) | ((y & 15) << 4) | (x & 15);
    }
    public long PeakBytes => (long)Math.Max(Peak, Used) * 256 * 9 + stamp.Length * 8L;
    public long CapacityBytes => G.Length * 9L + stamp.Length * 8L;
}

public sealed class Searcher
{
    public readonly Nav G; public readonly NodeStore S; public readonly Heap Q = new();
    public long Expanded; public readonly List<int> Path = new();
    // corridor (option C)
    public int[] SecStamp = []; public int SecGen; int secShift, secW;
    int[] rG = [], rStamp = [], rPar = []; int rGen; readonly Heap rQ = new();
    // JPS
    public byte[]? Blk; int jDst;

    public Searcher(Nav g) { G = g; S = new NodeStore(g.W); }

    /// <summary>A* from src to dst. wPct = heuristic weight in percent (100 = optimal). Returns the cost in ms, or -1.</summary>
    public int AStar(int src, int dst, int wPct, bool corridor)
    {
        var g = G; int W = g.W; S.Reset(); Q.Clear(); Path.Clear();
        int tx = dst % W, ty = dst / W;
        int si = S.Index(src % W, src / W); S.G[si] = 0; S.Par[si] = 255;
        Q.Push(((ulong)Hw(src % W, src / W, tx, ty, wPct) << 24) | (uint)src);
        while (Q.Count > 0)
        {
            ulong key = Q.Pop(); int c = (int)(key & 0xFFFFFF); int x = c % W, y = c / W;
            int ci = S.Index(x, y); int gc = S.G[ci];
            if ((long)(key >> 24) != gc + (long)Hw(x, y, tx, ty, wPct)) continue;   // stale entry
            if (c == dst) { Rebuild(src, dst); return gc; }
            if (S.Aux[ci] != 0) continue;   // closed: no reopening (weighted A* keeps its 1.5 bound without it)
            S.Aux[ci] = 1; Expanded++;
            for (int d = 0; d < 8; d++)
            {
                int cost = g.Step(c, x, y, d); if (cost == 0) continue;
                int nx = x + Nav.DX[d], ny = y + Nav.DY[d];
                if (corridor && SecStamp[(ny >> secShift) * secW + (nx >> secShift)] != SecGen) continue;
                int ni = S.Index(nx, ny); int ng = gc + cost;
                if (ng < S.G[ni]) { S.G[ni] = ng; S.Par[ni] = (byte)d; Q.Push(((ulong)(ng + (long)Hw(nx, ny, tx, ty, wPct)) << 24) | (uint)(c + g.Off[d])); }
            }
        }
        return -1;
    }

    int Hw(int x, int y, int tx, int ty, int wPct)
    {
        int dx = Math.Abs(x - tx), dy = Math.Abs(y - ty);
        int h = dx > dy ? G.HOrth * (dx - dy) + G.HDiag * dy : G.HOrth * (dy - dx) + G.HDiag * dx;
        return wPct == 100 ? h : (int)((long)h * wPct / 100);
    }

    void Rebuild(int src, int dst)
    {
        int W = G.W; int c = dst;
        while (c != src) { Path.Add(c); c -= G.Off[S.Par[S.Index(c % W, c / W)]]; }
        Path.Add(src); Path.Reverse();
    }

    // ---------- option C: corridor from the region graph ----------
    public long RegionExpanded;
    readonly List<int> corrTmp = new();

    /// <summary>A* over the region graph; marks the sectors of the abstract path (dilated) as the corridor. False if no abstract path.</summary>
    public bool Corridor(Sectors sec, int src, int dst, int dilate) => CorridorList(sec, src, dst, dilate, corrTmp);

    /// <summary>A* over the region graph with canonical ties (key (f, seed cell); parent changes only on strict improvement, or on equal g
    /// with a smaller seed); writes the dilated sectors of the abstract path into outSectors (unique) and stamps them. False if no path.</summary>
    public bool CorridorList(Sectors sec, int src, int dst, int dilate, List<int> outSectors)
    {
        outSectors.Clear();
        int ra = sec.RegionOf(src), rb = sec.RegionOf(dst); if (ra < 0 || rb < 0) return false;
        if (rG.Length < sec.RCount) { rG = new int[sec.RCap]; rStamp = new int[sec.RCap]; rPar = new int[sec.RCap]; }
        if (SecStamp.Length != sec.NS) SecStamp = new int[sec.NS];
        secShift = sec.Shift; secW = sec.SW; rGen++; SecGen++; rQ.Clear();
        rStamp[ra] = rGen; rG[ra] = 0; rPar[ra] = -1; rQ.Push(((ulong)RH(sec, ra, rb) << 24) | (uint)sec.RSeed[ra]);
        bool found = false;
        while (rQ.Count > 0)
        {
            ulong key = rQ.Pop(); int r = sec.RegionOf((int)(key & 0xFFFFFF));
            if ((long)(key >> 24) != rG[r] + RH(sec, r, rb)) continue;
            if (r == rb) { found = true; break; }
            RegionExpanded++;
            var adj = sec.Adj[r]; var adjC = sec.AdjCost[r];
            for (int i = 0; i < adj.Count; i++)
            {
                int n = adj[i]; int ec;
                if (sec.Mode == EdgeMode.Centroid)
                {
                    int dx = Math.Abs(sec.RCx[n] - sec.RCx[r]), dy = Math.Abs(sec.RCy[n] - sec.RCy[r]);
                    int mm = dx > dy ? 2000 * (dx - dy) + 2828 * dy : 2000 * (dy - dx) + 2828 * dx;
                    ec = (int)(((long)mm * sec.RSlow[n]) >> 10) + 1;
                }
                else ec = adjC[i];
                int ng = rG[r] + ec;
                if (rStamp[n] != rGen || ng < rG[n]) { rStamp[n] = rGen; rG[n] = ng; rPar[n] = r; rQ.Push(((ulong)(ng + RH(sec, n, rb)) << 24) | (uint)sec.RSeed[n]); }
                else if (ng == rG[n] && sec.RSeed[r] < sec.RSeed[rPar[n]]) rPar[n] = r;   // canonical parent among equal g
            }
        }
        if (!found) return false;
        for (int r = rb; r >= 0; r = rPar[r])
        {
            int s = sec.RSec[r], sx = s % secW, sy = s / secW;
            for (int j = Math.Max(0, sy - dilate); j <= Math.Min(secW - 1, sy + dilate); j++)
                for (int i = Math.Max(0, sx - dilate); i <= Math.Min(secW - 1, sx + dilate); i++)
                {
                    int k = j * secW + i; if (SecStamp[k] == SecGen) continue;
                    SecStamp[k] = SecGen; outSectors.Add(k);
                }
        }
        return true;
    }

    /// <summary>Stamps a precomputed corridor (phase 2 of the batch uses the corridor computed in phase 1).</summary>
    public void StampList(Sectors sec, List<int> sectors)
    {
        if (SecStamp.Length != sec.NS) SecStamp = new int[sec.NS];
        secShift = sec.Shift; secW = sec.SW; SecGen++;
        foreach (int k in sectors) SecStamp[k] = SecGen;
    }

    public void StampSectors(Sectors sec, int s1, int s2)
    {
        if (SecStamp.Length != sec.NS) SecStamp = new int[sec.NS];
        secShift = sec.Shift; secW = sec.SW; SecGen++; SecStamp[s1] = SecGen; SecStamp[s2] = SecGen;
    }

    long RH(Sectors sec, int r, int rb)
    {
        if (sec.Mode == EdgeMode.Centroid)
        {
            int dx = Math.Abs(sec.RCx[r] - sec.RCx[rb]), dy = Math.Abs(sec.RCy[r] - sec.RCy[rb]);
            long mm = dx > dy ? 2000L * (dx - dy) + 2828L * dy : 2000L * (dy - dx) + 2828L * dx;
            return (mm * sec.SlowMin) >> 10;
        }
        return G.Octile(sec.RRep[r], sec.RRep[rb]);   // admissible for the exact edge costs
    }

    // ---------- option B: JPS on a blocked-cell mask, uniform cost (mm) ----------
    bool B(int x, int y) => (uint)x >= (uint)G.W || (uint)y >= (uint)G.W || Blk![y * G.W + x] != 0;

    public int Jps(int src, int dst)
    {
        int W = G.W; S.Reset(); Q.Clear(); Path.Clear(); jDst = dst;
        int tx = dst % W, ty = dst / W;
        int si = S.Index(src % W, src / W); S.G[si] = 0; S.Par[si] = 255; S.Aux[si] = -1;
        Q.Push(((ulong)JH(src % W, src / W, tx, ty) << 24) | (uint)src);
        Span<int> dirs = stackalloc int[8];
        while (Q.Count > 0)
        {
            ulong key = Q.Pop(); int c = (int)(key & 0xFFFFFF); int x = c % W, y = c / W;
            int ci = S.Index(x, y); int gc = S.G[ci];
            if ((long)(key >> 24) != gc + (long)JH(x, y, tx, ty)) continue;
            if (c == dst)
            {
                // expand jump points into cells
                int p = dst;
                while (p != src)
                {
                    int pi = S.Index(p % W, p / W); int par = S.Aux[pi]; int off = G.Off[S.Par[pi]];
                    for (int q = p; q != par; q -= off) Path.Add(q);
                    p = par;
                }
                Path.Add(src); Path.Reverse(); return gc;
            }
            Expanded++;
            int nd = 0; int pd = S.Par[ci];
            if (pd == 255) { for (int d = 0; d < 8; d++) dirs[nd++] = d; }
            else
            {
                int dx = Nav.DX[pd], dy = Nav.DY[pd];
                if (dx != 0 && dy != 0)
                {
                    dirs[nd++] = Dir(dx, 0); dirs[nd++] = Dir(0, dy); dirs[nd++] = pd;
                    if (B(x - dx, y) && !B(x - dx, y + dy)) dirs[nd++] = Dir(-dx, dy);
                    if (B(x, y - dy) && !B(x + dx, y - dy)) dirs[nd++] = Dir(dx, -dy);
                }
                else if (dx != 0)
                {
                    dirs[nd++] = pd;
                    if (B(x, y - 1) && !B(x + dx, y - 1)) dirs[nd++] = Dir(dx, -1);
                    if (B(x, y + 1) && !B(x + dx, y + 1)) dirs[nd++] = Dir(dx, 1);
                }
                else
                {
                    dirs[nd++] = pd;
                    if (B(x - 1, y) && !B(x - 1, y + dy)) dirs[nd++] = Dir(-1, dy);
                    if (B(x + 1, y) && !B(x + 1, y + dy)) dirs[nd++] = Dir(1, dy);
                }
            }
            for (int k = 0; k < nd; k++)
            {
                int d = dirs[k]; int j = Jump(x, y, Nav.DX[d], Nav.DY[d]); if (j < 0) continue;
                int jx = j % W, jy = j / W; int steps = Math.Max(Math.Abs(jx - x), Math.Abs(jy - y));
                int ng = gc + steps * ((d & 1) == 0 ? 2000 : 2828);
                int ni = S.Index(jx, jy);
                if (ng < S.G[ni]) { S.G[ni] = ng; S.Par[ni] = (byte)d; S.Aux[ni] = c; Q.Push(((ulong)(ng + (long)JH(jx, jy, tx, ty)) << 24) | (uint)j); }
            }
        }
        return -1;
    }

    static int Dir(int dx, int dy) { for (int d = 0; d < 8; d++) if (Nav.DX[d] == dx && Nav.DY[d] == dy) return d; return -1; }
    static int JH(int x, int y, int tx, int ty) { int dx = Math.Abs(x - tx), dy = Math.Abs(y - ty); return dx > dy ? 2000 * (dx - dy) + 2828 * dy : 2000 * (dy - dx) + 2828 * dx; }

    int Jump(int x, int y, int dx, int dy)
    {
        int W = G.W;
        while (true)
        {
            x += dx; y += dy;
            if (B(x, y)) return -1;
            int c = y * W + x; if (c == jDst) return c;
            if (dx != 0 && dy != 0)
            {
                if ((B(x - dx, y) && !B(x - dx, y + dy)) || (B(x, y - dy) && !B(x + dx, y - dy))) return c;
                if (Jump(x, y, dx, 0) >= 0 || Jump(x, y, 0, dy) >= 0) return c;
            }
            else if (dx != 0)
            {
                if ((B(x, y - 1) && !B(x + dx, y - 1)) || (B(x, y + 1) && !B(x + dx, y + 1))) return c;
            }
            else
            {
                if ((B(x - 1, y) && !B(x - 1, y + dy)) || (B(x + 1, y) && !B(x + 1, y + dy))) return c;
            }
        }
    }
}
