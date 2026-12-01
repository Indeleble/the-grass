// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-1b ¿qué colocación de la nopalera respeta V23/V24 sin amontonarla en el rellano? / Fecha: 2026-12-01
// Placement modes of the starting nopalera (rule 8). All use viable cells within nopalera_radio_m, nopal_distancia_min_m and the
// vegetation random stream; N1–N5 also cap the density at densidad_nopalera_max_por_ha in any 1-ha disc (the density V24 relies on).
//   N0 by distance (rule 8 as written)        N1 by distance + density cap
//   N2 by key (uniform) + cap                 N3 gradient with dispersion: key × (d/R + 0.2) + cap
//   N4 patches: 8 centres by key outside the rellano and its fundido, ≥ 60 m apart, cells by distance to their centre + cap
//   N5 by distance outside the rellano and its fundido + cap
namespace Gen;

public sealed class NopalStats
{
    public int Count; public double InRellanoPct, InFundidoPct, MedianDistM, R90M, MaxPerHa, MeanDistM;
}

public sealed partial class World
{
    HashSet<int> _occChopo = new();
    static readonly ulong PurNop = KeyedRandom.Purpose("vegetacion.nopalera");
    const double HaRadiusM = 56.418958354775630; // radius of a 1-ha disc: sqrt(10 000 / π), precomputed constant

    /// <summary>Places the nopalera with a mode on a copy of the occupied set; returns the cells (placement order).</summary>
    public List<int> NopalPlace(int mode, HashSet<int> occupiedIn)
    {
        var p = Pm; var occ = new HashSet<int>(occupiedIn);
        int si = StartCell % W, sj = StartCell / W;
        double rn = p.nopalera_radio_m / Cell; long rn2 = (long)Math.Floor(rn * rn); int bn = (int)Math.Ceiling(rn) + 1;
        double rf = (p.radio_inicio_llano_m + p.ancho_fundido_remate_m) / Cell; double rf2 = rf * rf;
        var cand = new List<(long d, int k)>();
        for (int j = Math.Max(0, sj - bn); j <= Math.Min(W - 1, sj + bn); j++)
            for (int i = Math.Max(0, si - bn); i <= Math.Min(W - 1, si + bn); i++)
            {
                long dx = i - si, dy = j - sj, d = dx * dx + dy * dy; int k = j * W + i; if (d > rn2) continue;
                var c = Capa[k];
                if ((c == Sub.Grava || c == Sub.Limo || c == Sub.Arena) && (Flags[k] & (byte)Fl.Roca) == 0 && !IsWaterForm(Form[k]) && DCm[k] >= p.nopal_banda_agua_min_m * 10) cand.Add((d, k));
            }
        List<int> order;
        switch (mode)
        {
            case 0: case 1: order = cand.OrderBy(a => a.d).ThenBy(a => a.k).Select(a => a.k).ToList(); break;
            case 2: order = cand.OrderBy(a => PNKey(a.k)).ThenBy(a => a.k).Select(a => a.k).ToList(); break;
            case 3: order = cand.OrderBy(a => Rnd.Unit(PurNop, (ulong)a.k, 3) * (Math.Sqrt(a.d) / rn + 0.2)).ThenBy(a => a.k).Select(a => a.k).ToList(); break;
            case 4:
                {
                    var centres = new List<int>();
                    foreach (var (d, k) in cand.Where(a => a.d > rf2).OrderBy(a => PNKey(a.k)).ThenBy(a => a.k))
                    {
                        if (centres.Count >= 8) break;
                        if (centres.Any(c => Dist2C(c, k) < (60 / Cell) * (60 / Cell))) continue;
                        centres.Add(k);
                    }
                    order = cand.Where(a => a.d > rf2).Select(a => (dc: centres.Min(c => Dist2C(c, a.k)), a.k)).OrderBy(a => a.dc).ThenBy(a => a.k).Select(a => a.k).ToList();
                    break;
                }
            default: order = cand.Where(a => a.d > rf2).OrderBy(a => a.d).ThenBy(a => a.k).Select(a => a.k).ToList(); break;
        }
        bool cap = mode != 0; int capN = (int)Math.Floor(p.densidad_nopalera_max_por_ha); double hr = HaRadiusM / Cell, hr2 = hr * hr;
        const int Bin = 8; int nb = (W + Bin - 1) / Bin; var bins = new Dictionary<int, List<int>>(); var cnt = new Dictionary<int, int>();
        var placed = new List<int>(); int target = Math.Min(p.nopalera_plantas_min, p.nopalera_plantas_max);
        foreach (int k in order)
        {
            if (placed.Count >= target) break;
            if (occ.Contains(k) || !SpacedIn(occ, k, p.nopal_distancia_min_m)) continue;
            if (cap)
            {
                int ci = k % W / Bin, cj = k / W / Bin, rb = (int)Math.Ceiling(hr / Bin); var near = new List<int>();
                for (int bj = cj - rb; bj <= cj + rb; bj++) for (int bi = ci - rb; bi <= ci + rb; bi++)
                        if ((uint)bi < (uint)nb && (uint)bj < (uint)nb && bins.TryGetValue(bj * nb + bi, out var l)) foreach (int o in l) if (Dist2C(o, k) <= hr2) near.Add(o);
                if (near.Count + 1 > capN || near.Any(o => cnt[o] + 1 > capN)) continue;
                foreach (int o in near) cnt[o]++;
                cnt[k] = near.Count + 1;
                int key = cj * nb + ci; if (!bins.TryGetValue(key, out var lst)) bins[key] = lst = new List<int>(); lst.Add(k);
            }
            occ.Add(k); placed.Add(k);
        }
        return placed;
    }

    ulong PNKey(int k) => Rnd.Bits(PurNop, (ulong)k, 1);
    long Dist2C(int a, int b) { long dx = a % W - b % W, dy = a / W - b / W; return dx * dx + dy * dy; }

    bool SpacedIn(HashSet<int> occ, int k, double dmin)
    {
        int r = (int)Math.Ceiling(dmin / Cell), ci = k % W, cj = k / W; double d2 = dmin * dmin / (Cell * Cell);
        for (int j = cj - r; j <= cj + r; j++) for (int i = ci - r; i <= ci + r; i++)
            {
                if ((uint)i >= (uint)W || (uint)j >= (uint)W) continue;
                if (occ.Contains(j * W + i) && ((i - ci) * (i - ci) + (j - cj) * (j - cj)) < d2) return false;
            }
        return true;
    }

    public NopalStats NopalMeasure(List<int> cells)
    {
        var s = new NopalStats { Count = cells.Count }; if (cells.Count == 0) return s;
        var d = cells.Select(k => Math.Sqrt(Dist2C(k, StartCell)) * Cell).OrderBy(x => x).ToList();
        s.InRellanoPct = 100.0 * cells.Count(k => (Flags[k] & (byte)Fl.Rellano) != 0) / cells.Count;
        s.InFundidoPct = 100.0 * d.Count(x => x <= Pm.radio_inicio_llano_m + Pm.ancho_fundido_remate_m) / cells.Count;
        s.MedianDistM = d[d.Count / 2]; s.R90M = d[(int)Math.Ceiling(0.9 * d.Count) - 1]; s.MeanDistM = d.Average();
        double hr2 = HaRadiusM / Cell * (HaRadiusM / Cell); int mx = 0;
        foreach (int a in cells) { int c = 0; foreach (int b in cells) if (Dist2C(a, b) <= hr2) c++; mx = Math.Max(mx, c); }
        s.MaxPerHa = mx;
        return s;
    }

    public List<int> NopalSim(int mode) => NopalPlace(mode, _occChopo);
}
