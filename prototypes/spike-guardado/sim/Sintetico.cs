// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-9 ¿cuánto ocupa y tarda guardar una partida de 4 y 8 km y qué parte del terreno se guarda como diferencias? / Fecha: 2026-12-01
// Synthetic but realistic state on top of the SP-1b valley: same keys for every option, keyed hash (ADR-0005), no global Random.
using System.Diagnostics;
using Gen;

namespace Base;

public sealed record Valle(int[] H, byte[] Capa, byte[] Fondo, int[] Techo, byte[] Form, int StartCell, double Ms);

public static class Generador
{
    /// <summary>Full regeneration R1 (ADR-0009): the whole valley from the normalized seed, no settle, no view.</summary>
    public static Valle Regenerar(Cabecera c)
    {
        var t0 = Stopwatch.GetTimestamp();
        var p = new P { tamano_mapa_m = c.TamanoMapaM, tec_cauce_modo = c.CaudeModo };
        var w = new World(p, c.SemillaNormalizada) { Threads = Environment.ProcessorCount };
        w.Run(settle: false, view: false);
        return new Valle(w.H, w.Capa, w.Fondo, w.TechoFondo, w.Form, w.StartCell, Stopwatch.GetElapsedTime(t0).TotalMilliseconds);
    }

    public static ulong HashValle(int[] h, byte[] capa, byte[] fondo, int[] techo)
    {
        ulong a = XxHash64.Of(System.Runtime.InteropServices.MemoryMarshal.AsBytes<int>(h), 1);
        ulong b = XxHash64.Of(capa, 2), c = XxHash64.Of(fondo, 3);
        ulong d = XxHash64.Of(System.Runtime.InteropServices.MemoryMarshal.AsBytes<int>(techo), 4);
        return XxHash64.Of4(0, a, b, c, d);
    }
}

public static class Sintetico
{
    static readonly KeyedRandom Kr = new("sp9-estado-sintetico");
    static ulong B(string p, ulong a, ulong b = 0) => Kr.Bits(KeyedRandom.Purpose(p), a, b);

    public static Estado Construir(Valle v, double tamanoM, long plantas, double fracEditados, int colonos = 1000, int fallecidos = 5000)
    {
        var e = new Estado(); e.Dimensionar(tamanoM);
        e.Cab.HashValle = Generador.HashValle(v.H, v.Capa, v.Fondo, v.Techo);
        int N = e.N, W = e.W;
        e.Altura = (int[])v.H.Clone(); e.RefF3 = (int[])v.H.Clone();
        e.Capa = v.Capa; e.Fondo = v.Fondo; e.TechoFondo = v.Techo; e.Editado = new bool[e.NC];
        e.ZonaU = new ushort[N]; e.ZonaE = new ushort[N]; e.Ocup = new byte[N];
        Terreno(e, v, fracEditados);
        Agua(e, v);
        Humedad(e, v);
        Plantas(e, plantas);
        Colonos(e, colonos, fallecidos);
        Otras(e);
        return e;
    }

    // Edited chunks: a contiguous blob around the start (rank by distance with noise), half of each chunk flattened.
    static void Terreno(Estado e, Valle v, double frac)
    {
        int sc = e.TrozoDe(v.StartCell), sx = sc % e.CW, sy = sc / e.CW;
        var rank = new (long key, int c)[e.NC];
        for (int c = 0; c < e.NC; c++)
        {
            long dx = c % e.CW - sx, dy = c / e.CW - sy;
            long d2 = (dx * dx + dy * dy) * 1000 + (long)(B("rango", (ulong)c) % 700);
            rank[c] = (d2, c);
        }
        Array.Sort(rank, (a, b) => a.key != b.key ? a.key.CompareTo(b.key) : a.c.CompareTo(b.c));
        int ned = (int)Math.Round(frac * e.NC), nze = ned / 2;
        var pila = new List<(int cell, int esp)>(); var sub = new List<(int cell, int val)>(); var can = new List<int>();
        for (int r = 0; r < ned + nze && r < e.NC; r++)
        {
            int c = rank[r].c, cx = c % e.CW * Estado.Trozo, cy = c / e.CW * Estado.Trozo;
            bool editado = r < ned;
            for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++)
                {
                    int k = (cy + y) * e.W + cx + x;
                    if (editado) e.ZonaU[k] = (ushort)(1 + c % 7); else e.ZonaE[k] = (ushort)(1 + c % 5);
                }
            if (!editado) continue;
            e.Editado[c] = true;
            int x0 = (int)(B("x0", (ulong)c) % 9), level = e.Altura[(cy + 8) * e.W + cx + 8];
            for (int y = 0; y < 16; y++) for (int x = x0; x < x0 + 8; x++)
                {
                    int k = (cy + y) * e.W + cx + x; int old = e.Altura[k];
                    e.Altura[k] = level; e.Ocup[k] |= 1;
                    if (level > old) pila.Add((k, level - old));
                }
            if (B("edificio", (ulong)c) % 10 == 0)
                for (int y = 0; y < 2; y++) for (int x = 0; x < 15; x++) { int k = (cy + y) * e.W + cx + x; sub.Add((k, 30000)); e.Ocup[k] |= 2; }
            if (B("acequia", (ulong)c) % 5 == 0)
                for (int x = 0; x < 16; x++) can.Add(2 * ((cy + 8) * e.W + cx + x));
        }
        pila.Sort((a, b) => a.cell.CompareTo(b.cell)); sub.Sort((a, b) => a.cell.CompareTo(b.cell)); can.Sort();
        foreach (var (cell, esp) in pila) { e.PilaCelda.Add(cell); e.PilaPos.Add(0); e.PilaSust.Add(5); e.PilaEsp.Add(esp); e.PilaSuelo.Add(1); }
        foreach (var (cell, val) in sub) { e.SubCelda.Add(cell); e.SubValor.Add(val); }
        foreach (int f in can) { e.CanCara.Add(f); e.CanAncho.Add(50); e.CanLecho.Add(-3000); }
    }

    static void Agua(Estado e, Valle v)
    {
        e.V = new int[e.N]; e.Qx = new float[e.N]; e.Qy = new float[e.N];
        Parallel.For(0, e.W, y =>
        {
            for (int x = 0; x < e.W; x++)
            {
                int k = y * e.W + x; byte f = v.Form[k];
                ulong r = B("agua", (ulong)k);
                if (f >= (byte)F.Cauce && f <= (byte)F.Meandro) e.V[k] = 20000 + (int)(r % 20000);
                else if (r % 50 == 0) e.V[k] = (int)((r >> 8) % 400);   // thin sheet after rain on 2 % of cells
                if (e.V[k] > 0) { e.Qx[k] = ((int)((r >> 20) % 2001) - 1000) * 0.37f; e.Qy[k] = ((int)((r >> 32) % 2001) - 1000) * 0.21f; }
            }
        });
        e.Resumen = new int[Estado.R * e.NC * 2];
        PasoSintetico.Resumir(e, 0); for (int s = 1; s < Estado.R; s++) Array.Copy(e.Resumen, 0, e.Resumen, s * e.NC * 2, e.NC * 2);
        e.LaminaPedidaPaso = 7;
        for (int i = 0; i < e.EntradasAgua.Length; i++) e.EntradasAgua[i] = (long)(B("entradas", (ulong)i) % 100000);
    }

    static readonly double[] RetL = { 0, 5, 40, 60, 180, 200 }; // by Sub (roca, grava, arena, limo, arcilla): L per cell at field capacity

    static void Humedad(Estado e, Valle v)
    {
        e.Wf = new uint[e.N]; e.RestoF = new ushort[e.N]; e.Mo = new ushort[e.N]; e.Ph = new ushort[e.N];
        Parallel.For(0, e.W, y =>
        {
            for (int x = 0; x < e.W; x++)
            {
                int k = y * e.W + x; ulong r = B("humedad", (ulong)k); int capa = Math.Min((int)v.Capa[k], 5);
                double frac = 0.4 + 0.5 * ((r % 1000) / 1000.0) + (e.V[k] > 0 ? 0.3 : 0);
                e.Wf[k] = (uint)(RetL[capa] * 10 * 65536 * frac);
                e.RestoF[k] = (ushort)(r >> 16);
                e.Mo[k] = (ushort)(200 + capa * 50 + (int)((r >> 40) % 64));
                e.Ph[k] = (ushort)(650 + (int)((r >> 48) % 40));
            }
        });
        for (int i = 0; i < e.VTramo.Length; i++) { e.VTramo[i] = (long)(B("tramo", (ulong)i) % 50_000_000); e.RestoTramo[i] = (ushort)B("tramo-resto", (ulong)i); }
    }

    // 80 % from the generation (cell order, consecutive ids) and 20 % born later (random cells, ids with gaps from deaths).
    static void Plantas(Estado e, long n)
    {
        int cnt = (int)n; e.PlId = new long[cnt]; e.PlCelda = new int[cnt]; e.PlEsp = new ushort[cnt]; e.PlEdad = new int[cnt]; e.PlBio = new long[cnt]; e.PlFruta = new ushort[cnt];
        int gen = cnt * 4 / 5; long id = 1;
        for (int i = 0; i < cnt; i++)
        {
            ulong r = B("planta", (ulong)i);
            if (i < gen) { e.PlCelda[i] = (int)((long)i * e.N / gen); id++; }
            else { e.PlCelda[i] = (int)(r % (ulong)e.N); id += 1 + (long)((r >> 40) % 3); }
            e.PlId[i] = id; e.PlEsp[i] = (ushort)((r >> 8) % 4); e.PlEdad[i] = (int)((r >> 12) % 3650);
            e.PlBio[i] = (long)((r >> 24) % 10_000_000); e.PlFruta[i] = (ushort)((r >> 50) % 1000);
        }
        e.PlSiguiente = id + 1;
    }

    static void Colonos(Estado e, int n, int nf)
    {
        e.CoId = new long[n]; e.CoNombre = new string[n]; e.CoX = new long[n]; e.CoY = new long[n]; e.CoTX = new long[n]; e.CoTY = new long[n]; e.CoCredito = new long[n];
        e.CoNec = new long[n * Estado.NN]; e.CoNecResto = new long[n * Estado.NN]; e.CoAct = new byte[n]; e.CoObjetivo = new int[n]; e.CoSeq = new int[n];
        e.CoCarga = new long[n]; e.CoTrabajado = new long[n]; e.CoAtr = new double[n * Estado.NA]; e.CoHab = new long[n * Estado.NH]; e.CoEdad = new int[n];
        long lado = (long)(e.Cab.TamanoMapaM * 1000);
        for (int i = 0; i < n; i++)
        {
            ulong r = B("colono", (ulong)i);
            e.CoId[i] = nf + 1 + i; e.CoNombre[i] = $"Colono {nf + 1 + i}";
            e.CoX[i] = (long)(r % (ulong)lado); e.CoY[i] = (long)((r >> 13) % (ulong)lado); e.CoTX[i] = e.CoX[i] + 5000; e.CoTY[i] = e.CoY[i]; e.CoCredito[i] = (long)((r >> 3) % 60000);
            for (int j = 0; j < Estado.NN; j++) { e.CoNec[i * Estado.NN + j] = (long)(B("nec", (ulong)i, (ulong)j) % 1_000_000); e.CoNecResto[i * Estado.NN + j] = (long)(B("nec-r", (ulong)i, (ulong)j) % 240); }
            e.CoAct[i] = (byte)(r % 5); e.CoObjetivo[i] = (int)(r % (ulong)e.N); e.CoSeq[i] = (int)(r % 1000); e.CoCarga[i] = (long)(r % 30000); e.CoTrabajado[i] = (long)(r % 3_600_000);
            for (int j = 0; j < Estado.NA; j++) e.CoAtr[i * Estado.NA + j] = 1 + (B("atr", (ulong)i, (ulong)j) % 10000) / 1000.0;
            for (int j = 0; j < Estado.NH; j++) e.CoHab[i * Estado.NH + j] = (long)(B("hab", (ulong)i, (ulong)j) % 3_600_000_000);
            e.CoEdad[i] = (int)(r % 25000);
        }
        e.FaId = new long[nf]; e.FaNombre = new string[nf]; e.FaAtr = new double[nf * Estado.NA]; e.FaHab = new long[nf * Estado.NH]; e.FaEdad = new int[nf]; e.FaMuerte = new int[nf];
        for (int i = 0; i < nf; i++)
        {
            e.FaId[i] = i + 1; e.FaNombre[i] = $"Colono {i + 1}"; e.FaEdad[i] = (int)(B("fa", (ulong)i) % 30000); e.FaMuerte[i] = (int)(B("fa-m", (ulong)i) % 20000);
            for (int j = 0; j < Estado.NA; j++) e.FaAtr[i * Estado.NA + j] = 1 + (B("fa-atr", (ulong)i, (ulong)j) % 10000) / 1000.0;
            for (int j = 0; j < Estado.NH; j++) e.FaHab[i * Estado.NH + j] = (long)(B("fa-hab", (ulong)i, (ulong)j) % 3_600_000_000);
        }
        e.CoSiguiente = nf + n + 1;
    }

    static void Otras(Estado e)
    {
        int np = 5000, ne = 500, npu = 2000, nl = 2000;
        e.MoId = new long[np]; e.MoCelda = new int[np]; e.MoRec = new ushort[np]; e.MoCant = new long[np];
        for (int i = 0; i < np; i++) { ulong r = B("monton", (ulong)i); e.MoId[i] = 1 + 2L * i; e.MoCelda[i] = (int)(r % (ulong)e.N); e.MoRec[i] = (ushort)(r % 8); e.MoCant[i] = (long)((r >> 8) % 5_000_000); }
        e.SigMonton = 2L * np + 1;
        e.EdId = new long[ne]; e.EdTipo = new ushort[ne]; e.EdCelda = new int[ne]; e.EdRot = new byte[ne]; e.EdEstado = new byte[ne]; e.EdProgreso = new long[ne];
        for (int i = 0; i < ne; i++) { ulong r = B("edif", (ulong)i); e.EdId[i] = i + 1; e.EdTipo[i] = (ushort)(r % 30); e.EdCelda[i] = (int)(r % (ulong)e.N); e.EdRot[i] = (byte)(r % 4); e.EdEstado[i] = (byte)(r % 3); e.EdProgreso[i] = (long)(r % 1_000_000); }
        e.SigEdificio = ne + 1;
        e.PuId = new long[npu]; e.PuEdificio = new long[npu]; e.PuColono = new long[npu]; e.PuHoras = new long[npu];
        for (int i = 0; i < npu; i++) { ulong r = B("puesto", (ulong)i); e.PuId[i] = i + 1; e.PuEdificio[i] = 1 + (long)(r % (ulong)ne); e.PuColono[i] = (long)(r % 1000) == 0 ? 0 : 5001 + (long)(r % 1000); e.PuHoras[i] = (long)(r % 28_800_000); }
        e.SigPuesto = npu + 1;
        e.LoId = new long[nl]; e.LoProceso = new ushort[nl]; e.LoCant = new long[nl]; e.LoResto = new long[nl]; e.LoInicio = new long[nl]; e.LoSumaQA = new Int128[nl];
        for (int i = 0; i < nl; i++) { ulong r = B("lote", (ulong)i); e.LoId[i] = i + 1; e.LoProceso[i] = (ushort)(r % 20); e.LoCant[i] = (long)(r % 10_000_000); e.LoResto[i] = (long)(r % 240); e.LoInicio[i] = (long)(r % 500_000); e.LoSumaQA[i] = (Int128)(r % 1_000_000_000) * 1_000_003; }
        e.SigLote = nl + 1;
        for (int i = 0; i < 200; i++) { ulong r = B("cola", (ulong)i); e.Cola.Add(new Cmd { Tipo = (ushort)(r % 12), Emisor = (int)(r % 16), Seq = i, Celda = (int)(r % (ulong)e.N), Valor = (long)(r % 100000) }); }
        e.Cola.Sort(PasoSintetico.Orden);
        for (int i = 0; i < 16; i++) e.SecEmisor[i] = 1000 + i;
        for (int i = 0; i < 20000; i++) { ulong r = B("orden", (ulong)i); e.Registro.Add(new Orden { Paso = i * 37L, Tipo = (ushort)(r % 25), Celda = (int)(r % (ulong)e.N), Celda2 = (int)((r >> 20) % (ulong)e.N), Valor = (long)(r % 1000) }); }
        for (int i = 0; i < 16; i++) e.AcumResto[i] = (long)(B("acum", (ulong)i) % 240);
        e.Paso = 1_000_000; e.DiferidoPaso = -1;
    }
}
