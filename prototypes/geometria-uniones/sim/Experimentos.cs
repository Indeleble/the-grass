// PROTOTIPO DESECHABLE — NO PARA PRODUCCIÓN. Experimentos de uniones: casos mínimos (A, B, C) y barridos para proponer límites.
using Uniones;

namespace Base;

public static class ExpUniones
{
    public static Params Cargar(Args a) => Params.Load(Json.Path_(a, "params", "uniones.params.json"));

    /// <summary>Evalúa un caso con los tres enfoques y devuelve las métricas (A, B, C).</summary>
    public static List<Metr> Ejecutar(Uniones.Caso caso, Params p, bool tiempos)
    {
        var ter = new Terreno(p, caso.PendienteGrados);
        var fa = new FormaA(caso, ter, p);
        var fb = new FormaB(caso, p);
        var fc = new FormaC(fa);
        var res = new List<Metr>();
        // distancia de medida del ancho: fuera del núcleo más grande de A, igual para los tres enfoques
        double sm = Math.Max(6, fa.Uniones.Where(u => !u.Conflicto).Select(u => u.RNucleo).DefaultIfEmpty(0).Max() + 1);
        foreach (IForma f in new IForma[] { fa, fb, fc })
        {
            var rej = Terraformar.Aplanar(ter, fa.Rasante, f, p);
            var m = Metricas.Evaluar(caso, ter, p, f, rej, sm);
            if (f is FormaA) { m.Vertices = fa.Malla.Vertices; m.Triangulos = fa.Malla.Triangulos; }
            var (celdas, hash) = Terraformar.Celdas(f, p);
            m.Celdas = celdas; m.HashCeldas = hash.ToString("x16");
            // determinismo: segunda construcción independiente
            IForma g = f switch { FormaA => new FormaA(caso, ter, p), FormaB => new FormaB(caso, p), _ => new FormaC(new FormaA(caso, ter, p)) };
            var (_, hash2) = Terraformar.Celdas(g, p);
            ulong hm = f is FormaA x ? Terraformar.HashMalla(x.Malla) : 0, hm2 = g is FormaA y ? Terraformar.HashMalla(y.Malla) : 0;
            m.HashMalla = hm.ToString("x16");
            m.Determinista = hash == hash2 && hm == hm2;
            m.MaxCutFillM = MaxCorteRelleno(ter, fa.Rasante, f, p);
            if (tiempos) Tiempos(caso, ter, p, f, m);
            res.Add(m);
        }
        return res;
    }

    private static void Tiempos(Uniones.Caso caso, Terreno ter, Params p, IForma f, Metr m)
    {
        m.MsForma = f switch
        {
            FormaA or FormaC => Banco.Medir("forma", () => new FormaA(caso, ter, p), 2, 9).MedianaMs,
            _ => Banco.Medir("forma", () => new FormaB(caso, p), 2, 9).MedianaMs,
        };
        m.MsCeldas = Banco.Medir("celdas", () => Terraformar.Celdas(f, p), 1, 5).MedianaMs;
        if (f is not FormaA)
        {
            m.MsTextura = Banco.Medir("textura", () => Terraformar.Textura(f, p, out _), 1, 3).MedianaMs;
            Terraformar.Textura(f, p, out int lado);
            m.TexBytes = lado * lado * 2;
        }
    }

    private static double MaxCorteRelleno(Terreno ter, Rasante ras, IForma f, Params p)
    {
        double max = 0, o = -p.MarcoM / 2;
        int n = (int)Math.Round(p.MarcoM / p.CeldaM);
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                var q = new V2(o + (i + 0.5) * p.CeldaM, o + (j + 0.5) * p.CeldaM);
                if (f.Sd(q) <= 0) max = Math.Max(max, Math.Abs(ras.H(q) - ter.H(q)));
            }
        return max;
    }

    public static void Casos(Args a, Registro log)
    {
        var p = Cargar(a);
        string solo = a.Str("caso", "");
        log.Line($"# casos mínimos, celda={p.CeldaM} radio_esquina={p.RadioEsquinaM} suavizado={p.SuavizadoM} muestreo={p.MuestreoM}");
        foreach (var c in Uniones.Casos.Minimos(p))
        {
            if (solo.Length > 0 && c.Nombre != solo) continue;
            log.Line($"## {c.Nombre}: {c.Descripcion}");
            foreach (var m in Ejecutar(c, p, true))
            {
                log.Line(m.Fila() + $" cortes_rellenos_max_m={Registro.F(m.MaxCutFillM)} hash_celdas={m.HashCeldas}" + (m.Conflicto ? $" MOTIVO: {m.Motivo}" : ""));
                if (m.SaltoInteriorCm > 0.5) log.Line($"      salto interior máximo en {m.PosSalto}");
                if (m.TerrenoAsomaCm > 0.5) log.Line($"      asoma en {m.PosAsoma}: {m.DebugAsoma}");
            }
        }
    }

    /// <summary>Huecos finos de A (0,02 m de muestreo) y altura del terreno frente a la malla en cada hueco: busca rendijas que el muestreo de 0,1 m no ve.</summary>
    public static void Fino(Args a, Registro log)
    {
        var p = Cargar(a);
        foreach (var c in Uniones.Casos.Minimos(p))
        {
            var ter = new Terreno(p, c.PendienteGrados);
            var fa = new FormaA(c, ter, p);
            var ideal = new Ideal(c.Red);
            var libres = Enumerable.Range(0, c.Red.Nodos.Count).Where(n => c.Red.Grado(n) == 1).Select(n => c.Red.Nodos[n]).ToArray();
            double s = 0.02, area = 0; V2 peor = default; int n = 0;
            for (double y = -30; y < 30; y += s)
                for (double x = -30; x < 30; x += s)
                {
                    var q = new V2(x, y);
                    if (libres.Any(l => (q - l).Len < 3)) continue;
                    if (ideal.F(q) <= 0 && fa.Sd(q) > 0) { area += s * s; peor = q; n++; }
                }
            log.Line($"{c.Nombre,-9} huecos finos A: {Registro.F(area, "0.0000")} m² en {n} muestras (último en {peor})");
        }
    }

    public static void Barridos(Args a, Registro log)
    {
        var p = Cargar(a);
        double L = p.LargoRamaM;
        void Corre(string etiqueta, Uniones.Caso c)
        {
            var r = Ejecutar(c, p, false);
            double rn = new FormaA(c, new Terreno(p, 0), p).Uniones.Max(u => u.Conflicto ? 0 : u.RNucleo);
            string Col(Metr m) => $"hue={Metr.F(m.HuecosM2, "0.00")} ext={Metr.F(m.ExtraM2, "0.0")} anc%={Metr.F(m.AnchoErrMaxPct, "0.0")} comp={m.Componentes}/{m.HuecosInteriores}";
            log.Line($"{etiqueta,-26} Rnuc={Metr.F(rn, "0.0"),5} A[{(r[0].Conflicto ? "CONFLICTO" : "ok")} {Col(r[0])} sol={Metr.F(r[0].SolapeM2, "0.00")} salto={Metr.F(r[0].SaltoInteriorCm, "0.0")}/{Metr.F(r[0].SaltoBordeCm, "0.0")}] B[{Col(r[1])} salto={Metr.F(r[1].SaltoInteriorCm, "0.0")}] C[{Col(r[2])}] relleno_teo={Metr.F(r[0].AreaRellenoTeoricoM2, "0.0")}");
            if (r[0].Conflicto) log.Line("      " + r[0].Motivo);
        }
        log.Line("# barrido de ángulo (T de dos ramas rectas y una a θ)");
        foreach (double w in new[] { 1.5, 3, 4 })
            foreach (double th in new[] { 15.0, 20, 25, 30, 40, 45, 60, 90, 120 })
                Corre($"ang{th} w{w}", Uniones.Casos.T($"ang{th}", th, w, w, L));
        log.Line("# barrido del número de ramas (equiespaciadas)");
        foreach (double w in new[] { 2.0, 3, 4 })
            foreach (int n in new[] { 3, 4, 5, 6, 7 })
            {
                var ang = Enumerable.Range(0, n).Select(i => 360.0 * i / n).ToArray();
                Corre($"ramas{n} w{w}", new() { Nombre = $"ramas{n}", Red = Uniones.Casos.Estrella(ang, ang.Select(_ => w).ToArray(), L) });
            }
        log.Line("# barrido de distancia entre uniones (camino principal + dos ramas)");
        foreach (var (w, wr) in new[] { (4.0, 2.0), (3.0, 3.0), (1.5, 1.5) })
            foreach (double d in new[] { 2.0, 3, 4, 5, 6, 8, 10, 14 })
                Corre($"dist{d} w{w}/{wr}", Uniones.Casos.Lateral($"dist{d}", d, w, wr, L));
        log.Line("# barrido de ramas de distinto ancho (T a 90°)");
        foreach (var (w, wr) in new[] { (4.0, 1.5), (4.0, 2), (4.0, 3), (1.5, 4.0), (1.5, 3.0), (3.0, 1.5) })
            Corre($"anchos {w}/{wr}", Uniones.Casos.T("anchos", 90, w, wr, L));
        log.Line("# barrido de ángulo con ramas de distinto ancho (4 principal, 2 rama)");
        foreach (double th in new[] { 20.0, 30, 45, 60 })
            Corre($"ang{th} w4/2", Uniones.Casos.T("angw", th, 4, 2, L));
    }
}
