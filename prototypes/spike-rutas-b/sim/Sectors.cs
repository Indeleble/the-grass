// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-6 ¿qué algoritmo, vecindad y caché sostienen las rutas de 1.000 colonos en 4 M y 16 M de celdas? / Fecha: 2026-12-02
// Option C: sectors, regions (connected components inside a sector), region graph and global components, updated per edited sector.
namespace Rutas;

public sealed class Sectors
{
    public readonly Nav G; public readonly int S, Shift, SW, NS;
    public readonly byte[] Local;                 // per cell: 0 = not walkable, else region number inside its sector
    public readonly int[] SecFirst, SecCount, SecCap;
    public int RCount, RCap; public int[] RSec, RComp, RCx, RCy, RSlow, RSize; public List<int>[] Adj;
    public int Components; public int SlowMin;
    readonly int[] stack; readonly long[] sx = new long[256], sy = new long[256], ss = new long[256]; readonly int[] sn = new int[256];
    readonly Queue<int> bfs = new();

    public Sectors(Nav g, int size)
    {
        G = g; S = size; Shift = size == 16 ? 4 : size == 32 ? 5 : throw new ArgumentException("sector must be 16 or 32");
        SW = (g.W + S - 1) / S; NS = SW * SW; Local = new byte[g.N]; SecFirst = new int[NS]; SecCount = new int[NS]; SecCap = new int[NS];
        RCap = NS + NS / 4; RSec = new int[RCap]; RComp = new int[RCap]; RCx = new int[RCap]; RCy = new int[RCap]; RSlow = new int[RCap]; RSize = new int[RCap];
        Adj = new List<int>[RCap]; stack = new int[S * S];
        SlowMin = (int)Math.Floor(1024 / Math.Max(g.Rp.factor_camino_tierra, g.Rp.factor_sustrato.Max()));
    }

    public int SecOf(int c) => ((c / G.W) >> Shift) * SW + ((c % G.W) >> Shift);
    public int RegionOf(int c) { int l = Local[c]; return l == 0 ? -1 : SecFirst[SecOf(c)] + l - 1; }
    public bool Reachable(int a, int b) { int ra = RegionOf(a), rb = RegionOf(b); return ra >= 0 && rb >= 0 && RComp[ra] == RComp[rb]; }

    public void Build()
    {
        for (int s = 0; s < NS; s++) Flood(s);
        for (int s = 0; s < NS; s++) Edges(s);
        Relabel();
    }

    /// <summary>Recomputes the given sectors (sorted, unique) and relabels the global components.</summary>
    public void Update(List<int> dirty)
    {
        foreach (int s in dirty)
            for (int r = SecFirst[s]; r < SecFirst[s] + SecCount[s]; r++)
            {
                var a = Adj[r]; for (int i = 0; i < a.Count; i++) Adj[a[i]].Remove(r);
                a.Clear(); RSize[r] = 0;
            }
        foreach (int s in dirty) Flood(s);
        foreach (int s in dirty) Edges(s);
        Relabel();
    }

    public List<int> DirtyOf(List<int> cells)
    {
        var set = new SortedSet<int>(); foreach (int c in cells) set.Add(SecOf(c)); return set.ToList();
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
                sx[n] = ax; sy[n] = ay; ss[n] = asl; sn[n] = cnt;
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
            Adj[r] ??= new List<int>(8);
        }
    }

    void Grow(int need)
    {
        RCap = Math.Max(need, RCap * 2);
        Array.Resize(ref RSec, RCap); Array.Resize(ref RComp, RCap); Array.Resize(ref RCx, RCap); Array.Resize(ref RCy, RCap); Array.Resize(ref RSlow, RCap); Array.Resize(ref RSize, RCap); Array.Resize(ref Adj, RCap);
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
                    if (!Adj[ra].Contains(rb)) { Adj[ra].Add(rb); Adj[rb].Add(ra); }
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
    public long Bytes => G.N + NS * 12L + RCount * (6 * 4L + 56) + Edges_() * 8;   // Local, sector tables, region tables + list headers, adjacency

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
