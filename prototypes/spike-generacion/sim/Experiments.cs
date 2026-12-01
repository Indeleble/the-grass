// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-1 ¿la técnica del esqueleto da el valle de la especificación y cabe en 60 s? / Fecha: 2026-12-01
// Measurements of the closed list. Each writes one file in resultados/.
using System.Diagnostics;
using Gen;

namespace Base;

public static class Experiments
{
    static World Make(P p, string seed, Args a)
    {
        var w = new World(p, seed) { Threads = a.Int("threads", Environment.ProcessorCount), ChunkOrder = a.Str("orden", "filas"), OrderSalt = (ulong)a.Int("salt", 1) };
        return w;
    }

    static string Phases(World w) => string.Join(" ", w.PhaseMs.Select(kv => $"{kv.Key}={Registro.F(kv.Value / 1000, "0.000")}s")) + $" total={Registro.F(w.PhaseMs.Values.Sum() / 1000, "0.000")}s";

    public static void Summary(World w, Registro log)
    {
        var ax = w.Ax;
        log.Line($"axis: length={Registro.F(ax.Length, "0.0")} straight={Registro.F(ax.StraightDistance, "0.0")} sinuosity={Registro.F(ax.Sinuosity, "0.000")} min_radius={Registro.F(ax.MinRadius, "0")} apex_radius={Registro.F(ax.ApexRadius, "0")} shrinks={ax.MeanderShrinks} orient={ax.Orientation} outer={ax.OuterSign}");
        log.Line($"start: cell={w.StartCell} s={Registro.F(w.StartS, "0.0")} ramblas={w.Ramblas.Count} meanders={w.Meanders.Count} outcrops={w.Outcrops.Count}/{w.OutcropTarget} area_km2={Registro.F(w.OutcropAreaKm2, "0.00")}");
        log.Line($"remate: drain_rounds=[{string.Join(",", w.DrainRoundsLog)}] drain_passes={w.DrainPasses} pits_left={w.PitsAfterDrain} drain_raised={w.DrainRaised} piece_violations={w.PieceRaiseViolations} registro_cells={w.RegCells.Length} registro_bytes={w.RegCells.Length * 9} eps4={w.Eps4} eps8={w.Eps8}");
        log.Line($"veg: arranque={w.ArranqueCount} madera={Registro.F(w.MaderaM3, "0.0")} lena={Registro.F(w.LenaM3, "0.0")}/{Registro.F(w.LenaObjetivoM3, "0.0")} zone_ha={Registro.F(w.ZoneHa, "0.0")} nopal={w.NopalCount} nopal_radius_m={Registro.F(w.NopalRadiusM, "0.0")} nopal_in_rellano_pct={Registro.F(w.NopalInRellanoPct, "0.0")} ribera={w.RiberaCount}/{w.RiberaTarget} dispersa={w.DispersaCount}");
        var byForm = new long[13]; var raise = new long[13]; long maxRaise = 0;
        for (int n = 0; n < w.RegCells.Length; n++) { int k = w.RegCells[n]; byForm[w.Form[k]]++; raise[w.Form[k]] += w.RegDelta[n]; maxRaise = Math.Max(maxRaise, w.RegDelta[n]); }
        log.Line("registro_by_form: " + string.Join(" ", Enumerable.Range(1, 12).Where(f => byForm[f] > 0).Select(f => $"{(F)f}={byForm[f]}(mean_raise_m={Registro.F(raise[f] / (double)byForm[f] / 1e4, "0.000")})")) + $" max_raise_m={Registro.F(maxRaise / 1e4, "0.00")}");
        var piecesV = new long[13]; for (int k = 0; k < w.N; k++) if ((w.Flags[k] & (byte)Fl.Pieza) != 0 && (w.Flags[k] & (byte)Fl.Corregida) != 0) piecesV[w.Form[k]]++;
        log.Line("piece_viol_by_form: " + string.Join(" ", Enumerable.Range(1, 12).Where(f => w.PieceViolByForm[f] > 0).Select(f => $"{(F)f}={w.PieceViolByForm[f]}")) + " cells: " + string.Join(",", w.PieceViolCells.Select(k => $"({k % w.W},{k / w.W} f={(F)w.Form[k]} fl={w.Flags[k]} sdm={w.SDm[k]})")));
        log.Line($"settle: depth_m={Registro.F(w.SettleDepthM, "0.000")} view_bytes={w.ViewBytes} max_cancel_gap_ms={Registro.F(w.Ctx.MaxGapMs, "0.0")}");
    }

    public static void Gen(Args a, P p, Registro log)
    {
        var w = Make(p, a.Str("seed", "valle-1"), a);
        w.Run();
        log.Line($"phases: {Phases(w)}");
        Summary(w, log);
        log.Line($"hash: {w.StateHash(out _)}");
        if (a.Flag("check")) { var r = Checks.Run(w); foreach (var l in r.Lines()) log.Line(l); }
    }

    public static void Tiempo(Args a, P p, Registro log) => throw new NotImplementedException();
    public static void Det(Args a, P p, Registro log) => throw new NotImplementedException();
    public static void Trozo(Args a, P p, Registro log) => throw new NotImplementedException();
    public static void Garantias(Args a, P p, Registro log) => throw new NotImplementedException();
    public static void Ca05g(Args a, P p, Registro log) => throw new NotImplementedException();
}
