// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿puede una celda de 2 m llevar una acequia de 0,5–1 m como canal en sus caras, sin bajar la celda? / Fecha: 2026-11-28
// Part 4 of spike-agua-cfl-local-acequias.
//  - AcequiaWater: the 2 m integer water (same local-inertial face, units, carry, cap of 1/4 of the donor, outlet sink) where the cells of
//    the acequia keep, besides their bed z, a trench of width w and bottom z_c along the cell. Storage: eta(V) = z_c + V/(w·dx) while the
//    water fits in the trench, then z + excess/dx². Faces between two consecutive acequia cells carry two discharges with their own q:
//    the trench (width w, flow depth max(eta) − max(z_c)) and the surface (width dx − w, max(eta) − max(z)); one carry per face. Other
//    faces: surface only (the water inside the trench does not leave sideways). The cell is NOT lowered: terrain, buildings and the rest
//    of the map keep z.
//  - Scenario `acequia`: a hillside of largo × ancho with the acequia along a contour (slope pendiente_acequia along x) and the field
//    falling pendiente_campo away from it; constant inflow into the trench at x = 0; outlet at x = largo. Reference: IntWater at 0.5 m
//    with the trench carved (w / 0.5 cells wide). Candidates at 2 m: face channel (AcequiaWater), trench carved into the 2 m cell
//    (the cell is lowered: a 2 m wide channel) and no trench (the inflow runs over the plain hillside).
using System.Diagnostics;
using Base.Valle;

namespace Base;

public sealed class AcequiaWater
{
    public readonly int Nx, Ny; public readonly float Dx;
    public readonly float[] Z, Zc, Wc;
    public readonly bool[] ChE, ChS;
    public readonly int[] V, Mx, My;
    public readonly float[] Qx, Qy, Qcx, Qcy, Rx, Ry;
    private readonly AguaP P; private readonly double _unit, _area; private readonly int[] _inlet, _ctl; private readonly long[] _ctlUnits;
    private double _inCarry; private float _lastDt = 1;
    public long UnitsIn, UnitsOut; public int SubstepsLast; public long CellSubstepsTotal;

    public AcequiaWater(int nx, int ny, float dx, float[] z, float[] zc, float[] wc, bool[] chE, bool[] chS, int[] inlet, int[] ctl, AguaP p)
    {
        Nx = nx; Ny = ny; Dx = dx; Z = z; Zc = zc; Wc = wc; ChE = chE; ChS = chS; P = p; _inlet = inlet; _ctl = ctl; _ctlUnits = new long[ctl.Length];
        _unit = p.UnitM3; _area = (double)dx * dx; int n = nx * ny;
        V = new int[n]; Mx = new int[n]; My = new int[n]; Qx = new float[n]; Qy = new float[n]; Qcx = new float[n]; Qcy = new float[n]; Rx = new float[n]; Ry = new float[n];
    }

    private double TrenchUnits(int i) => Wc[i] <= 0 ? 0 : Wc[i] * Dx * (Z[i] - Zc[i]) / _unit;
    public float Eta(int i)
    {
        if (Wc[i] <= 0) return (float)(Z[i] + V[i] * _unit / _area);
        double vt = TrenchUnits(i);
        return V[i] <= vt ? (float)(Zc[i] + V[i] * _unit / (Wc[i] * Dx)) : (float)(Z[i] + (V[i] - vt) * _unit / _area);
    }
    /// <summary>Water above the field (the original ground): what wets the field, in m.</summary>
    public float FieldDepth(int i) => MathF.Max(0f, Eta(i) - Z[i]);
    private float FlowDepth(int i) => Eta(i) - (Wc[i] > 0 ? Zc[i] : Z[i]);

    public void Advance(float worldDt, float q)
    {
        _lastDt = worldDt; Array.Clear(_ctlUnits);
        float hmax = 0; for (int i = 0; i < V.Length; i++) if (V[i] > 0) hmax = MathF.Max(hmax, FlowDepth(i));
        int n = P.Substeps(worldDt, Dx, hmax); float dt = worldDt / n;
        for (int k = 0; k < n; k++)
        {
            var eta = new float[V.Length]; for (int i = 0; i < V.Length; i++) eta[i] = Eta(i);
            for (int y = 0; y < Ny; y++)
                for (int x = 0; x < Nx; x++)
                {
                    int i = y * Nx + x;
                    if (x + 1 < Nx) Mx[i] = Face(i, i + 1, eta, ChE[i] ? MathF.Min(Wc[i], Wc[i + 1]) : 0f, ref Qx[i], ref Qcx[i], ref Rx[i], dt); else Mx[i] = 0;
                    if (y + 1 < Ny) My[i] = Face(i, i + Nx, eta, ChS[i] ? MathF.Min(Wc[i], Wc[i + Nx]) : 0f, ref Qy[i], ref Qcy[i], ref Ry[i], dt); else My[i] = 0;
                }
            for (int y = 0; y < Ny; y++)
                for (int x = 0; x < Nx; x++)
                {
                    int i = y * Nx + x;
                    int v = V[i] + (x > 0 ? Mx[i - 1] : 0) + (y > 0 ? My[i - Nx] : 0) - Mx[i] - My[i];
                    if (x == Nx - 1 && v > 0) { UnitsOut += v; v = 0; }
                    V[i] = v;
                }
            for (int c = 0; c < _ctl.Length; c++) { long s = 0; for (int y = 0; y < Ny; y++) s += Mx[y * Nx + _ctl[c]]; _ctlUnits[c] += s; }
            AddInlet(q, dt);
        }
        SubstepsLast = n; CellSubstepsTotal += (long)n * V.Length;
    }

    private void AddInlet(float q, float dt)
    {
        if (q <= 0) return;
        _inCarry += (double)q * dt / _unit; long u = (long)Math.Floor(_inCarry); _inCarry -= u; UnitsIn += u;
        int each = (int)(u / _inlet.Length), extra = (int)(u % _inlet.Length);
        for (int k = 0; k < _inlet.Length; k++) V[_inlet[k]] += each + (k < extra ? 1 : 0);
    }

    private float Inertial(float q, float h, float slope, float dt)
    {
        float g = P.g, n2 = P.manning_n * P.manning_n;
        return (q - g * h * dt * slope) / (1f + g * dt * n2 * MathF.Abs(q) / (h * h * MathF.Cbrt(h)));
    }

    /// <summary>Face between i and j: surface part over (dx − wch) and, on a channel face, trench part over wch; whole units moved.</summary>
    private int Face(int i, int j, float[] eta, float wch, ref float qo, ref float qc, ref float rem, float dt)
    {
        float ei = eta[i], ej = eta[j], hmin = P.profundidad_min_flujo_m, slope = (ej - ei) / Dx;
        float flux = 0f;
        float ho = MathF.Max(ei, ej) - MathF.Max(Z[i], Z[j]);
        if (ho > hmin) { qo = Inertial(qo, ho, slope, dt); flux += qo * (Dx - wch); } else qo = 0f;
        if (wch > 0f)
        {
            float hc = MathF.Max(ei, ej) - MathF.Max(Zc[i], Zc[j]);
            if (hc > hmin) { qc = Inertial(qc, hc, slope, dt); flux += qc * wch; } else qc = 0f;
        }
        if (flux == 0f) { rem = 0f; return 0; }
        int donor = flux > 0 ? V[i] : V[j];
        float capFlux = (float)(donor * _unit / (4 * dt));
        if (MathF.Abs(flux) > capFlux) { float s = capFlux / MathF.Abs(flux); qo *= s; qc *= s; flux *= s; }
        float tot = rem + (float)(flux * dt / _unit);
        int m = (int)MathF.Truncate(tot), capU = donor / 4;
        if (m > capU) { m = capU; rem = 0f; } else if (m < -capU) { m = -capU; rem = 0f; } else rem = tot - m;
        return m;
    }

    public double QAt(int k) => _ctlUnits[k] * _unit / _lastDt;
    public long Stored() { long s = 0; foreach (var v in V) s += v; return s; }
    public long Imbalance() => UnitsIn - UnitsOut - Stored();
}

public static class AcequiaScenario
{
    private static string F(double v, string f = "0.###") => Registro.F(v, f);

    /// <summary>Ground of the hillside: falls along x (the acequia) and away from the acequia line on the field side.</summary>
    private static float Ground(AcequiaP a, double x, double y) => (float)(-a.pendiente_acequia * x + a.pendiente_campo * (a.y_acequia_m - y));

    private sealed class Res { public double[][] Q = Array.Empty<double[]>(); public bool[] Wet = Array.Empty<bool>(); public double Overflow, Stored, Ms; public long Imb; public string Info = ""; public long CellSub; }

    public static void Run(Args args, Cfg c, Registro log)
    {
        if (args.Flag("diagonal")) { RunDiagonal(c, log); return; }
        var a = c.acequia; float dt = c.agua.paso_mundo_s; int steps = (int)Math.Round(a.horas * 3600 / dt);
        log.Line($"ACEQUIA hillside {a.largo_m}x{a.ancho_m} m, acequia at y={a.y_acequia_m} m along a contour (slope {a.pendiente_acequia}), field slope {a.pendiente_campo}, trench depth {a.profundidad_zanja_m} m, {steps} steps of {dt} s, control x={string.Join('/', a.caras_control_x_m)} m, wet > {a.umbral_mojado_m} m on the field");
        for (int wI = 0; wI < a.anchos_zanja_m.Length; wI++)
        {
            float w = a.anchos_zanja_m[wI], q = a.caudales_m3s[Math.Min(wI, a.caudales_m3s.Length - 1)];
            log.Line($"== trench width {w} m, inflow {q} m3/s");
            var rf = Reference(a, c, w, q, steps, dt);
            Report(log, "ref-0.5m", rf, null, q, a, dt);
            Report(log, "face-2m", FaceChannel(a, c, w, q, steps, dt), rf, q, a, dt);
            Report(log, "carved-2m", Plain(a, c, w, q, steps, dt, carve: true), rf, q, a, dt);
            Report(log, "none-2m", Plain(a, c, w, q, steps, dt, carve: false), rf, q, a, dt);
        }
    }

    private static void Report(Registro log, string name, Res r, Res? rf, float q, AcequiaP a, float dt)
    {
        var parts = new List<string>();
        for (int k = 0; k < r.Q.Length; k++)
        {
            var s = r.Q[k]; double steady = s.Skip(s.Length - 10).Average();
            int t50 = Array.FindIndex(s, v => v >= 0.5 * q);
            string cmp = "";
            if (rf != null)
            {
                var sr = rf.Q[k]; double steadyR = sr.Skip(sr.Length - 10).Average(); int t50R = Array.FindIndex(sr, v => v >= 0.5 * q);
                cmp = $" err={F(100 * (steady - steadyR) / steadyR, "0.0")}% t50_diff_min={(t50 < 0 || t50R < 0 ? "n/a" : F((t50 - t50R) * dt / 60, "0"))}";
            }
            parts.Add($"x={a.caras_control_x_m[k]}: steady={F(steady, "0.0000")} m3/s ({F(100 * steady / q, "0.0")}% of inflow) t50_min={(t50 < 0 ? "never" : F(t50 * dt / 60, "0"))}{cmp}");
        }
        string iou = rf == null ? "" : $" IoU_wet_field={F(Escenarios.Iou(r.Wet, rf.Wet), "0.000")}";
        log.Line($"ACEQUIA {name}: {string.Join(" | ", parts)} | wet_field_cells_2m={Escenarios.Count(r.Wet)}{iou} overflow_m3={F(r.Overflow, "0.0")} stored_m3={F(r.Stored, "0.0")} ms_per_step={F(r.Ms, "0.00")} cell_substeps={r.CellSub:N0} imbalance_units={r.Imb} {r.Info}");
    }

    private static Grid Hill(AcequiaP a, Cfg c, float cell, Func<int, int, bool> trench, float trenchDepth)
    {
        int nx = (int)Math.Round(a.largo_m / cell), ny = (int)Math.Round(a.ancho_m / cell);
        var z = new float[nx * ny]; var ch = new byte[nx * ny];
        for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++)
        {
            int i = y * nx + x; z[i] = Ground(a, (x + 0.5) * cell, (y + 0.5) * cell);
            if (trench(x, y)) { z[i] -= trenchDepth; ch[i] = 1; }
        }
        return new Grid(nx, ny, cell, z, ch, c.valle);
    }

    private static int[] Ctl(AcequiaP a, float cell) => Water2.ControlColumns(cell, a.caras_control_x_m);

    /// <summary>0.5 m with the trench carved: rows whose cell centre lies within w/2 of the acequia line.</summary>
    private static Res Reference(AcequiaP a, Cfg c, float w, float q, int steps, float dt)
    {
        float cell = a.celda_ref_m; int rows = Math.Max(1, (int)Math.Round(w / cell)); int y0 = (int)Math.Round(a.y_acequia_m / cell) - rows / 2;
        var g = Hill(a, c, cell, (x, y) => y >= y0 && y < y0 + rows, a.profundidad_zanja_m);
        var m = new IntWater("ref", g, c.agua, 16, Ctl(a, cell));
        return RunInt(m, g, a, q, steps, dt, cell, (x, y) => y >= y0 && y < y0 + rows, a.profundidad_zanja_m);
    }

    /// <summary>2 m without a face channel: carve = the acequia row lowered by the trench depth (2 m wide channel); otherwise plain hillside.</summary>
    private static Res Plain(AcequiaP a, Cfg c, float w, float q, int steps, float dt, bool carve)
    {
        float cell = a.celda_m; int yA = (int)(a.y_acequia_m / cell);
        var g = Hill(a, c, cell, (x, y) => y == yA, carve ? a.profundidad_zanja_m : 0f);
        var m = new IntWater(carve ? "carved" : "none", g, c.agua, 16, Ctl(a, cell));
        return RunInt(m, g, a, q, steps, dt, cell, (x, y) => carve && y == yA, a.profundidad_zanja_m);
    }

    private static Res RunInt(IntWater m, Grid g, AcequiaP a, float q, int steps, float dt, float cell, Func<int, int, bool> trench, float trenchDepth)
    {
        var r = new Res { Q = a.caras_control_x_m.Select(_ => new double[steps]).ToArray() };
        var ms = new List<double>();
        for (int s = 0; s < steps; s++)
        {
            var t0 = Stopwatch.GetTimestamp(); m.Advance(dt, q); ms.Add(Stopwatch.GetElapsedTime(t0).TotalMilliseconds);
            for (int k = 0; k < r.Q.Length; k++) r.Q[k][s] = m.QAt(k);
            r.CellSub += m.CellSubstepsLastStep;
        }
        // field depth = water above the original ground (in a trench cell, minus the trench depth)
        float FieldDepth(int x, int y) { float d = m.DepthAt(x, y); return trench(x, y) ? MathF.Max(0, d - trenchDepth) : d; }
        int f = (int)Math.Round(a.celda_m / cell);
        r.Wet = WetRaster(g.Nx, g.Ny, f, FieldDepth, f > 1 ? trench : (x, y) => false, a.umbral_mojado_m);
        double area = (double)cell * cell; double of = 0;
        for (int y = 0; y < g.Ny; y++) for (int x = 0; x < g.Nx; x++) of += FieldDepth(x, y) * area;
        r.Overflow = of; r.Stored = m.TotalVolumeM3(); r.Ms = Banco.Mediana(ms); r.Imb = m.Imbalance(); r.Info = $"substeps_last={m.SubstepsLastStep}";
        return r;
    }

    /// <summary>Wet field on the 2 m raster: a 2 m cell is wet if at least half of its non-trench sub-cells have field depth > thr.</summary>
    private static bool[] WetRaster(int nx, int ny, int f, Func<int, int, float> depth, Func<int, int, bool> trench, float thr)
    {
        int cx = nx / f, cy = ny / f; var w = new bool[cx * cy];
        for (int y = 0; y < cy; y++) for (int x = 0; x < cx; x++)
        {
            int n = 0, wet = 0;
            for (int j = 0; j < f; j++) for (int i = 0; i < f; i++) { int xx = x * f + i, yy = y * f + j; if (trench(xx, yy)) continue; n++; if (depth(xx, yy) > thr) wet++; }
            w[y * cx + x] = n > 0 && wet * 2 >= n;
        }
        return w;
    }

    // ------------------------------------------------------------------ diagonal acequia (45°): the channel is a 4-connected staircase
    // at every resolution (it cannot flow through cell corners). Square of diagonal_lado_m; the acequia follows x = y downhill (slope
    // pendiente_acequia along the diagonal), the field falls pendiente_campo on the side y > x. Reference 0.5 m: band of cells with
    // 0 <= X − Y < k, k = max(2, round(w·√2 / 0.5)) (the narrowest 4-connected staircase). 2 m: cells with X − Y in {0, 1}; the face model
    // has channel faces E of (k, k) and S of (k+1, k).
    private static void RunDiagonal(Cfg c, Registro log)
    {
        var a = c.acequia; float dt = c.agua.paso_mundo_s; int steps = (int)Math.Round(a.horas * 3600 / dt); float L = a.diagonal_lado_m;
        float Gd(double x, double y) => (float)(-a.pendiente_acequia * (x + y) / Math.Sqrt(2) - a.pendiente_campo * (y - x) / Math.Sqrt(2));
        var ctlX = a.caras_control_diagonal_x_m;
        log.Line($"ACEQUIA-DIAGONAL square {L} m, acequia along x = y (slope {a.pendiente_acequia} along the diagonal), field slope {a.pendiente_campo} on y > x, trench {a.profundidad_zanja_m} m, {steps} steps, control x={string.Join('/', ctlX)} m");
        var ad = new AcequiaP { caras_control_x_m = ctlX, umbral_mojado_m = a.umbral_mojado_m, celda_m = a.celda_m };
        for (int wI = 0; wI < a.anchos_zanja_m.Length; wI++)
        {
            float w = a.anchos_zanja_m[wI], q = a.caudales_m3s[Math.Min(wI, a.caudales_m3s.Length - 1)];
            log.Line($"== trench width {w} m, inflow {q} m3/s");
            Grid MakeGrid(float cell, Func<int, int, bool> tr, float depth)
            {
                int n = (int)Math.Round(L / cell); var z = new float[n * n]; var ch = new byte[n * n];
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { int i = y * n + x; z[i] = Gd((x + 0.5) * cell, (y + 0.5) * cell); if (tr(x, y)) { z[i] -= depth; ch[i] = 1; } }
                return new Grid(n, n, cell, z, ch, c.valle);
            }
            float rc = a.celda_ref_m; int k = Math.Max(2, (int)Math.Round(w * Math.Sqrt(2) / rc));
            Func<int, int, bool> refTr = (x, y) => x - y >= 0 && x - y < k;
            var gr = MakeGrid(rc, refTr, a.profundidad_zanja_m);
            var rf = RunInt(new IntWater("ref", gr, c.agua, 16, Water2.ControlColumns(rc, ctlX)), gr, ad, q, steps, dt, rc, refTr, a.profundidad_zanja_m);
            Report(log, $"ref-0.5m (band k={k})", rf, null, q, ad, dt);
            float cc = a.celda_m; Func<int, int, bool> tr2 = (x, y) => x - y == 0 || x - y == 1;
            // face channel
            {
                int n = (int)Math.Round(L / cc); var z = new float[n * n]; var zc = new float[n * n]; var wc = new float[n * n]; var chE = new bool[n * n]; var chS = new bool[n * n];
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    int i = y * n + x; z[i] = Gd((x + 0.5) * cc, (y + 0.5) * cc); zc[i] = z[i];
                    if (tr2(x, y)) { zc[i] = z[i] - a.profundidad_zanja_m; wc[i] = w; chE[i] = x - y == 0 && x + 1 < n; chS[i] = x - y == 1 && y + 1 < n; }
                }
                var m = new AcequiaWater(n, n, cc, z, zc, wc, chE, chS, new[] { 0 }, Water2.ControlColumns(cc, ctlX), c.agua);
                var r = new Res { Q = ctlX.Select(_ => new double[steps]).ToArray() }; var ms = new List<double>();
                for (int s = 0; s < steps; s++) { var t0 = Stopwatch.GetTimestamp(); m.Advance(dt, q); ms.Add(Stopwatch.GetElapsedTime(t0).TotalMilliseconds); for (int j = 0; j < ctlX.Length; j++) r.Q[j][s] = m.QAt(j); }
                r.Wet = WetRaster(n, n, 1, (x, y) => m.FieldDepth(y * n + x), (x, y) => false, a.umbral_mojado_m);
                double of = 0; for (int i = 0; i < n * n; i++) of += m.FieldDepth(i) * cc * cc;
                r.Overflow = of; r.Stored = m.Stored() * c.agua.UnitM3; r.Ms = Banco.Mediana(ms); r.Imb = m.Imbalance(); r.CellSub = m.CellSubstepsTotal; r.Info = $"substeps_last={m.SubstepsLast} (single thread, all cells)";
                Report(log, "face-2m", r, rf, q, ad, dt);
            }
            foreach (bool carve in new[] { true, false })
            {
                Func<int, int, bool> trI = carve ? tr2 : (x, y) => x == 0 && y == 0; // none: only the inlet cell is marked (not lowered)
                var g2 = MakeGrid(cc, trI, carve ? a.profundidad_zanja_m : 0f);
                var r2 = RunInt(new IntWater(carve ? "carved" : "none", g2, c.agua, 16, Water2.ControlColumns(cc, ctlX)), g2, ad, q, steps, dt, cc, carve ? tr2 : (x, y) => false, a.profundidad_zanja_m);
                Report(log, carve ? "carved-2m" : "none-2m", r2, rf, q, ad, dt);
            }
        }
    }

    private static Res FaceChannel(AcequiaP a, Cfg c, float w, float q, int steps, float dt)
    {
        float cell = a.celda_m; int nx = (int)Math.Round(a.largo_m / cell), ny = (int)Math.Round(a.ancho_m / cell), yA = (int)(a.y_acequia_m / cell);
        var z = new float[nx * ny]; var zc = new float[nx * ny]; var wc = new float[nx * ny]; var chE = new bool[nx * ny];
        for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++)
        {
            int i = y * nx + x; z[i] = Ground(a, (x + 0.5) * cell, (y + 0.5) * cell); zc[i] = z[i];
            if (y == yA) { zc[i] = z[i] - a.profundidad_zanja_m; wc[i] = w; chE[i] = x + 1 < nx; }
        }
        var m = new AcequiaWater(nx, ny, cell, z, zc, wc, chE, new bool[nx * ny], new[] { yA * nx }, Ctl(a, cell), c.agua);
        var r = new Res { Q = a.caras_control_x_m.Select(_ => new double[steps]).ToArray() }; var ms = new List<double>();
        for (int s = 0; s < steps; s++)
        {
            var t0 = Stopwatch.GetTimestamp(); m.Advance(dt, q); ms.Add(Stopwatch.GetElapsedTime(t0).TotalMilliseconds);
            for (int k = 0; k < r.Q.Length; k++) r.Q[k][s] = m.QAt(k);
        }
        r.Wet = WetRaster(nx, ny, 1, (x, y) => m.FieldDepth(y * nx + x), (x, y) => false, a.umbral_mojado_m);
        double of = 0; for (int i = 0; i < nx * ny; i++) of += m.FieldDepth(i) * cell * cell;
        r.Overflow = of; r.Stored = m.Stored() * c.agua.UnitM3; r.Ms = Banco.Mediana(ms); r.Imb = m.Imbalance(); r.CellSub = m.CellSubstepsTotal; r.Info = $"substeps_last={m.SubstepsLast} (single thread, all cells)";
        return r;
    }
}
