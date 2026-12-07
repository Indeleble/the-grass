// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-1 ¿la técnica del esqueleto da el valle de la especificación y cabe en 60 s? / Fecha: 2026-12-01
// Per-chunk passes (pure functions of the cell and the skeleton) and the global remate.
using System.Diagnostics;

namespace Gen;

public struct CellOut { public int H; public int Clip; public byte Form, Level, Flags; public int SDm, DCm; }

public sealed partial class World
{
    static int Pri(byte f) => f == (byte)F.Escarpe ? (int)F.Terraza : f;
    static void SetForm(ref CellOut c, F f) { if (c.Form == 0 || Pri((byte)f) < Pri(c.Form)) { c.Form = (byte)f; if (f != F.Terraza && f != F.Escarpe) c.Level = 0; } }

    // ---------------- Candidates per chunk ----------------
    public void BuildCandidates()
    {
        double hd = Chunk * Cell / 2 * 1.4142135623730951;
        Parallel.For(0, NC, new ParallelOptions { MaxDegreeOfParallelism = Threads }, c => ChunkCandidates(c, hd));
    }

    void ChunkCandidates(int c, double hd)
    {
        int ci = c % CW, cj = c / CW;
        double cx = (ci + 0.5) * Chunk * Cell, cy = (cj + 0.5) * Chunk * Cell;
        var cand = Ax.Candidates(cx, cy, hd, out double dmin);
        Far[c] = dmin - hd > SFar;
        Cand[c] = Far[c] ? Array.Empty<int>() : cand;
        if (Ch != null) ChunkChannelCandidates(c, hd, dmin);
    }

    public int[] ChunkOrderList()
    {
        var l = Enumerable.Range(0, NC).ToArray();
        if (ChunkOrder == "inverso") Array.Reverse(l);
        else if (ChunkOrder == "barajado")
        {
            ulong pur = KeyedRandom.Purpose("spike.orden");
            var keys = l.Select(c => Rnd.Bits(pur, (ulong)c, OrderSalt)).ToArray();
            Array.Sort(keys, l);
        }
        return l;
    }

    void ForChunks(Action<int> body)
    {
        var order = ChunkOrderList();
        if (Threads == 1) { foreach (int c in order) { body(c); Ctx.Check(); } return; }
        Parallel.ForEach(order, new ParallelOptions { MaxDegreeOfParallelism = Threads }, c => { body(c); Ctx.Check(); });
    }

    // ---------------- Pass 1: relief, pieces, features (rules 2–4) ----------------
    public CellOut ComputeCell(int i, int j, int[] cand, bool far, int[]? chCand = null)
    {
        var p = Pm; var o = new CellOut();
        double x = (i + 0.5) * Cell, y = (j + 0.5) * Cell, h;
        if (far)
        {
            o.Form = (byte)F.Meseta; o.SDm = 999999; o.DCm = 999999;
            h = HmAbs + p.tec_ruido_meseta_m * p.ruido_amplificador * Noise.Coarse(x, y) + p.tec_ruido_fino_m * p.ruido_amplificador * Noise.Fine(x, y);
        }
        else
        {
            var pr = Ax.Project(x, y, cand);
            int side = pr.S >= 0 ? 1 : -1; double sa = Math.Abs(pr.S);
            o.SDm = (int)Math.Round(pr.S * 10);
            var b = BandsAt(pr.T, side);
            h = Profile(sa, pr.T, b, out F f, out byte lv, out bool sand);
            double dch = sa;
            if (Ch != null)
            {
                // SP-1b (b): channel cells by distance to the channel polyline; the rest of the lecho at the valley bed + depth
                if (chCand != null && chCand.Length > 0 && sa <= wb + 30)
                {
                    var pc = Ch.Project(x, y, chCand); dch = Math.Abs(pc.S);
                    if (f == F.Cauce || f == F.Lecho)
                    {
                        if (dch <= wc) { f = F.Cauce; h = Ch.ZAt(pc.T); }
                        else { f = F.Lecho; h = Ax.ZAt(pr.T) + P0; }
                    }
                }
                else if (f == F.Cauce) { f = F.Lecho; h = Ax.ZAt(pr.T) + P0; }
            }
            o.DCm = (int)Math.Round(dch * 10);
            o.Form = (byte)f; o.Level = lv;
            if (sand) o.Flags |= (byte)Fl.Arena;
            NoiseAmp(sa, b, out double ca, out double fa);
            if (ca > 0) h += ca * p.ruido_amplificador * Noise.Coarse(x, y);
            if (fa > 0) h += fa * p.ruido_amplificador * Noise.Fine(x, y);
            if (f == F.Cauce) o.Flags |= (byte)Fl.Pieza;
            if (f == F.Lecho && dch <= wc + p.separacion_nodos_min_m) o.Flags |= (byte)(Fl.Pieza | Fl.Orilla);
            if (f == F.Escarpe && lv == 1 && side == Ax.OuterSign && Math.Abs(pr.T - TApex) <= p.tec_curva_inicio_semilongitud_m) o.Flags |= (byte)(Fl.Pieza | Fl.CurvaEscarpe);
        }
        double dsx = x - StartX, dsy = y - StartY;
        if (dsx * dsx + dsy * dsy <= p.radio_inicio_llano_m * p.radio_inicio_llano_m) o.Flags |= (byte)(Fl.Pieza | Fl.Rellano);

        // features, fixed order: ramblas, meanders, charca, connection
        foreach (var s in Ramblas)
        {
            if (x < s.MinX || x > s.MaxX || y < s.MinY || y > s.MaxY) continue;
            if (s.Project(x, y, out double q, out double r) && r <= s.HalfW)
            {
                double hz = s.BedAt(q) + Math.Max(0, r - s.HalfBottom) * s.TanWall;
                if (hz < h) h = hz; SetForm(ref o, F.Rambla);
            }
        }
        foreach (var a in Meanders)
        {
            if (x < a.MinX || x > a.MaxX || y < a.MinY || y > a.MaxY) continue;
            double d = a.Dist(x, y);
            if (d <= a.HalfBottom + a.WallW)
            {
                double hz = a.Bottom + Math.Max(0, d - a.HalfBottom) * a.TanWall;
                if (hz < h) { h = hz; SetForm(ref o, F.Meandro); }
                else if (d <= a.HalfBottom) SetForm(ref o, F.Meandro);
            }
        }
        {
            var a = Charca;
            if (!(x < a.MinX || x > a.MaxX || y < a.MinY || y > a.MaxY))
            {
                double d = a.Dist(x, y);
                if (d <= a.HalfBottom + a.WallW)
                {
                    double hz = a.Bottom + Math.Max(0, d - a.HalfBottom) * a.TanWall;
                    if (hz < h) { h = hz; SetForm(ref o, F.Charca); o.Flags |= (byte)Fl.Pieza; }
                    else if (d <= a.HalfBottom) { SetForm(ref o, F.Charca); o.Flags |= (byte)Fl.Pieza; }
                }
            }
            var s = Conexion;
            if (!(x < s.MinX || x > s.MaxX || y < s.MinY || y > s.MaxY) && s.Project(x, y, out double q2, out double r2) && r2 <= s.HalfW)
            {
                if (s.Zr[0] < h) h = s.Zr[0];
                SetForm(ref o, F.Conexion); o.Flags |= (byte)Fl.Pieza;
            }
        }
        int hu = Units.Q(h);
        if ((o.Flags & (byte)Fl.Pieza) == 0)
        {
            int max = Units.Q(p.altura_max_m);
            if (hu > max) { o.Clip = max - hu; hu = max; }
        }
        o.H = hu;
        return o;
    }

    readonly object _clipLock = new();
    List<(int cell, int d)>[] _clipByChunk = [];

    void Pass1()
    {
        _clipByChunk = new List<(int, int)>[NC];
        ForChunks(c =>
        {
            int ci = c % CW, cj = c / CW; var clips = new List<(int, int)>();
            for (int j = cj * Chunk; j < cj * Chunk + Chunk; j++)
                for (int i = ci * Chunk; i < ci * Chunk + Chunk; i++)
                {
                    var o = ComputeCell(i, j, Cand[c], Far[c], Ch != null ? ChCand[c] : null);
                    int k = j * W + i;
                    H[k] = o.H; Form[k] = o.Form; Level[k] = o.Level; Flags[k] = o.Flags; SDm[k] = o.SDm; DCm[k] = o.DCm;
                    if (o.Clip != 0) clips.Add((k, o.Clip));
                }
            _clipByChunk[c] = clips;
        });
    }

    // ---------------- Outcrops (rule 3 start outcrop; rule 4 density) ----------------
    public int OutcropTarget; public double OutcropAreaKm2;

    void PlaceOutcrops()
    {
        var p = Pm; ulong pur = KeyedRandom.Purpose("generacion.afloramiento");
        long area = 0; for (int k = 0; k < N; k++) if (Form[k] == (byte)F.Ladera || Form[k] == (byte)F.Meseta) area++;
        OutcropAreaKm2 = area * Cell * Cell / 1e6;
        OutcropTarget = (int)Math.Round(p.afloramientos_por_km2 * OutcropAreaKm2, MidpointRounding.AwayFromZero);
        // start outcrop: nearest slope to the start, outer bank
        var (nx, ny) = Ax.NormalAt(Ax.Apex);
        var b = BandsAt(TApex, Ax.OuterSign);
        double R0 = Rnd.Range(pur, 12, 18, 1), V0 = Rnd.Range(pur, p.volumen_afloramiento_inicio_min_m3 * 1.1, Math.Min(p.volumen_afloramiento_max_m3 * 0.95, p.volumen_afloramiento_inicio_min_m3 * 2.2), 2);
        double s0 = b.SL + 25 + R0;
        var st = new Outcrop { Id = 0, Start = true, R = R0, H0 = 2 * V0 / (DetMath.Pi * R0 * R0), Cx = Ax.X[Ax.Apex] + Ax.OuterSign * nx * s0, Cy = Ax.Y[Ax.Apex] + Ax.OuterSign * ny * s0 };
        Outcrops.Add(st);
        // others: jittered 100 m tiles ranked by key
        int nt = (int)(p.tamano_mapa_m / 100);
        var cands = new List<(ulong key, double x, double y)>();
        for (int tj = 0; tj < nt; tj++) for (int ti = 0; ti < nt; ti++)
            {
                ulong tile = (ulong)(tj * nt + ti);
                double x = ti * 100 + 100 * Rnd.Unit(pur, tile, 1), y = tj * 100 + 100 * Rnd.Unit(pur, tile, 2);
                cands.Add((Rnd.Bits(pur, tile, 3), x, y));
            }
        cands.Sort((a, c) => a.key.CompareTo(c.key));
        foreach (var (key, x, y) in cands)
        {
            if (Outcrops.Count >= OutcropTarget) break;
            int id = Outcrops.Count;
            double R = Rnd.Range(pur, 10, 22, key, 1);
            if (x < R + 4 || y < R + 4 || x > p.tamano_mapa_m - R - 4 || y > p.tamano_mapa_m - R - 4) continue;
            bool ok = true;
            for (int a = 0; a < 5 && ok; a++)
            {
                double px = x + (a == 1 ? R : a == 2 ? -R : 0), py = y + (a == 3 ? R : a == 4 ? -R : 0);
                byte f = Form[CellAt(px, py)]; ok = f == (byte)F.Ladera || f == (byte)F.Meseta;
            }
            if (!ok) continue;
            if (Ramblas.Any(r => SegPointDist(r, x, y) < R + r.HalfW + 40)) continue;
            if (Outcrops.Any(o => (o.Cx - x) * (o.Cx - x) + (o.Cy - y) * (o.Cy - y) < 150.0 * 150.0)) continue;
            double V = Rnd.Range(pur, p.volumen_afloramiento_min_m3 * 1.05, p.volumen_afloramiento_max_m3 * 0.95, key, 2);
            Outcrops.Add(new Outcrop { Id = id, R = R, H0 = 2 * V / (DetMath.Pi * R * R), Cx = x, Cy = y });
        }
    }

    public int CellAt(double x, double y) { int i = Math.Clamp((int)Math.Floor(x / Cell), 0, W - 1), j = Math.Clamp((int)Math.Floor(y / Cell), 0, W - 1); return j * W + i; }

    public int DomeAt(Outcrop o, int i, int j)
    {
        double x = (i + 0.5) * Cell - o.Cx, y = (j + 0.5) * Cell - o.Cy, r2 = x * x + y * y, R2 = o.R * o.R;
        return r2 >= R2 ? 0 : Units.Q(o.H0 * (1 - r2 / R2));
    }

    void Pass2()
    {
        ForChunks(c =>
        {
            int ci = c % CW, cj = c / CW;
            double x0 = ci * Chunk * Cell, y0 = cj * Chunk * Cell, x1 = x0 + Chunk * Cell, y1 = y0 + Chunk * Cell;
            foreach (var o in Outcrops)
            {
                if (o.Cx + o.R < x0 || o.Cx - o.R > x1 || o.Cy + o.R < y0 || o.Cy - o.R > y1) continue;
                for (int j = cj * Chunk; j < cj * Chunk + Chunk; j++)
                    for (int i = ci * Chunk; i < ci * Chunk + Chunk; i++)
                    {
                        int d = DomeAt(o, i, j); if (d <= 0) continue;
                        int k = j * W + i; H[k] += d; Base[k] += d;
                        if (Pri((byte)F.Aflor) < Pri(Form[k])) { Form[k] = (byte)F.Aflor; Level[k] = 0; }
                        if (o.Start && d > Eps8) Flags[k] |= (byte)Fl.Pieza; // SP-1b edge fix: the rim thinner than ε is not part of the piece
                    }
            }
        });
        // deterministic outcrop cell lists (canonical order)
        foreach (var o in Outcrops)
        {
            int i0 = Math.Max(0, (int)((o.Cx - o.R) / Cell) - 1), i1 = Math.Min(W - 1, (int)((o.Cx + o.R) / Cell) + 1);
            int j0 = Math.Max(0, (int)((o.Cy - o.R) / Cell) - 1), j1 = Math.Min(W - 1, (int)((o.Cy + o.R) / Cell) + 1);
            for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++)
                {
                    int d = DomeAt(o, i, j); if (d <= 0) continue;
                    int k = j * W + i; o.Cells.Add(k); o.BaseU.Add(H[k] - d); o.VolumeCm3 += (long)d * 400; // 0.1 mm × 4 m² = 400 cm³
                }
        }
    }

    // ---------------- Remate: drainage (priority-flood + ε, Barnes et al. 2014) ----------------
    public int Eps4, Eps8; public int[] PieceViolByForm = new int[13]; public List<int> PieceViolCells = new(); public int DrainPasses;

    static bool IsSink(byte f) => f == (byte)F.Cauce || f == (byte)F.Conexion || f == (byte)F.Charca || f == (byte)F.Meandro;

    void Drain()
    {
        if (Pm.tec_drenaje_modo != 0) { DrainBreach(Pm.tec_drenaje_modo == 2); return; }
        double tanD = DetMath.TanDeg(Pm.pendiente_drenaje_min_grados);
        Eps4 = (int)Math.Ceiling(Cell * tanD * Units.PerMetre); Eps8 = (int)Math.Ceiling(Cell * 1.4142135623730951 * tanD * Units.PerMetre);
        // Priority-flood with a finite ε (variant of Barnes et al. 2014): cells are finalised in increasing order of their FINAL
        // height (raised cells re-enter the priority queue; a FIFO "pit" queue is only valid for an infinitesimal ε). A cell
        // lower than the cell that reaches it has no other outlet: it is raised to parent + ε (ε by neighbour distance).
        // A cell at or above its parent keeps its height. Result: no depression left, ε gradient inside the filled ones,
        // and slopes with their own outlet are never touched (they are reached first from below).
        DrainPasses = 1;
        var closed = new bool[N];
        var open = new PriorityQueue<int, long>(1 << 16);
        for (int k = 0; k < N; k++) if (IsSink(Form[k])) { closed[k] = true; open.Enqueue(k, ((long)H[k] << 25) | (uint)k); }
        int iter = 0;
        while (open.Count > 0)
        {
            int c = open.Dequeue();
            if ((++iter & 0xFFFF) == 0) Ctx.Check();
            int ci = c % W, cj = c / W, hc = H[c];
            for (int dj = -1; dj <= 1; dj++)
                for (int di = -1; di <= 1; di++)
                {
                    if (di == 0 && dj == 0) continue;
                    int ni = ci + di, nj = cj + dj;
                    if ((uint)ni >= (uint)W || (uint)nj >= (uint)W) continue;
                    int n = nj * W + ni; if (closed[n]) continue;
                    closed[n] = true;
                    if (H[n] < hc)
                    {
                        if ((Flags[n] & (byte)Fl.Pieza) != 0) { PieceRaiseViolations++; PieceViolByForm[Form[n]]++; if (PieceViolCells.Count < 20) PieceViolCells.Add(n); }
                        else { H[n] = hc + (di != 0 && dj != 0 ? Eps8 : Eps4); DrainRaised++; }
                    }
                    open.Enqueue(n, ((long)H[n] << 25) | (uint)n);
                }
        }
    }
    public List<int> DrainRoundsLog = new();
    public int DrainLowered, BreachFails, BreachOk;

    /// <summary>SP-1b D1/D2: priority-flood that, when it reaches a cell lower than its spill, lowers the path back to the outlet
    /// (each cell ≤ the next upstream − ε) instead of raising the cell. Pieces and outlets are never lowered: then it fills (D0).
    /// D2 (hybrid): breach only if no cell drops more than tec_rotura_max_m below its pre-remate height; else fill.</summary>
    void DrainBreach(bool hybrid)
    {
        double tanD = DetMath.TanDeg(Pm.pendiente_drenaje_min_grados);
        Eps4 = (int)Math.Ceiling(Cell * tanD * Units.PerMetre); Eps8 = (int)Math.Ceiling(Cell * 1.4142135623730951 * tanD * Units.PerMetre);
        int maxLower = hybrid ? Units.Q(Pm.tec_rotura_max_m) : int.MaxValue;
        var closed = new bool[N]; var parent = new int[N]; Array.Fill(parent, -1);
        var open = new PriorityQueue<int, long>(1 << 16);
        for (int k = 0; k < N; k++) if (IsSink(Form[k])) { closed[k] = true; open.Enqueue(k, ((long)H[k] << 25) | (uint)k); }
        var path = new List<(int cell, int h)>();
        int EpsBetween(int a, int b) => (a % W != b % W && a / W != b / W) ? Eps8 : Eps4;
        int iter = 0;
        while (open.Count > 0)
        {
            int c = open.Dequeue();
            if ((++iter & 0xFFFF) == 0) Ctx.Check();
            int ci = c % W, cj = c / W;
            for (int dj = -1; dj <= 1; dj++)
                for (int di = -1; di <= 1; di++)
                {
                    if (di == 0 && dj == 0) continue;
                    int ni = ci + di, nj = cj + dj;
                    if ((uint)ni >= (uint)W || (uint)nj >= (uint)W) continue;
                    int n = nj * W + ni; if (closed[n]) continue;
                    closed[n] = true; parent[n] = c;
                    if (H[n] < H[c])
                    {
                        // try to breach: walk c → parent … lowering each cell to (downhill neighbour's required height)
                        path.Clear(); bool ok = true; int req = H[n] - EpsBetween(n, c), m = c;
                        while (true)
                        {
                            if (H[m] <= req) break;
                            if (IsSink(Form[m]) || (Flags[m] & (byte)Fl.Pieza) != 0 || (hybrid && Base[m] - req > maxLower) || path.Count > 20000) { ok = false; break; }
                            path.Add((m, req));
                            int pm = parent[m]; if (pm < 0) { ok = false; break; }
                            req -= EpsBetween(m, pm); m = pm;
                        }
                        if (ok) { foreach (var (cell, h) in path) { H[cell] = h; DrainLowered++; } BreachOk++; }
                        else
                        {
                            BreachFails++;
                            if ((Flags[n] & (byte)Fl.Pieza) != 0) { PieceRaiseViolations++; PieceViolByForm[Form[n]]++; if (PieceViolCells.Count < 20) PieceViolCells.Add(n); }
                            else { H[n] = H[c] + EpsBetween(n, c); DrainRaised++; }
                        }
                    }
                    open.Enqueue(n, ((long)H[n] << 25) | (uint)n);
                }
        }
    }

    void BuildRegistro()
    {
        var cells = new List<int>(); var delta = new List<int>(); var clip = new List<int>(); var type = new List<byte>();
        var clipMap = new Dictionary<int, int>();
        for (int c = 0; c < NC; c++) foreach (var (k, d) in _clipByChunk[c]) clipMap[k] = d; // lookup only; registro is built in cell order
        for (int k = 0; k < N; k++)
        {
            if ((k & 0xFFFF) == 0) Ctx.Check();
            int dd = H[k] - Base[k]; clipMap.TryGetValue(k, out int dc);
            if (dd == 0 && dc == 0) continue;
            cells.Add(k); delta.Add(dd); clip.Add(dc); type.Add((byte)((dc != 0 ? 1 : 0) | (dd != 0 ? 2 : 0)));
            Flags[k] |= (byte)Fl.Corregida;
        }
        RegCells = cells.ToArray(); RegDelta = delta.ToArray(); RegClip = clip.ToArray(); RegType = type.ToArray();
    }

    // ---------------- Remate: rock marking (rule 5.3) ----------------
    public double Thr4, Thr8;

    static bool IsRockForm(byte f) => f == (byte)F.Meseta || f == (byte)F.Aflor;

    public bool SteepAt(int[] h, int w, int i, int j, int hgt)
    {
        int c = h[j * w + i];
        for (int dj = -1; dj <= 1; dj++)
            for (int di = -1; di <= 1; di++)
            {
                if (di == 0 && dj == 0) continue;
                int ni = i + di, nj = j + dj; if ((uint)ni >= (uint)w || (uint)nj >= (uint)hgt) continue;
                int d = Math.Abs(h[nj * w + ni] - c);
                if (d > (di != 0 && dj != 0 ? Thr8 : Thr4)) return true;
            }
        return false;
    }

    void MarkRock()
    {
        double tanN = DetMath.TanDeg(Pm.pendiente_natural_max_grados);
        Thr4 = Cell * tanN * Units.PerMetre; Thr8 = Cell * 1.4142135623730951 * tanN * Units.PerMetre;
        ForChunks(c =>
        {
            int ci = c % CW, cj = c / CW;
            for (int j = cj * Chunk; j < cj * Chunk + Chunk; j++)
                for (int i = ci * Chunk; i < ci * Chunk + Chunk; i++)
                {
                    int k = j * W + i;
                    if (IsRockForm(Form[k]) || (Flags[k] & (byte)Fl.Pieza) != 0) continue;
                    if (SteepAt(H, W, i, j, W)) Flags[k] |= (byte)Fl.Roca;
                }
        });
    }

    // ---------------- Rule 6 and 7: base column and static water map ----------------
    public static (byte capa, byte fondo) Column(byte form, byte flags)
    {
        if ((flags & (byte)Fl.Roca) != 0) return (Sub.Roca, Sub.Roca);
        switch ((F)form)
        {
            case F.Cauce: case F.Conexion: case F.Lecho: case F.Rambla: return (Sub.Grava, Sub.Grava);
            case F.Llanura: return ((flags & (byte)Fl.Arena) != 0 ? Sub.Arena : Sub.Limo, Sub.Grava);
            case F.Terraza: case F.Escarpe: return (Sub.Limo, Sub.Grava);
            case F.Meandro: case F.Charca: return (Sub.Arcilla, Sub.Limo);
            case F.Ladera: return (Sub.Grava, Sub.Roca);
            default: return (Sub.Roca, Sub.Roca);
        }
    }

    void Columns()
    {
        int capaU = Units.Q(Pm.espesor_capa_m);
        ForChunks(c =>
        {
            int ci = c % CW, cj = c / CW;
            for (int j = cj * Chunk; j < cj * Chunk + Chunk; j++)
                for (int i = ci * Chunk; i < ci * Chunk + Chunk; i++)
                {
                    int k = j * W + i;
                    var (a, f) = Column(Form[k], Flags[k]);
                    Capa[k] = a; Fondo[k] = f; TechoFondo[k] = a == Sub.Roca ? H[k] : H[k] - capaU;
                    byte w = 0; byte fm = Form[k];
                    if (fm == (byte)F.Cauce) w |= 1; if (fm == (byte)F.Rambla) w |= 2; if (fm == (byte)F.Meandro) w |= 4;
                    if (fm == (byte)F.Charca || fm == (byte)F.Conexion) w |= 8;
                    if (fm == (byte)F.Cauce && (i == 0 || j == 0 || i == W - 1 || j == W - 1))
                    {
                        double x = (i + 0.5) * Cell, y = (j + 0.5) * Cell;
                        double d0 = (x - Ax.X[0]) * (x - Ax.X[0]) + (y - Ax.Y[0]) * (y - Ax.Y[0]);
                        double d1 = (x - Ax.X[^1]) * (x - Ax.X[^1]) + (y - Ax.Y[^1]) * (y - Ax.Y[^1]);
                        w |= (byte)(d0 < d1 ? 16 : 32);
                    }
                    Water[k] = w;
                }
        });
        // base of each outcrop = final surface minus its dome (the F3 reference); rock under it: fondo top = base
        foreach (var o in Outcrops) for (int n = 0; n < o.Cells.Count; n++) { int k = o.Cells[n]; o.BaseU[n] = H[k] - DomeAt(o, k % W, k / W); TechoFondo[k] = o.BaseU[n]; }
    }

    // ---------------- Run ----------------
    public void Run(bool settle = true, bool view = true)
    {
        Time("esqueleto", () => { Skeleton(); BuildCandidates(); });
        Time("relieve", () => { Pass1(); Array.Copy(H, Base, N); });
        // outcrops sit on the drained surface (their base = the F3 reference); a second drainage fills the pockets they make
        Time("remate", () => { Drain(); PlaceOutcrops(); Pass2(); Drain(); BuildRegistro(); MarkRock(); });
        Time("estratos_vegetacion", () => { Columns(); Vegetation(); });
        if (settle) Time("asentamiento", Settle);
        if (view) Time("vista_cpu", BuildView);
    }

    void Time(string name, Action a)
    {
        var t0 = Stopwatch.GetTimestamp(); a(); Ctx.Check();
        PhaseMs[name] = Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
    }
}

public sealed partial class World
{
    public int PitsAfterDrain;
    /// <summary>The ε gradient can enclose cells just above the spill (islands); repeat the flood until none is left (bounded).</summary>
    void DrainUntilNoPits()
    {
        int last = -1;
        for (DrainPasses = 1; ; DrainPasses++)
        {
            Drain();
            PitsAfterDrain = Checks.CountDepressions(this, excludePieces: true);
            if (PitsAfterDrain == 0 || PitsAfterDrain == last || DrainPasses >= 12) break;
            last = PitsAfterDrain;
        }
    }
}
