// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-6 ¿qué algoritmo, vecindad y caché sostienen las rutas de 1.000 colonos en 4 M y 16 M de celdas? / Fecha: 2026-12-02
// Synthetic colony (roads, footbridges, buildings, fences) and one day of route requests for 1,000 colonists.
namespace Rutas;

public readonly record struct Req(int Col, int Src, int Dst, byte Motive);   // motive: 1 need, 2 work, 3 haul, 4 leisure, 5 replan

public sealed class Colony
{
    public readonly Nav G; public readonly RP P; public readonly int Cx, Cy;
    public readonly List<int> Home = new(), Work = new(), Comedor = new(), Almacen = new();
    public int RoadCells, BridgeCells, WallFaces;
    public readonly List<(int x, int y, int s)> Rects = new();   // building footprints (SP-6b: flooded-building check of ADR-0015 D7)
    Xs rng;

    /// <summary>SP-6b: cells of the road finished in the middle of the day (dry, free, not yet road). Not painted here.</summary>
    public List<int> NewRoadCells()
    {
        var g = G; var set = new SortedSet<int>(); double a = P.camino_nuevo_angulo_grados * Math.PI / 180, ux = Math.Cos(a), uy = Math.Sin(a);
        int t0 = (int)(P.camino_nuevo_desde_m / 2) * 2, t1 = (int)((P.camino_nuevo_desde_m + P.camino_nuevo_largo_m) / 2) * 2;
        for (int t = t0; t <= t1; t++)
            for (int j = 0; j < 2; j++)
                for (int i = 0; i < 2; i++)
                {
                    int px = Cx + (int)Math.Round(ux * t / 2.0) + i, py = Cy + (int)Math.Round(uy * t / 2.0) + j;
                    if ((uint)px >= (uint)g.W || (uint)py >= (uint)g.W) continue;
                    int c = py * g.W + px; if (g.Road[c] == 0 && g.Occ[c] != 1 && g.WaterDepth[c] <= 0) set.Add(c);
                }
        return set.ToList();
    }

    /// <summary>SP-6c: colonists spread evenly over the houses (≈ 2.9 per house with 1,000 and 350).</summary>
    public int HomeOf(int col) => Home[(int)((long)col * Home.Count / P.colonos)];

    /// <summary>SP-6d: where each colonist is when its leisure band starts (its work cell; porters, wherever their last trip ended).</summary>
    public int[] LeisureStartPos = [];

    public List<int> FootbridgeCells() { var l = new List<int>(); for (int c = 0; c < G.N; c++) if (G.Road[c] == 2) l.Add(c); return l; }

    public Colony(Nav g, int startCell, ulong seed)
    {
        G = g; P = g.Rp; Cx = startCell % g.W; Cy = startCell / g.W; rng = new Xs(seed);
        Roads();
        Place(Comedor, P.comedores, 5, 20, 120, false);
        Place(Almacen, P.almacenes, 5, 20, 140, false);
        Place(Home, P.casas, 3, 10, P.radio_casas_m, true);
        Place(Work, P.puestos, 4, P.radio_puestos_min_m, P.radio_puestos_max_m, false);
        g.Freeze();
    }

    void Paint(int x, int y)
    {
        var g = G;
        for (int j = 0; j < 2; j++)
            for (int i = 0; i < 2; i++)
            {
                int px = x + i, py = y + j; if ((uint)px >= (uint)g.W || (uint)py >= (uint)g.W) continue;
                int c = py * g.W + px; if (g.Road[c] != 0) continue;
                if (g.WaterDepth[c] > 0) { g.Road[c] = 2; BridgeCells++; } else { g.Road[c] = 1; RoadCells++; }
                g.Slow[c] = g.SlowRoad;
            }
    }

    void Roads()
    {
        int len = (int)(P.largo_radial_m / 2);
        for (int k = 0; k < P.caminos_radiales; k++)
        {
            double a = (k * 360.0 / P.caminos_radiales + 10) * Math.PI / 180, ux = Math.Cos(a), uy = Math.Sin(a);
            for (int t = 0; t <= len * 2; t++) Paint(Cx + (int)Math.Round(ux * t / 2.0), Cy + (int)Math.Round(uy * t / 2.0));
        }
        foreach (int r in new[] { 50, 115 })
            for (int t = 0; t < r * 16; t++) { double a = t * 2 * Math.PI / (r * 16); Paint(Cx + (int)Math.Round(Math.Cos(a) * r), Cy + (int)Math.Round(Math.Sin(a) * r)); }
    }

    bool FreeRect(int x, int y, int w, int h)
    {
        var g = G; if (x < 3 || y < 3 || x + w + 3 >= g.W || y + h + 3 >= g.W) return false;
        for (int j = y - 2; j < y + h + 3; j++)
            for (int i = x - 2; i < x + w + 2; i++)
            {
                int c = j * g.W + i; if (g.Slow[c] == 0 || g.Road[c] != 0 || g.Occ[c] != 0 || g.WaterDepth[c] > 0) return false;
            }
        return true;
    }

    void Place(List<int> doors, int count, int size, double rMinM, double rMaxM, bool fences)
    {
        var g = G; int tries = 0;
        while (doors.Count < count && tries++ < count * 400)
        {
            double a = rng.Dbl() * 2 * Math.PI, r = Math.Sqrt(rMinM * rMinM + rng.Dbl() * (rMaxM * rMaxM - rMinM * rMinM)) / 2;
            int x = Cx + (int)(Math.Cos(a) * r), y = Cy + (int)(Math.Sin(a) * r);
            if (!FreeRect(x, y, size, size)) continue;
            for (int j = y; j < y + size; j++) for (int i = x; i < x + size; i++) { int c = j * g.W + i; g.Occ[c] = 1; g.Slow[c] = 0; }
            Rects.Add((x, y, size));
            int doorX = x + size / 2, door = (y + size) * g.W + doorX; g.Occ[door] = 2; doors.Add(door);
            // reserve the plot so buildings do not touch
            for (int j = y - 2; j < y + size + 3; j++) for (int i = x - 2; i < x + size + 2; i++) { int c = j * g.W + i; if (g.Occ[c] == 0) g.Occ[c] = 2; }
            if (fences && doors.Count % 5 == 0)
            {
                int xa = x - 2, xb = x + size + 2, ya = y - 2, yb = y + size + 2;   // the door cell (row y + size) is inside
                for (int i = xa; i < xb; i++) { g.Wall[(ya - 1) * g.W + i] |= 2; WallFaces++; if (i != doorX) { g.Wall[(yb - 1) * g.W + i] |= 2; WallFaces++; } }
                for (int j = ya; j < yb; j++) { g.Wall[j * g.W + xa - 1] |= 1; g.Wall[j * g.W + xb - 1] |= 1; WallFaces += 2; }
            }
        }
        if (doors.Count < count) throw new InvalidOperationException($"placed {doors.Count} of {count} buildings");
    }

    int RandomWalkable(int ax, int ay, double rMinM, double rMaxM)
    {
        for (int t = 0; t < 6; t++)
        {
            double a = rng.Dbl() * 2 * Math.PI, r = Math.Sqrt(rMinM * rMinM + rng.Dbl() * (rMaxM * rMaxM - rMinM * rMinM)) / 2;
            int x = ax + (int)(Math.Cos(a) * r), y = ay + (int)(Math.Sin(a) * r);
            if ((uint)x >= (uint)G.W || (uint)y >= (uint)G.W) continue;
            int c = y * G.W + x; if (G.SlowDry[c] != 0) return c;
        }
        return -1;
    }

    /// <summary>One day (1,440 steps of 60 s) of route requests. Bursts: 06:00, 07:00, 13:00, 14:00, 18:00 (leisure), 20:00, 21:00; haulers all day; storm replans.</summary>
    public List<Req>[] Day()
    {
        int n = P.colonos; var day = new List<Req>[1440]; for (int i = 0; i < 1440; i++) day[i] = new List<Req>();
        var pos = new int[n]; var home = new int[n]; var work = new int[n]; var com = new int[n]; var porter = new bool[n];
        int shiftStag = Math.Max(1, P.shift_stagger_steps), leisStag = Math.Max(1, P.leisure_stagger_steps);
        for (int i = 0; i < n; i++)
        {
            home[i] = HomeOf(i); work[i] = Work[rng.Int(Work.Count)]; com[i] = Comedor[(i / 4) % Comedor.Count];
            porter[i] = i % P.porteador_cada == 0; pos[i] = home[i];
        }
        // SP-6d: each colonist works at a walkable cell near the door of its workplace (a small exploitation zone), not on the door itself
        for (int i = 0; i < n; i++) { int c = RandomWalkable(work[i] % G.W, work[i] / G.W, 0, P.puesto_dispersion_m); if (c >= 0) work[i] = c; }
        void Go(int step, int i, int dst, byte motive) { if (dst < 0 || dst == pos[i]) return; day[step].Add(new Req(i, pos[i], dst, motive)); pos[i] = dst; }
        void All(int step, Func<int, int> dst, byte motive) { for (int i = 0; i < n; i++) Go(step, i, dst(i), motive); }

        All(360, i => com[i], 1);
        for (int i = 0; i < n; i++) Go(420 + i % shiftStag, i, work[i], 2);   // SP-6c: shift stagger of R1 (colonos/trabajo rule 20)
        Haul(421, 780);
        All(780, i => com[i], 1);
        for (int i = 0; i < n; i++) Go(840 + i % shiftStag, i, work[i], 2);
        Haul(841, P.leisure_start_step);
        // SP-6d: leisure is decided by the router (R25: around where the colonist is); here only where each one is when it starts.
        // The canteen request of leisure_end_step leaves from where leisure left the colonist (the router overrides its source).
        LeisureStartPos = (int[])pos.Clone(); _ = leisStag;
        All(P.leisure_end_step, i => com[i], 1);
        All(1260, i => home[i], 1);
        return day;

        void Haul(int from, int to)
        {
            var t = new int[n]; for (int i = 0; i < n; i++) t[i] = from + i % shiftStag + rng.Int(5);   // a porter starts after its own staggered shift entry
            for (int step = from; step < to; step++)
                for (int i = 0; i < n; i++)
                {
                    if (!porter[i] || t[i] != step) continue;
                    int dst; bool atStore = Almacen.Contains(pos[i]);
                    if (!atStore) dst = Almacen[rng.Int(Almacen.Count)];
                    else if (rng.Int(5) == 0) dst = RandomWalkable(Cx, Cy, 20, P.monton_suelto_radio_m);
                    else dst = Work[rng.Int(Work.Count)];
                    Go(step, i, dst, 3); t[i] = step + 3 + rng.Int(5);
                }
        }
    }
}
