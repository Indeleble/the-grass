// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-1 ¿la técnica del esqueleto da el valle de la especificación y cabe en 60 s? / Fecha: 2026-12-01
// Rule 8 (vegetation), rule 9 (non-explicit settling, S-ne), view preparation on the CPU (V-cpu) and the state hash.
using Base;

namespace Gen;

public sealed partial class World
{
    public int ArranqueCount, NopalCount, RiberaCount, DispersaCount, RiberaTarget; public double MaderaM3, LenaM3, ZoneHa, NopalRadiusM, NopalInRellanoPct, LenaObjetivoM3;
    public int ViewBytes;

    static bool IsWaterForm(byte f) => f == (byte)F.Cauce || f == (byte)F.Conexion || f == (byte)F.Charca || f == (byte)F.Rambla || f == (byte)F.Meandro;

    void Vegetation()
    {
        var p = Pm;
        // nearest charca cell to the start (ties: lower index = lower row, then column)
        long best = long.MaxValue; int si = StartCell % W, sj = StartCell / W;
        for (int k = 0; k < N; k++) if (Form[k] == (byte)F.Charca) { long dx = k % W - si, dy = k / W - sj, d = dx * dx + dy * dy; if (d < best) { best = d; CharcaNearestCell = k; } }
        int ri = CharcaNearestCell % W, rj = CharcaNearestCell / W;
        double rz = p.radio_vegetacion_arranque_m / Cell; long rz2 = (long)Math.Floor(rz * rz);
        bool InZone(int k) { long dx = k % W - si, dy = k / W - sj; if (dx * dx + dy * dy <= rz2) return true; dx = k % W - ri; dy = k / W - rj; return dx * dx + dy * dy <= rz2; }
        var occupied = new HashSet<int>();
        var plants = new List<Plant>();
        ulong purA = KeyedRandom.Purpose("vegetacion.arranque"), purAge = KeyedRandom.Purpose("vegetacion.edad");
        int box = (int)Math.Ceiling(rz) + 1;
        var zone = new List<int>();
        foreach (var (ci, cj) in new[] { (si, sj), (ri, rj) })
            for (int j = Math.Max(0, cj - box); j <= Math.Min(W - 1, cj + box); j++)
                for (int i = Math.Max(0, ci - box); i <= Math.Min(W - 1, ci + box); i++) { int k = j * W + i; if (InZone(k)) zone.Add(k); }
        zone = zone.Distinct().OrderBy(k => k).ToList();
        ZoneHa = zone.Count * Cell * Cell / 1e4;
        bool Spaced(int k, double dmin)
        {
            int r = (int)Math.Ceiling(dmin / Cell), ci = k % W, cj = k / W; double d2 = dmin * dmin / (Cell * Cell);
            for (int j = cj - r; j <= cj + r; j++) for (int i = ci - r; i <= ci + r; i++)
                {
                    if ((uint)i >= (uint)W || (uint)j >= (uint)W) continue;
                    if (occupied.Contains(j * W + i) && ((i - ci) * (i - ci) + (j - cj) * (j - cj)) < d2) return false;
                }
            return true;
        }
        // arranque (chopo): rank by key
        var chopo = zone.Where(k => { var c = Capa[k]; return (c == Sub.Limo || c == Sub.Arena || c == Sub.Arcilla) && (Flags[k] & (byte)Fl.Roca) == 0 && !IsWaterForm(Form[k]) && Math.Abs(SDm[k]) <= p.chopo_banda_agua_max_m * 10; })
            .Select(k => (key: Rnd.Bits(purA, (ulong)k), k)).OrderBy(a => a.key).ThenBy(a => a.k).Select(a => a.k).ToList();
        int cap = Math.Min(p.plantas_arranque_max, (int)Math.Floor(p.densidad_arranque_max_por_ha * ZoneHa));
        LenaObjetivoM3 = p.lena_arranque_min_m3 * p.factor_calendario;
        foreach (int k in chopo)
        {
            if (ArranqueCount >= cap || (MaderaM3 >= p.madera_arranque_min_m3 && LenaM3 >= LenaObjetivoM3)) break;
            if (!Spaced(k, p.chopo_distancia_min_m)) continue;
            occupied.Add(k); plants.Add(new Plant(k, 1, (ushort)(20 + Rnd.Bits(purAge, (ulong)k, 1) % 10)));
            ArranqueCount++; MaderaM3 += p.chopo_madera_m3; LenaM3 += p.chopo_lena_m3;
        }
        // nopalera: by distance to the start, then row and column
        double rn = p.nopalera_radio_m / Cell; long rn2 = (long)Math.Floor(rn * rn); int bn = (int)Math.Ceiling(rn) + 1;
        var nop = new List<(long d, int k)>();
        for (int j = Math.Max(0, sj - bn); j <= Math.Min(W - 1, sj + bn); j++)
            for (int i = Math.Max(0, si - bn); i <= Math.Min(W - 1, si + bn); i++)
            {
                long dx = i - si, dy = j - sj, d = dx * dx + dy * dy; int k = j * W + i; if (d > rn2) continue;
                var c = Capa[k];
                if ((c == Sub.Grava || c == Sub.Limo || c == Sub.Arena) && (Flags[k] & (byte)Fl.Roca) == 0 && !IsWaterForm(Form[k]) && Math.Abs(SDm[k]) >= p.nopal_banda_agua_min_m * 10) nop.Add((d, k));
            }
        nop.Sort((a, b) => a.d != b.d ? a.d.CompareTo(b.d) : a.k.CompareTo(b.k));
        long maxD = 0; int inRel = 0;
        foreach (var (d, k) in nop)
        {
            if (NopalCount >= Math.Min(p.nopalera_plantas_min, p.nopalera_plantas_max)) break;
            if (occupied.Contains(k) || !Spaced(k, p.nopal_distancia_min_m)) continue;
            occupied.Add(k); plants.Add(new Plant(k, 2, (ushort)(10 + Rnd.Bits(purAge, (ulong)k, 2) % 10))); NopalCount++;
            if (d > maxD) maxD = d; if ((Flags[k] & (byte)Fl.Rellano) != 0) inRel++;
        }
        NopalRadiusM = Math.Sqrt(maxD) * Cell; NopalInRellanoPct = NopalCount == 0 ? 0 : 100.0 * inRel / NopalCount;
        // ribera: band along the channel and the charca
        ulong purR = KeyedRandom.Purpose("vegetacion.ribera");
        var charcaCells = new HashSet<int>(); for (int k = 0; k < N; k++) if (Form[k] == (byte)F.Charca || Form[k] == (byte)F.Conexion) charcaCells.Add(k);
        int rb = (int)Math.Ceiling(p.ancho_ribera_m / Cell); double rb2 = p.ancho_ribera_m * p.ancho_ribera_m / (Cell * Cell);
        var band = new List<int>();
        for (int k = 0; k < N; k++)
        {
            if ((k & 0xFFFF) == 0) Ctx.Check();
            if (IsWaterForm(Form[k]) || (Flags[k] & (byte)Fl.Roca) != 0) continue;
            bool inb = Math.Abs(SDm[k]) <= (wc + p.ancho_ribera_m) * 10;
            if (!inb && charcaCells.Count > 0)
            {
                int ci = k % W, cj = k / W;
                if (Math.Abs(ci - Charca.Cx / Cell) < 60 && Math.Abs(cj - Charca.Cy / Cell) < 60)
                    for (int j = cj - rb; j <= cj + rb && !inb; j++) for (int i = ci - rb; i <= ci + rb && !inb; i++)
                            if ((uint)i < (uint)W && (uint)j < (uint)W && charcaCells.Contains(j * W + i) && (i - ci) * (i - ci) + (j - cj) * (j - cj) <= rb2) inb = true;
            }
            if (inb) band.Add(k);
        }
        RiberaTarget = (int)Math.Round(p.densidad_ribera_por_ha * band.Count * Cell * Cell / 1e4, MidpointRounding.AwayFromZero);
        foreach (int k in band.Select(k => (key: Rnd.Bits(purR, (ulong)k), k)).OrderBy(a => a.key).ThenBy(a => a.k).Select(a => a.k))
        {
            if (RiberaCount >= RiberaTarget) break;
            if (occupied.Contains(k) || !Spaced(k, p.ribera_distancia_min_m)) continue;
            occupied.Add(k); plants.Add(new Plant(k, 3, (ushort)(5 + Rnd.Bits(purAge, (ulong)k, 3) % 20))); RiberaCount++;
        }
        var bandSet = new HashSet<int>(band); var zoneSet = new HashSet<int>(zone);
        // dispersed xerophytes: one integer chance per viable cell (order independent)
        ulong purX = KeyedRandom.Purpose("vegetacion.xerofila");
        ulong num = (ulong)Math.Round(p.xerofilas_dispersas_por_ha * 1000) * (ulong)(Cell * Cell), den = 10_000_000;
        var perChunk = new List<Plant>[NC];
        ForChunks(c =>
        {
            int ci = c % CW, cj = c / CW; var l = new List<Plant>();
            for (int j = cj * Chunk; j < cj * Chunk + Chunk; j++)
                for (int i = ci * Chunk; i < ci * Chunk + Chunk; i++)
                {
                    int k = j * W + i; var cp = Capa[k];
                    if (!(cp == Sub.Grava || cp == Sub.Arena || cp == Sub.Limo) || (Flags[k] & (byte)Fl.Roca) != 0 || IsWaterForm(Form[k])) continue;
                    if (zoneSet.Contains(k) || bandSet.Contains(k) || occupied.Contains(k)) continue;
                    if (Rnd.Chance(purX, (ulong)k, num, den)) l.Add(new Plant(k, 4, (ushort)(5 + Rnd.Bits(purAge, (ulong)k, 4) % 30)));
                }
            perChunk[c] = l;
        });
        for (int c = 0; c < NC; c++) { plants.AddRange(perChunk[c]); DispersaCount += perChunk[c].Count; }
        plants.Sort((a, b) => a.Cell != b.Cell ? a.Cell.CompareTo(b.Cell) : a.Species.CompareTo(b.Species));
        Plants = plants;
    }

    // ---------------- Rule 9: non-explicit settling (S-ne) ----------------
    public double SolveNormalDepth(double qm3s)
    {
        double B1 = 2 * wc, B2 = 2 * (wb - wc), S = Math.Sqrt(Ax.PImposed), n = Pm.tec_manning_n;
        double Q(double y)
        {
            double R23(double r) { double c = DetMath.Cbrt(r); return c * c; }
            if (y <= P0) { double A = B1 * y, Pw = B1 + 2 * y; return A * R23(A / Pw) * S / n; }
            double A1 = B1 * y, P1 = B1 + 2 * P0, A2 = B2 * (y - P0), P2 = B2;
            return A1 * R23(A1 / P1) * S / n + A2 * R23(A2 / P2) * S / n;
        }
        double lo = 0, hi = 5;
        for (int i = 0; i < 200; i++) { double m = (lo + hi) / 2; if (Q(m) < qm3s) lo = m; else hi = m; }
        return (lo + hi) / 2;
    }

    void Settle()
    {
        SettleDepthM = SolveNormalDepth(Pm.caudal_primavera_m3s * Pm.factor_calendario);
        int yU = Units.Q(SettleDepthM);
        WaterDepth = new int[N];
        int Level(int k)
        {
            int c = (k / W / Chunk) * CW + (k % W / Chunk);
            var pr = Ax.Project((k % W + 0.5) * Cell, (k / W + 0.5) * Cell, Cand[c].Length > 0 ? Cand[c] : FullCand());
            return Units.Q(Ax.ZAt(pr.T)) + yU;
        }
        int[] di = { 1, -1, 0, 0 }, dj = { 0, 0, 1, -1 };
        var q = new Queue<int>();
        var seen = new bool[N];
        for (int k = 0; k < N; k++) if (Form[k] == (byte)F.Cauce) { seen[k] = true; int lv = Level(k); if (H[k] < lv) { WaterDepth[k] = lv - H[k]; q.Enqueue(k); } }
        while (q.Count > 0)
        {
            int c = q.Dequeue(); int ci = c % W, cj = c / W;

            for (int d = 0; d < 4; d++)
            {
                int ni = ci + di[d], nj = cj + dj[d]; if ((uint)ni >= (uint)W || (uint)nj >= (uint)W) continue;
                int n = nj * W + ni; if (seen[n]) continue; seen[n] = true;
                int lv = Level(n); if (H[n] < lv) { WaterDepth[n] = lv - H[n]; q.Enqueue(n); }
            }
        }
    }

    int[]? _full;
    int[] FullCand() => _full ??= Enumerable.Range(0, Ax.N - 1).ToArray();

    // ---------------- V-cpu: data for the terrain view (Terrain3D-like regions) and plant instances ----------------
    void BuildView()
    {
        const int rs = 256; int nreg = (W + rs - 1) / rs; int total = 0;
        var heights = new float[nreg * nreg][]; var control = new uint[nreg * nreg][];
        Parallel.For(0, nreg * nreg, new ParallelOptions { MaxDegreeOfParallelism = Threads }, r =>
        {
            int ri = r % nreg, rj = r / nreg; var hgt = new float[rs * rs]; var ctl = new uint[rs * rs];
            for (int y = 0; y < rs; y++)
                for (int x = 0; x < rs; x++)
                {
                    int i = Math.Min(W - 1, ri * rs + x), j = Math.Min(W - 1, rj * rs + y), k = j * W + i;
                    hgt[y * rs + x] = (float)(H[k] * 1e-4); ctl[y * rs + x] = (uint)Capa[k] << 27;
                }
            heights[r] = hgt; control[r] = ctl;
        });
        total += nreg * nreg * rs * rs * 8;
        // plant instances: 12 floats (basis + origin) per plant, grouped per chunk
        ulong pur = KeyedRandom.Purpose("vista.giro");
        var xf = new float[Plants.Count * 12];
        Parallel.For(0, Plants.Count, new ParallelOptions { MaxDegreeOfParallelism = Threads }, n =>
        {
            var pl = Plants[n]; double a = 2 * DetMath.Pi * Rnd.Unit(pur, (ulong)pl.Cell); double c = DetMath.Cos(a), s = DetMath.Sin(a), sc = 0.5 + pl.Age / 40.0;
            int o = n * 12, k = pl.Cell;
            xf[o] = (float)(c * sc); xf[o + 2] = (float)(s * sc); xf[o + 4] = (float)sc; xf[o + 6] = (float)(-s * sc); xf[o + 8] = (float)(c * sc);
            xf[o + 9] = (float)((k % W + 0.5) * Cell); xf[o + 10] = (float)(H[k] * 1e-4); xf[o + 11] = (float)((k / W + 0.5) * Cell);
        });
        total += xf.Length * 4;
        ViewBytes = total;
    }

    // ---------------- Hash of everything the generation exposes (CA-01) ----------------
    public string StateHash(out Dictionary<string, string> parts)
    {
        parts = new Dictionary<string, string>
        {
            ["altura"] = Hash.Of(H),
            ["capa"] = Hash.Of((ReadOnlySpan<byte>)Capa),
            ["fondo"] = Hash.Of((ReadOnlySpan<byte>)Fondo),
            ["techo_fondo"] = Hash.Of(TechoFondo),
            ["forma"] = Hash.Of((ReadOnlySpan<byte>)Form),
            ["nivel"] = Hash.Of((ReadOnlySpan<byte>)Level),
            ["marcas"] = Hash.Of((ReadOnlySpan<byte>)Flags),
            ["agua_estatica"] = Hash.Of((ReadOnlySpan<byte>)Water),
        };
        var oc = new List<int>(); foreach (var o in Outcrops) { oc.Add(o.Id); oc.Add((int)(o.VolumeCm3 >> 32)); oc.Add((int)o.VolumeCm3); oc.AddRange(o.Cells); oc.AddRange(o.BaseU); }
        parts["afloramientos"] = Hash.Of(oc.ToArray());
        var pl = new int[Plants.Count * 3]; for (int n = 0; n < Plants.Count; n++) { pl[3 * n] = Plants[n].Cell; pl[3 * n + 1] = Plants[n].Species; pl[3 * n + 2] = Plants[n].Age; }
        parts["plantas"] = Hash.Of(pl);
        parts["inicio"] = Hash.Of(new[] { StartCell, CharcaNearestCell });
        parts["registro"] = Hash.Combine(Hash.Of(RegCells), Hash.Of(RegDelta), Hash.Of(RegClip), Hash.Of((ReadOnlySpan<byte>)RegType));
        return Hash.Combine(parts.OrderBy(k => k.Key, StringComparer.Ordinal).Select(k => k.Value).ToArray());
    }
}
