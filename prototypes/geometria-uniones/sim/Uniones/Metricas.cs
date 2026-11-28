// PROTOTIPO DESECHABLE — NO PARA PRODUCCIÓN. Métricas objetivas K1–K7 sobre la forma y la malla.
using System.Globalization;

namespace Uniones;

public sealed class Metr
{
    public string Caso = "", Enfoque = "", Motivo = "";
    public bool Conflicto;
    public double IdealM2, HuellaM2, HuecosM2, ExtraM2, SolapeM2, MallaVsPoligonoM2, TerrenoAsomaCm;
    public int Componentes, HuecosInteriores, Motas;
    public double AnchoErrMaxPct;
    public double SaltoInteriorCm, SaltoBordeCm, SaltoGlobalCm;
    public int Celdas, Vertices, Triangulos, TexBytes;
    public string HashCeldas = "", HashMalla = "";
    public bool Determinista;
    public double MsForma, MsCeldas, MsTextura;
    public double AreaRellenoTeoricoM2;
    public double MaxCutFillM;
    public V2 PosAsoma, PosSalto;
    public string DebugAsoma = "";

    public static string F(double v, string fmt = "0.00") => v.ToString(fmt, CultureInfo.InvariantCulture);

    public string Fila() =>
        $"{Caso,-9} {Enfoque,-2} conf={(Conflicto ? "SI" : "no"),-2} huecos={F(HuecosM2, "0.000"),6} solape={F(SolapeM2, "0.000"),6} malla_vs_pol={F(MallaVsPoligonoM2, "0.000"),5} extra={F(ExtraM2),6} ideal={F(IdealM2, "0.0"),6} " +
        $"comp={Componentes} hueco_int={HuecosInteriores} motas={Motas} ancho_err%={F(AnchoErrMaxPct, "0.0"),5} " +
        $"salto_int_cm={F(SaltoInteriorCm, "0.00"),5} salto_borde_cm={F(SaltoBordeCm, "0.00"),5} salto_glob_cm={F(SaltoGlobalCm, "0.00"),5} asoma_cm={F(TerrenoAsomaCm, "0.00"),5} " +
        $"celdas={Celdas,4} tris={Triangulos,4} det={(Determinista ? "ok" : "NO")} ms_forma={F(MsForma, "0.000")} ms_celdas={F(MsCeldas, "0.000")} ms_tex={F(MsTextura, "0.000")}";
}

public static class Metricas
{
    public static double Ancho(IForma f, V2 centro, V2 normal, double semi)
    {
        const double paso = 0.02;
        double ext = semi + 2.5;
        if (f.Sd(centro) > 0) return 0;
        double izq = 0, der = 0;
        while (izq < ext && f.Sd(centro + normal * (izq + paso)) <= 0) izq += paso;
        while (der < ext && f.Sd(centro - normal * (der + paso)) <= 0) der += paso;
        return izq + der;
    }

    public static Metr Evaluar(Caso caso, Terreno ter, Params p, IForma f, Rejilla terreno, double sm)
    {
        var red = caso.Red;
        var a = f as FormaA;                                   // solo A tiene malla propia
        var origen = a ?? (f as FormaC)?.Origen;               // C comparte la forma de A
        var m = new Metr { Caso = caso.Nombre, Enfoque = f.Nombre, Conflicto = origen?.Conflicto ?? false, Motivo = origen?.Motivo ?? "" };
        var ideal = new Ideal(red);
        var ras = a?.Rasante;
        // los extremos libres de la red no son uniones: se excluyen de huecos, exceso y anchos
        var libres = Enumerable.Range(0, red.Nodos.Count).Where(n => red.Grado(n) == 1).Select(n => red.Nodos[n]).ToArray();
        bool Libre(V2 q) { foreach (var l in libres) if ((q - l).Len < 3.0) return true; return false; }

        double mg = 3 + red.Tramos.Max(t => t.Mitad);
        double x0 = red.Nodos.Min(v => v.X) - mg, x1 = red.Nodos.Max(v => v.X) + mg, y0 = red.Nodos.Min(v => v.Y) - mg, y1 = red.Nodos.Max(v => v.Y) + mg;
        double s = p.MuestreoM;
        int nx = (int)Math.Ceiling((x1 - x0) / s), ny = (int)Math.Ceiling((y1 - y0) / s);
        var mask = new bool[nx * ny];
        var cnt = new int[nx * ny];
        var zmesh = new float[nx * ny];
        var cubierto = new bool[nx * ny];
        var surf = new double[nx * ny];
        var terr = new double[nx * ny];
        double Px(int i) => x0 + (i + 0.5) * s;
        double Py(int j) => y0 + (j + 0.5) * s;

        if (a != null) RasterMalla(a.Malla, x0, y0, s, nx, ny, cnt, cubierto, zmesh);

        double areaPx = s * s;
        for (int j = 0; j < ny; j++)
            for (int i = 0; i < nx; i++)
            {
                int k = j * nx + i; var q = new V2(Px(i), Py(j));
                bool enIdeal = ideal.F(q) <= 0;
                bool en = a != null ? cubierto[k] : f.Sd(q) <= 0;
                mask[k] = en;
                if (enIdeal) m.IdealM2 += areaPx;
                if (en) m.HuellaM2 += areaPx;
                if (!Libre(q))
                {
                    if (enIdeal && !en) m.HuecosM2 += areaPx;
                    if (en && !enIdeal) m.ExtraM2 += areaPx;
                }
                if (a != null && cnt[k] >= 2) m.SolapeM2 += areaPx;
                if (a != null && f is FormaA && cubierto[k] != (a.Sd(q) <= 0)) m.MallaVsPoligonoM2 += areaPx;
                terr[k] = terreno.Bil(q.X, q.Y);
                surf[k] = terr[k];
                if (f is FormaA && cubierto[k])
                {
                    surf[k] = zmesh[k];   // la malla se dibuja encima (sesgo de profundidad); el terreno que asoma se mide aparte
                    double asoma = (terr[k] - zmesh[k]) * 100;
                    if (asoma > m.TerrenoAsomaCm) { m.TerrenoAsomaCm = asoma; m.PosAsoma = q; m.DebugAsoma = $"zmesh={zmesh[k]:0.000} terr={terr[k]:0.000} rasante={ras!.H(q):0.000} sd={f.Sd(q):0.00}"; }
                }
            }

        Conectividad(mask, nx, ny, areaPx, m);
        Saltos(mask, cubierto, f is FormaA, zmesh, terr, surf, nx, ny, m, x0, y0, s);

        // fidelidad de ancho a una distancia de la unión fuera de los núcleos
        for (int e = 0; e < red.Tramos.Count; e++)
        {
            var t = red.Tramos[e];
            foreach (bool desdeA in new[] { true, false })
            {
                int nodo = desdeA ? t.A : t.B;
                if (red.Grado(nodo) < 3 && !(red.Grado(nodo) == 2 && red.Nodos.Count > 8)) continue;
                if (sm > t.Largo / 2 - 0.5 && red.Grado(desdeA ? t.B : t.A) != 1) continue;
                if (sm > t.Largo - 0.5) continue;
                var dir = desdeA ? t.Dir : -t.Dir;
                var q = red.Nodos[nodo] + dir * sm;
                double w = Ancho(f, q, dir.Perp, t.Mitad);
                m.AnchoErrMaxPct = Math.Max(m.AnchoErrMaxPct, Math.Abs(w - t.Ancho) / t.Ancho * 100);
            }
        }
        if (origen != null) m.AreaRellenoTeoricoM2 = origen.Uniones.Sum(u => u.AreaRelleno);
        return m;
    }

    private static void RasterMalla(MallaA ma, double x0, double y0, double s, int nx, int ny, int[] cnt, bool[] cubierto, float[] zmesh)
    {
        for (int t = 0; t < ma.Triangulos; t++)
        {
            int ia = ma.I[t * 3], ib = ma.I[t * 3 + 1], ic = ma.I[t * 3 + 2];
            var A = new V2(ma.V[ia * 3], ma.V[ia * 3 + 1]); var B = new V2(ma.V[ib * 3], ma.V[ib * 3 + 1]); var C = new V2(ma.V[ic * 3], ma.V[ic * 3 + 1]);
            double za = ma.V[ia * 3 + 2], zb = ma.V[ib * 3 + 2], zc = ma.V[ic * 3 + 2];
            double area = V2.Cross(B - A, C - A);
            if (Math.Abs(area) < 1e-12) continue;
            int i0 = Math.Max(0, (int)Math.Floor((Math.Min(A.X, Math.Min(B.X, C.X)) - x0) / s) - 1), i1 = Math.Min(nx - 1, (int)Math.Ceiling((Math.Max(A.X, Math.Max(B.X, C.X)) - x0) / s) + 1);
            int j0 = Math.Max(0, (int)Math.Floor((Math.Min(A.Y, Math.Min(B.Y, C.Y)) - y0) / s) - 1), j1 = Math.Min(ny - 1, (int)Math.Ceiling((Math.Max(A.Y, Math.Max(B.Y, C.Y)) - y0) / s) + 1);
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    var q = new V2(x0 + (i + 0.5) * s, y0 + (j + 0.5) * s);
                    double w0 = V2.Cross(B - q, C - q) / area, w1 = V2.Cross(C - q, A - q) / area, w2 = 1 - w0 - w1;
                    const double e = 1e-9;
                    int k = j * nx + i;
                    if (w0 >= -e && w1 >= -e && w2 >= -e)
                    {
                        cubierto[k] = true;
                        zmesh[k] = (float)(w0 * za + w1 * zb + w2 * zc);
                    }
                    if (w0 > e && w1 > e && w2 > e) cnt[k]++;
                }
        }
    }

    private static void Conectividad(bool[] mask, int nx, int ny, double areaPx, Metr m)
    {
        var vis = new bool[mask.Length];
        var cola = new Queue<int>();
        double minArea = 0.05;
        for (int k0 = 0; k0 < mask.Length; k0++)
        {
            if (vis[k0]) continue;
            bool valor = mask[k0];
            int n = 0; bool toca = false;
            vis[k0] = true; cola.Enqueue(k0);
            while (cola.Count > 0)
            {
                int k = cola.Dequeue(); n++;
                int i = k % nx, j = k / nx;
                if (i == 0 || j == 0 || i == nx - 1 || j == ny - 1) toca = true;
                if (i > 0) Visita(k - 1);
                if (i < nx - 1) Visita(k + 1);
                if (j > 0) Visita(k - nx);
                if (j < ny - 1) Visita(k + nx);
            }
            double area = n * areaPx;
            if (valor) { if (area >= minArea) m.Componentes++; else m.Motas++; }
            else if (!toca) { if (area >= minArea) m.HuecosInteriores++; else m.Motas++; }
            void Visita(int q) { if (!vis[q] && mask[q] == valor) { vis[q] = true; cola.Enqueue(q); } }
        }
    }

    private static void Saltos(bool[] mask, bool[] cubierto, bool esA, float[] zmesh, double[] terr, double[] surf, int nx, int ny, Metr m, double x0, double y0, double s)
    {
        for (int j = 1; j < ny - 1; j++)
            for (int i = 1; i < nx - 1; i++)
            {
                int k = j * nx + i;
                double dx = Math.Abs(surf[k + 1] - 2 * surf[k] + surf[k - 1]), dy = Math.Abs(surf[k + nx] - 2 * surf[k] + surf[k - nx]);
                double d = Math.Max(dx, dy) * 100;
                if (d > m.SaltoGlobalCm) m.SaltoGlobalCm = d;
                if (mask[k] && mask[k - 1] && mask[k + 1] && mask[k - nx] && mask[k + nx])
                    if (d > m.SaltoInteriorCm) { m.SaltoInteriorCm = d; m.PosSalto = new V2(x0 + (i + 0.5) * s, y0 + (j + 0.5) * s); }
                if (esA && cubierto[k] && !(cubierto[k - 1] && cubierto[k + 1] && cubierto[k - nx] && cubierto[k + nx]))
                    m.SaltoBordeCm = Math.Max(m.SaltoBordeCm, Math.Abs(zmesh[k] - terr[k]) * 100);
            }
    }
}
