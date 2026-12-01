// SPIKE — NO PARA PRODUCCIÓN
// Pregunta: SP-7b G1: ¿qué tamaño tiene el «golpe de medianoche» de la descarga del acuífero en el cauce? Fecha: 2026-12-01
// The integer water twin (IntWater, spike 9 copy) on the base valley at 1 km, base flow of estiaje. The daily aquifer discharge D
// of one reach (default 6000 m3, the F5 example of ADR-0013) enters the channel cells of the reach: all at midnight (A2), in
// N = 25 pulses at the A1 soil substeps, or evenly in every world step (ADR-0013 D6). Measured at the control faces downstream.
namespace Base;

public static class Golpe
{
    public static void Run(Args a, Cfg c, Registro log, int th)
    {
        float dt = c.agua.paso_mundo_s;
        double dM3 = a.Dbl("descarga-m3", 6000);
        int warm = a.Int("warm", 180), N = a.Int("N", 25);
        float x0 = (float)a.Dbl("tramo-x0", 50), x1 = (float)a.Dbl("tramo-x1", 200);
        var faces = new[] { 248f, 496f, 752f };
        var g = Escenarios.Valley(1000, 2, a.UInt("seed", 42), c.valle, th);
        float q = c.agua.QEstiaje;
        var tramo = new List<long>();
        for (int y = 0; y < g.Ny; y++) for (int x = (int)(x0 / 2); x < (int)(x1 / 2); x++) if (g.IsChannel(x, y)) tramo.Add((long)y * g.Nx + x);
        long dU = (long)Math.Round(dM3 / c.agua.UnitM3);
        log.Line($"# G1 valley 1 km x 2 m, Q_base(estiaje)={q:0.000} m3/s, reach x=[{x0},{x1}) m = {tramo.Count} channel cells, D={dM3} m3/day = {dU} u (mean {dM3 / 86400 * 1440 * 60 / 86400:0.000}... see below), warm={warm} steps, N={N}");
        log.Line($"# D as a mean flow over the day of 1440 x {dt} s = {dM3 / (1440 * dt):0.0000} m3/s");
        var cols = Water2.ControlColumns(g.Cell, faces);
        foreach (string modo in new[] { "base", "A2-medianoche", "A1-pulsos", "D6-caudal" })
        {
            var w = new IntWater(modo, g, c.agua, th, cols);
            w.InitChannel(q);
            for (int s = 0; s < warm; s++) w.Advance(dt, q);
            var qf = faces.Select(_ => new List<double>()).ToArray();
            var hmax = faces.Select(_ => new List<double>()).ToArray();
            long dentro = 0; var sw = System.Diagnostics.Stopwatch.StartNew();
            for (int s = 0; s < 1440; s++)
            {
                long u = modo switch
                {
                    "A2-medianoche" => s == 0 ? dU : 0,
                    "A1-pulsos" => Ladera.IsSoilStep(s, N) ? Parte(dU, N, Indice(s, N)) : 0,
                    "D6-caudal" => Parte(dU, 1440, s),
                    _ => 0
                };
                if (u > 0) { Echar(w, tramo, u); dentro += u; }
                w.Advance(dt, q);
                for (int k = 0; k < faces.Length; k++)
                {
                    qf[k].Add(w.QAt(k));
                    double h = 0; for (int y = 0; y < g.Ny; y++) if (g.IsChannel(cols[k], y)) h = Math.Max(h, w.DepthAt(cols[k], y));
                    hmax[k].Add(h);
                }
            }
            var partes = new List<string>();
            for (int k = 0; k < faces.Length; k++)
                partes.Add($"x={faces[k]}: Q mean={qf[k].Average():0.000} max={qf[k].Max():0.000} min={qf[k].Min():0.000} | h_max={hmax[k].Max():0.000} h_min={hmax[k].Min():0.000} m");
            log.Line($"G1 {modo}: in={dentro * c.agua.UnitM3:0} m3 imbalance_units={w.Imbalance()} s={sw.Elapsed.TotalSeconds:0} | " + string.Join(" | ", partes));
            // first-hour profile at the middle face (the wave) for A2 and A1
            if (modo != "base") log.Line($"G1 {modo} Q at x={faces[1]} per 10 min, first 6 h: " + string.Join(' ', Enumerable.Range(0, 36).Select(i => qf[1].Skip(i * 10).Take(10).Max().ToString("0.000", System.Globalization.CultureInfo.InvariantCulture))));
        }
    }

    private static int Indice(int paso, int N) => (int)(((long)paso * N + 1439) / 1440);
    private static long Parte(long total, int n, int j) => total * (j + 1) / n - total * j / n;

    private static void Echar(IntWater w, List<long> celdas, long u)
    {
        long each = u / celdas.Count, extra = u % celdas.Count;
        for (int k = 0; k < celdas.Count; k++) { long i = celdas[k]; w.SetUnits(i, (int)(w.V[i] + each + (k < extra ? 1 : 0))); }
        w.UnitsRain += u;
    }
}
