// SPIKE — NO PARA PRODUCCIÓN / Pregunta: S-7 (ADR-0020) contrato del núcleo para extracciones, aportes y shaduf (TR-agua-020) / Fecha: 2026-12-03
// Contracts of apply_sources (substep 0 of a step):
//  A  : CellDeltas summed per cell; the kernel clips at 0 and reports the clipped units per chunk (agua-nucleo §2 and §8).
//  B  : per-entry extraction list sorted by (cell, system, requester); the kernel serves min(asked, water) per cell, splits it at the same
//       fraction (floor + one unit to the first entries of the cell for the remainder) and writes what each entry got; the simulation
//       reads it with the summary (R steps later). The shaduf delivers what it got R steps later (water in transit).
//  BT : B plus transfers (shaduf intake → outlet): the outlet receives what the intake served in the same apply_sources.
// Pozos: aquifer per stretch, daily, wells by id (ADR-0013 D6; obras hidráulicas F3, regla 7). It does not touch the solver.
namespace Canales;

public struct Entry
{
    public int Cell, Amount, Kind, Dest, System, Requester; // Kind 0 extraction, 1 inflow, 2 transfer (Dest = outlet cell)
    public override string ToString() => $"{Cell}:{Amount}:{Kind}:{Dest}:{System}:{Requester}";
}

public static class Fuentes
{
    public const int Colonos = 0, Riego = 1, Shaduf = 2, Lluvia = 3;

    /// <summary>Requests of one step, in arrival order (shuffled with the arrival seed: the result must not depend on it).</summary>
    public static List<Entry> Requests(FuentesP p, Rng rng, (int intake, int outlet)[] shadufs)
    {
        var e = new List<Entry>();
        for (int k = 0; k < p.pedidos_colonos_por_paso; k++) e.Add(new Entry { Cell = rng.Int(p.celdas), Amount = 1 + rng.Int(p.pedido_colono_max), Kind = 0, System = Colonos, Requester = rng.Int(1000) });
        for (int k = 0; k < p.pedidos_riego_por_paso; k++) e.Add(new Entry { Cell = rng.Int(p.celdas), Amount = 1 + rng.Int(p.pedido_riego_max), Kind = 0, System = Riego, Requester = 1000 + rng.Int(1000) });
        for (int s = 0; s < shadufs.Length; s++) e.Add(new Entry { Cell = shadufs[s].intake, Amount = 1 + rng.Int(p.pedido_shaduf_max), Kind = 2, Dest = shadufs[s].outlet, System = Shaduf, Requester = 2000 + s });
        int rains = 1 + rng.Int(8);
        for (int k = 0; k < rains; k++) e.Add(new Entry { Cell = rng.Int(p.celdas), Amount = 1 + rng.Int(p.lluvia_max), Kind = 1, System = Lluvia, Requester = k });
        return e;
    }

    public static (int, int)[] Shadufs(FuentesP p, Rng rng)
    {
        int side = (int)Math.Sqrt(p.celdas); var s = new (int, int)[p.shadufs];
        for (int k = 0; k < s.Length; k++)
        {
            int i = rng.Int(p.celdas), x = i % side, y = i / side;
            int o = x + 1 < side ? i + 1 : i - 1; if (rng.Int(2) == 0) o = y + 1 < side ? i + side : i - side; // 4-neighbour (separation 1)
            s[k] = (i, o);
        }
        return s;
    }

    public static void Shuffle(List<Entry> e, Rng rng) { for (int i = e.Count - 1; i > 0; i--) { int j = rng.Int(i + 1); (e[i], e[j]) = (e[j], e[i]); } }

    /// <summary>Canonical order: extractions and transfers by (cell, system, requester), then inflows by (cell, requester). No arrival order.</summary>
    public static Entry[] Canonical(List<Entry> e) =>
        e.Where(x => x.Kind != 1).OrderBy(x => x.Cell).ThenBy(x => x.System).ThenBy(x => x.Requester).ThenBy(x => x.Amount)
         .Concat(e.Where(x => x.Kind == 1).OrderBy(x => x.Cell).ThenBy(x => x.Requester).ThenBy(x => x.Amount)).ToArray();

    /// <summary>Contract B/BT on the CPU (same integer algorithm as the GLSL apply kernel). Returns what each entry got.</summary>
    public static int[] ApplyB(int[] v, Entry[] e, bool transfers)
    {
        var served = new int[e.Length];
        int i = 0;
        while (i < e.Length && e[i].Kind != 1)
        {
            int j = i; long total = 0;
            while (j < e.Length && e[j].Kind != 1 && e[j].Cell == e[i].Cell) { total += e[j].Amount; j++; }
            long s = Math.Min(total, (long)v[e[i].Cell]); long given = 0;
            for (int k = i; k < j; k++) { served[k] = (int)((ulong)e[k].Amount * (ulong)s / (ulong)total); given += served[k]; }
            long left = s - given;
            for (int k = i; k < j && left > 0; k++) { served[k]++; left--; }
            v[e[i].Cell] -= (int)s;
            i = j;
        }
        for (int k = 0; k < e.Length; k++)
        {
            if (e[k].Kind == 1) v[e[k].Cell] += e[k].Amount;
            else if (e[k].Kind == 2 && transfers) v[e[k].Dest] += served[k];
        }
        return served;
    }

    /// <summary>Contract A on the CPU: summed deltas per cell, clipped at 0; returns the clipped units of the (single) chunk.</summary>
    public static long ApplyA(int[] v, List<Entry> e)
    {
        var delta = new long[v.Length];
        foreach (var x in e)
        {
            if (x.Kind == 1) delta[x.Cell] += x.Amount;
            else { delta[x.Cell] -= x.Amount; if (x.Kind == 2) delta[x.Dest] += x.Amount; } // A: the shaduf sends its intake and outlet in the same step
        }
        long clipped = 0;
        for (int c = 0; c < v.Length; c++) { long nv = v[c] + delta[c]; if (nv < 0) { clipped += -nv; nv = 0; } v[c] = (int)nv; }
        return clipped;
    }

    public static int[] Initial(FuentesP p, Rng rng) { var v = new int[p.celdas]; for (int c = 0; c < v.Length; c++) v[c] = rng.Int(p.agua_inicial_max); return v; }

    public sealed class Out { public ulong Hash; public long MaxAbsImbalance, Violations, Clipped, Ambiguous, StepsClipped; public long Served, Asked; public List<Entry[]> Lists = new(); public int[] V = []; }

    /// <summary>Runs one contract for p.pasos steps. arrivalSeed only shuffles the arrival order.</summary>
    public static Out Run(FuentesP p, string contract, ulong arrivalSeed, int lag)
    {
        var rng = new Rng(p.semilla); var arrival = new Rng(arrivalSeed);
        var shadufs = Shadufs(p, rng); var v = Initial(p, rng);
        long v0 = v.Sum(x => (long)x), rain = 0, consumed = 0, transit = 0; var o = new Out();
        var pending = new Queue<List<Entry>>(); // B: shaduf deliveries, R steps later
        ulong h = Fnv.Seed;
        for (int s = 0; s < p.pasos; s++)
        {
            var req = Requests(p, rng, shadufs); Shuffle(req, arrival);
            rain += req.Where(x => x.Kind == 1).Sum(x => (long)x.Amount);
            if (contract == "A")
            {
                long asked = req.Where(x => x.Kind == 0).Sum(x => (long)x.Amount);
                long c = ApplyA(v, req); o.Clipped += c; if (c > 0) { o.StepsClipped++; if (req.Where(x => x.Kind != 1).Select(x => x.System).Distinct().Count() > 1) o.Ambiguous++; }
                consumed += asked; // the systems believe they got what they asked: the chunk total cannot be split among them
            }
            else
            {
                bool bt = contract == "BT";
                if (!bt && pending.Count >= lag) req.AddRange(pending.Dequeue());
                var list = Canonical(req); o.Lists.Add(list);
                var sv = ApplyB(v, list, bt);
                var deliver = new List<Entry>();
                for (int k = 0; k < list.Length; k++)
                {
                    var x = list[k];
                    if (x.Kind == 1) continue;
                    o.Asked += x.Amount; o.Served += sv[k];
                    if (x.Kind == 0) consumed += sv[k];
                    else if (!bt) { transit += sv[k]; deliver.Add(new Entry { Cell = x.Dest, Amount = sv[k], Kind = 1, System = Shaduf, Requester = x.Requester }); }
                }
                // shaduf deliveries of B entered this step: they leave the transit
                if (!bt) foreach (var x in list) if (x.Kind == 1 && x.System == Shaduf) transit -= x.Amount;
                if (!bt) pending.Enqueue(deliver);
                o.Violations += Fairness(list, sv);
                h = Fnv.Add(h, sv);
            }
            h = Fnv.Add(h, v);
            long total = v.Sum(x => (long)x) + consumed + transit - v0 - rain;
            o.MaxAbsImbalance = Math.Max(o.MaxAbsImbalance, Math.Abs(total));
        }
        o.Hash = h; o.V = v; return o;
    }

    /// <summary>M12: within a cell, each entry got floor(asked·served/total) or one more, and the cell gave exactly min(total, water).</summary>
    private static long Fairness(Entry[] e, int[] sv)
    {
        long bad = 0; int i = 0;
        while (i < e.Length && e[i].Kind != 1)
        {
            int j = i; long total = 0, s = 0;
            while (j < e.Length && e[j].Kind != 1 && e[j].Cell == e[i].Cell) { total += e[j].Amount; s += sv[j]; j++; }
            for (int k = i; k < j; k++) { long fl = (long)e[k].Amount * s / total; if (sv[k] < fl || sv[k] > fl + 1 || sv[k] > e[k].Amount) bad++; }
            i = j;
        }
        return bad;
    }

    public static void RunAll(Cfg c, Log log)
    {
        var p = c.fuentes; int R = c.agua.retardo_r;
        log.Line($"FUENTES {p.celdas} cells, {p.pasos} steps, colonos {p.pedidos_colonos_por_paso}/step, riego {p.pedidos_riego_por_paso}/step, {p.shadufs} shadufs (4-neighbour), R={R}");
        foreach (var k in new[] { "A", "B", "BT" })
        {
            var r1 = Run(p, k, 1, R); var r2 = Run(p, k, 2, R);
            log.Line($"FUENTES {k}: max_abs_imbalance_units={r1.MaxAbsImbalance} fairness_violations={r1.Violations} clipped_units={r1.Clipped} steps_clipped={r1.StepsClipped} ambiguous_steps(>1 system in the chunk)={r1.Ambiguous} served/asked={(r1.Asked > 0 ? Log.F(100.0 * r1.Served / r1.Asked, "0.0") + "%" : "n/a")} hash_arrival1={r1.Hash:x16} hash_arrival2={r2.Hash:x16} order_independent={r1.Hash == r2.Hash}");
        }
    }

    // ------------------------------------------------------------------ P5: wells (ADR-0013 D6)
    public static void RunPozos(Cfg c, Log log)
    {
        var p = c.pozos; var rng = new Rng(p.semilla);
        long v = (long)(p.v_max * p.v_inicial_frac), v0 = v, rech = 0, disc = 0, served = 0; bool dry = false; int flips = 0, dryDays = 0; long orderBad = 0;
        double keep = Math.Exp(-p.k_descarga); // computed once (DetMath.Exp in production)
        for (int d = 0; d < p.dias; d++)
        {
            long P = d % 30 < 10 ? rng.Int((int)p.recarga_max_dia) : 0; // wet and dry spells
            long vNew = (long)Math.Floor(v * keep) + P; long D = v + P - vNew; // integer discharge: exact balance
            v = vNew; rech += P; disc += D;
            bool wasDry = dry; double frac = (double)v / p.v_max;
            if (!dry && frac < p.seco_frac) dry = true; else if (dry && frac >= p.seco_frac + p.histeresis_frac) dry = false;
            if (dry != wasDry) flips++;
            if (dry) { dryDays++; continue; }
            long prevServed = long.MaxValue;
            for (int w = 0; w < p.pozos; w++) // wells by id
            {
                long ask = rng.Int((int)p.pedido_max_dia); long s = Math.Min(ask, v); v -= s; served += s;
                if (s < ask && w + 1 < p.pozos) prevServed = s; else if (prevServed != long.MaxValue && s > 0) orderBad++; // a later id served after an earlier one went short
            }
        }
        log.Line($"POZOS {p.dias} days, {p.pozos} wells: balance_units={v0 + rech - disc - served - v} served_m3={Log.F(served * 1e-4, "0.0")} discharge_m3={Log.F(disc * 1e-4, "0.0")} dry_days={dryDays} state_flips={flips} order_violations={orderBad} final_frac={Log.F((double)v / p.v_max, "0.000")}");
    }
}
