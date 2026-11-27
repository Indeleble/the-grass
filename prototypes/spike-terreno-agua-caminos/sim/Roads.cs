// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿pueden terreno, agua y caminos funcionar juntos? / Fecha: 2026-11-27
using System.Diagnostics;
using static Spike.Program;

namespace Spike;

/// <summary>Part C (minimal): daily Cortado/Inundado re-evaluation, connectivity/islands and route invalidation over the water of part A.</summary>
public static class Roads
{
    private const float Vadeable = 0.5f, VadeableHyst = 0.45f; // profundidad_vadeable_max_m, histeresis_agua_m (caminos)

    public static void Run(Args a, Params p)
    {
        var (size, cell, seed, th) = Experiments.Common(a);
        int tramos = a.Int("tramos", 5000), tramoCells = a.Int("tramo-cells", 5);
        int reps = a.Int("reps", 15);
        float fc = Experiments.FactorCalendario;
        var t = new Terrain(size, cell, seed, p.valle, th);
        var w = new Water(t, p.agua, th);
        float qPico = p.agua.caudal_primavera_m3s * fc + p.agua.caudal_primavera_m3s * p.agua.factor_pico_crecida;
        double c = 0; while (c < a.Dbl("warm-s", 12000)) { float dt = w.ChooseDt(); w.Step(dt, qPico); c += dt; }
        Log($"roads size={size} cell={cell} tramos={tramos} tramo_cells={tramoCells} water_state=pico warm={F(c, "0")}s");

        var net = BuildRoads(t, seed, tramos, tramoCells);
        Log($"roads built cells={net.Cells.Length:N0} edges={net.EdgeA.Length:N0}");

        // snapshot 1 -> state of each tramo
        var cutA = new bool[tramos];
        var times = new List<double>();
        for (int r = 0; r < reps; r++) { var sw = Stopwatch.StartNew(); Evaluate(net, w.D, cutA, null); times.Add(sw.Elapsed.TotalMilliseconds); }
        int cutCount = cutA.Count(x => x);
        Log($"C1 eval_all_tramos median_ms={F(MedianOf(times), "0.000")} max_ms={F(times.Max(), "0.000")} cortados={cutCount} of {tramos}");

        // inundado: wet cells connected to the river channel above margen (BFS over wet cells from channel cells), cost on the real wet set
        var swF = Stopwatch.StartNew(); int flooded = Flooded(t, w.D, p.agua.profundidad_activa_m, out long wetCells); double msF = swF.Elapsed.TotalMilliseconds;
        Log($"C1 inundado_bfs ms={F(msF, "0.0")} wet_cells={wetCells:N0} flooded_cells={flooded:N0}");

        // snapshot 2: lower inflow for 6 game hours -> daily change
        float qLow = p.agua.caudal_verano_m3s * fc;
        double c2 = 0; while (c2 < a.Dbl("change-s", 21600)) { float dt = w.ChooseDt(); w.Step(dt, qLow); c2 += dt; }
        var cutB = new bool[tramos];
        Evaluate(net, w.D, cutB, null);
        var changed = new List<int>(); for (int i = 0; i < tramos; i++) if (cutA[i] != cutB[i]) changed.Add(i);
        Log($"C1 daily_change tramos_changed={changed.Count} cortados_after={cutB.Count(x => x)}");

        // dirty-tile filter: only tramos on tiles whose water changed
        var dirtyTiles = new HashSet<int>(); // tiles with any change: approximated by tiles active in the last steps
        int tilesX = w.TilesX; int T = w.T;
        var tramoTiles = net.TramoTiles(tilesX, T, t.Nx);
        var sw2 = Stopwatch.StartNew();
        for (int r = 0; r < reps; r++) { sw2.Restart(); Evaluate(net, w.D, cutB, tramoTiles, dirtyFromWater: w); times[r] = sw2.Elapsed.TotalMilliseconds; }
        Log($"C1 eval_dirty_tiles median_ms={F(MedianOf(times), "0.000")} max_ms={F(times.Max(), "0.000")}");

        // connectivity of the tramo graph (islands)
        var tcon = new List<double>(); int comps = 0, islands = 0;
        for (int r = 0; r < reps; r++) { var sw3 = Stopwatch.StartNew(); (comps, islands) = Components(net, cutA, tramos); tcon.Add(sw3.Elapsed.TotalMilliseconds); }
        Log($"C1 components_tramo_graph median_ms={F(MedianOf(tcon), "0.000")} max_ms={F(tcon.Max(), "0.000")} components={comps} islands_not_main={islands}");

        // grid-level connectivity: full labelling of passable land
        var sw4 = Stopwatch.StartNew(); int labels = LabelGrid(t, w.D, out int largest); double msLabel = sw4.Elapsed.TotalMilliseconds;
        Log($"C3 full_grid_labelling ms={F(msLabel, "0")} cells={(long)t.Nx * t.Ny:N0} components={labels} largest={largest:N0}");

        // worst case partition: wall across the whole map, closed or with a far gap; lock-step BFS
        foreach (bool gap in new[] { true, false })
        {
            var blocked = MakeWallBlock(t, gap);
            var sw5 = Stopwatch.StartNew(); (bool conn, long visited) = LockStepBfs(t, w.D, blocked, 5, t.Ny / 2, t.Nx - 6, t.Ny / 2); double ms = sw5.Elapsed.TotalMilliseconds;
            Log($"C3 partition_check wall_gap={gap} connected={conn} visited_cells={visited:N0} ms={F(ms, "0.0")}");
        }

        // route invalidation
        foreach (int routes in new[] { 500, 5000, 50000 })
        {
            var rt = BuildRoutes(net, tramos, routes, 60, seed);
            var chg = new bool[tramos]; foreach (int ch in changed) chg[ch] = true;
            var sA = Stopwatch.StartNew(); int invScan = 0; for (int r = 0; r < reps; r++) invScan = ScanInvalid(rt, chg);
            double msScan = sA.Elapsed.TotalMilliseconds / reps;
            var idx = BuildIndex(rt, tramos);
            var sB = Stopwatch.StartNew(); int invIdx = 0; for (int r = 0; r < reps; r++) invIdx = IndexInvalid(idx, changed, routes);
            double msIdx = sB.Elapsed.TotalMilliseconds / reps;
            Log($"C2 routes={routes} len=60 changed_tramos={changed.Count} invalidated_scan={invScan} scan_ms={F(msScan, "0.000")} invalidated_index={invIdx} index_ms={F(msIdx, "0.000")}");
        }
    }

    public sealed class RoadNet
    {
        public int[] Cells = Array.Empty<int>();
        public int[] TramoOfCell = Array.Empty<int>();
        public int[] TramoStart = Array.Empty<int>(); // first index in Cells
        public int[] EdgeA = Array.Empty<int>(), EdgeB = Array.Empty<int>();
        public int[] NextTramoInRoad = Array.Empty<int>();
        public int Tramos;

        public int[] TramoTiles(int tilesX, int T, int nx)
        {
            // one representative tile per tramo (first cell): enough for the dirty filter in this minimal version
            var r = new int[Tramos];
            for (int i = 0; i < Tramos; i++) { int c = Cells[TramoStart[i]]; r[i] = (c / nx / T) * tilesX + (c % nx) / T; }
            return r;
        }
    }

    private static RoadNet BuildRoads(Terrain t, uint seed, int tramos, int tramoCells)
    {
        var rng = new Rng(seed ^ 0xABCDEFu);
        var cells = new List<int>(); var tOf = new List<int>(); var starts = new List<int>(); var next = new List<int>();
        var map = new Dictionary<int, int>();
        int made = 0;
        while (made < tramos)
        {
            // one road: random start near the valley floor, ~40 tramos long, heading perpendicular or parallel to the river
            int x = (int)(rng.NextFloat() * (t.Nx - 2)); int yc = (int)(t.CentreY[x] / t.Cell);
            int y = Math.Clamp(yc + (int)((rng.NextFloat() - 0.5f) * 600f / t.Cell), 1, t.Ny - 2);
            bool cross = rng.NextFloat() < 0.5f;
            float hx = cross ? 0.15f * (rng.NextFloat() - 0.5f) : 1f, hy = cross ? (rng.NextFloat() < 0.5f ? 1f : -1f) : 0.1f * (rng.NextFloat() - 0.5f);
            float fx = x, fy = y; int len = 40 * tramoCells; int prev = -1;
            for (int k = 0; k < len && made < tramos; k++)
            {
                fx += hx + 0.3f * (rng.NextFloat() - 0.5f); fy += hy + 0.3f * (rng.NextFloat() - 0.5f);
                int ix = (int)fx, iy = (int)fy; if (ix < 1 || iy < 1 || ix >= t.Nx - 1 || iy >= t.Ny - 1) break;
                int ci = iy * t.Nx + ix;
                if (k % tramoCells == 0) { starts.Add(cells.Count); if (prev >= 0) next[prev] = made; next.Add(-1); prev = made; made++; }
                if (!map.ContainsKey(ci)) { map[ci] = made - 1; }
                cells.Add(ci); tOf.Add(made - 1);
            }
        }
        var net = new RoadNet { Cells = cells.ToArray(), TramoOfCell = tOf.ToArray(), TramoStart = starts.ToArray(), NextTramoInRoad = next.ToArray(), Tramos = starts.Count };
        var ea = new List<int>(); var eb = new List<int>();
        for (int i = 0; i < net.Cells.Length; i++)
        {
            int ti = net.TramoOfCell[i]; int ci = net.Cells[i];
            foreach (int nb in new[] { ci + 1, ci - 1, ci + t.Nx, ci - t.Nx })
                if (map.TryGetValue(nb, out int tj) && tj != ti && ti < tj) { ea.Add(ti); eb.Add(tj); }
            if (net.NextTramoInRoad[ti] >= 0 && i + 1 < net.Cells.Length && net.TramoOfCell[i + 1] != ti) { ea.Add(ti); eb.Add(net.NextTramoInRoad[ti]); }
        }
        net.EdgeA = ea.ToArray(); net.EdgeB = eb.ToArray();
        return net;
    }

    private static void Evaluate(RoadNet net, float[] depth, bool[] cut, int[]? tramoTile, Water? dirtyFromWater = null)
    {
        // hysteresis: a tramo that was cut stays cut until the depth falls under VadeableHyst
        for (int ti = 0; ti < net.Tramos; ti++)
        {
            if (tramoTile != null && dirtyFromWater != null && !dirtyFromWater.TileActive(tramoTile[ti])) continue;
            int s = net.TramoStart[ti], e = ti + 1 < net.Tramos ? net.TramoStart[ti + 1] : net.Cells.Length;
            float thr = cut[ti] ? VadeableHyst : Vadeable; bool blocked = false;
            for (int i = s; i < e; i++) if (depth[net.Cells[i]] > thr) { blocked = true; break; }
            cut[ti] = blocked;
        }
    }

    private static (int comps, int islands) Components(RoadNet net, bool[] cut, int tramos)
    {
        var parent = new int[tramos]; for (int i = 0; i < tramos; i++) parent[i] = i;
        int Find(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
        for (int e = 0; e < net.EdgeA.Length; e++)
            if (!cut[net.EdgeA[e]] && !cut[net.EdgeB[e]]) { int ra = Find(net.EdgeA[e]), rb = Find(net.EdgeB[e]); if (ra != rb) parent[ra] = rb; }
        var size = new Dictionary<int, int>();
        for (int i = 0; i < tramos; i++) if (!cut[i]) { int r = Find(i); size[r] = size.GetValueOrDefault(r) + 1; }
        int largest = size.Count == 0 ? 0 : size.Values.Max();
        return (size.Count, size.Count == 0 ? 0 : size.Count(kv => kv.Value != largest));
    }

    private static int Flooded(Terrain t, float[] d, float visible, out long wet)
    {
        // BFS from channel cells over cells with visible water: cost of the Inundado rule over the real wet set
        int n = t.Nx; var seen = new HashSet<int>(); var q = new Queue<int>(); wet = 0;
        for (int y = 0; y < t.Ny; y++) for (int x = 0; x < t.Nx; x += 1)
            { /* scan only a band around the centreline */ if (MathF.Abs(y * t.Cell - t.CentreY[x]) > 300f) continue; if (d[(long)y * n + x] > visible) { wet++; } }
        for (int x = 0; x < t.Nx; x++) { int y = (int)(t.CentreY[x] / t.Cell); int i = y * n + x; if (d[i] > visible && seen.Add(i)) q.Enqueue(i); }
        while (q.Count > 0)
        {
            int i = q.Dequeue(); int x = i % n, y = i / n;
            foreach (var (nx, ny) in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
            { if (nx < 0 || ny < 0 || nx >= n || ny >= t.Ny) continue; int j = ny * n + nx; if (d[j] > visible && seen.Add(j)) q.Enqueue(j); }
        }
        return seen.Count;
    }

    private static int LabelGrid(Terrain t, float[] d, out int largest)
    {
        int n = t.Nx, m = t.Ny; var parent = new int[(long)n * m];
        for (int i = 0; i < parent.Length; i++) parent[i] = -1;
        int Find(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
        float maxStep = MathF.Tan(30f * MathF.PI / 180f) * t.Cell;
        for (int y = 0; y < m; y++) for (int x = 0; x < n; x++)
            {
                int i = y * n + x; if (d[i] > Vadeable) continue; parent[i] = i;
                if (x > 0 && parent[i - 1] >= 0 && MathF.Abs(t.Z[i] - t.Z[i - 1]) <= maxStep) { int a = Find(i), b = Find(i - 1); if (a != b) parent[a] = b; }
                if (y > 0 && parent[i - n] >= 0 && MathF.Abs(t.Z[i] - t.Z[i - n]) <= maxStep) { int a = Find(i), b = Find(i - n); if (a != b) parent[a] = b; }
            }
        var count = new Dictionary<int, int>();
        for (int i = 0; i < parent.Length; i++) if (parent[i] >= 0) { int r = Find(i); count[r] = count.GetValueOrDefault(r) + 1; }
        largest = count.Values.Max(); return count.Count;
    }

    private static bool[] MakeWallBlock(Terrain t, bool gap)
    {
        var b = new bool[(long)t.Nx * t.Ny]; int xw = t.Nx / 2;
        for (int y = 0; y < t.Ny; y++) { if (gap && y > t.Ny - 4) continue; b[y * t.Nx + xw] = true; b[y * t.Nx + xw + 1] = true; }
        return b;
    }

    private static (bool connected, long visited) LockStepBfs(Terrain t, float[] d, bool[] blocked, int ax, int ay, int bx, int by)
    {
        int n = t.Nx; int src = ay * n + ax, dst = by * n + bx;
        var mark = new byte[(long)n * t.Ny]; // 1 = from A, 2 = from B
        var qa = new Queue<int>(); var qb = new Queue<int>(); qa.Enqueue(src); qb.Enqueue(dst); mark[src] = 1; mark[dst] = 2; long visited = 2;
        float maxStep = MathF.Tan(30f * MathF.PI / 180f) * t.Cell;
        bool Expand(Queue<int> q, byte me)
        {
            int cnt = q.Count;
            for (int k = 0; k < cnt; k++)
            {
                int i = q.Dequeue(); int x = i % n, y = i / n;
                foreach (var (nx, ny) in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                {
                    if (nx < 0 || ny < 0 || nx >= n || ny >= t.Ny) continue; int j = ny * n + nx;
                    if (blocked[j] || d[j] > Vadeable || MathF.Abs(t.Z[i] - t.Z[j]) > maxStep) continue;
                    if (mark[j] == 0) { mark[j] = me; q.Enqueue(j); visited++; }
                    else if (mark[j] != me) return true;
                }
            }
            return false;
        }
        while (qa.Count > 0 && qb.Count > 0)
        {
            if (Expand(qa, 1)) return (true, visited);
            if (Expand(qb, 2)) return (true, visited);
        }
        return (false, visited);
    }

    private static int[][] BuildRoutes(RoadNet net, int tramos, int count, int len, uint seed)
    {
        var rng = new Rng(seed ^ 0x5151u); var r = new int[count][];
        for (int k = 0; k < count; k++)
        {
            var list = new List<int>(len); int cur = (int)(rng.NextFloat() * tramos);
            for (int s = 0; s < len; s++) { list.Add(cur); int nx = net.NextTramoInRoad[cur]; cur = nx >= 0 ? nx : (int)(rng.NextFloat() * tramos); }
            r[k] = list.ToArray();
        }
        return r;
    }

    private static int ScanInvalid(int[][] routes, bool[] changed)
    {
        int inv = 0; foreach (var r in routes) { foreach (int t in r) if (changed[t]) { inv++; break; } }
        return inv;
    }

    private static List<int>[] BuildIndex(int[][] routes, int tramos)
    {
        var idx = new List<int>[tramos];
        for (int k = 0; k < routes.Length; k++) foreach (int t in routes[k]) (idx[t] ??= new List<int>()).Add(k);
        return idx;
    }

    private static int IndexInvalid(List<int>[] idx, List<int> changed, int routes)
    {
        var mark = new bool[routes]; int inv = 0;
        foreach (int c in changed) { var l = idx[c]; if (l == null) continue; foreach (int k in l) if (!mark[k]) { mark[k] = true; inv++; } }
        return inv;
    }
}
