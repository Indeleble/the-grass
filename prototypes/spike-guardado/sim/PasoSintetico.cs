// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-9 ¿cuánto ocupa y tarda guardar una partida de 4 y 8 km y qué parte del terreno se guarda como diferencias? / Fecha: 2026-12-01
// Minimal deterministic step over the whole synthetic state: commands of k applied in k+1, integer water with exact volume,
// plants, colonists with rational accumulators, moisture with remainders, R ring of water summaries. Not the game: it only
// exercises the continuity of the hash and the interference of a background save.
using Gen;

namespace Base;

public static class PasoSintetico
{
    static readonly KeyedRandom Kr = new("sp9-paso");
    static readonly ulong PEmit = KeyedRandom.Purpose("emitir"), PBio = KeyedRandom.Purpose("bio");
    public static int Comparar(Cmd a, Cmd b) => a.Emisor != b.Emisor ? a.Emisor.CompareTo(b.Emisor) : a.Seq.CompareTo(b.Seq);
    public static readonly Comparison<Cmd> Orden = Comparar;

    [ThreadStatic] static int[]? _fx, _fy;

    public static void Paso(Estado e, int hilos)
    {
        var po = new ParallelOptions { MaxDegreeOfParallelism = hilos };
        long k = e.Paso;
        // phase 1: commands emitted in k-1
        foreach (var m in e.Cola)
        {
            switch (m.Tipo % 3)
            {
                case 0: e.Altura[m.Celda] += (int)(m.Valor % 200) - 100; e.Editado[e.TrozoDe(m.Celda)] = true; break;
                case 1: e.MoCant[m.Celda % e.MoCant.Length] += m.Valor; break;
                default: e.PlFruta[m.Celda % e.PlFruta.Length] = (ushort)(m.Valor % 1000); break;
            }
        }
        e.Cola.Clear();
        // phase 2: colonists and emission (in emitter order, numbered by the simulation)
        for (int i = 0; i < e.CoId.Length; i++)
        {
            e.CoX[i] += (e.CoTX[i] - e.CoX[i]) / 8; e.CoY[i] += (e.CoTY[i] - e.CoY[i]) / 8;
            e.CoCredito[i] = (e.CoCredito[i] + 7919) % 60000;
            for (int j = 0; j < Estado.NN; j++)
            {
                int q = i * Estado.NN + j; long acc = e.CoNecResto[q] + 1461; e.CoNec[q] -= acc / 240; e.CoNecResto[q] = acc % 240;
            }
        }
        for (int i = 0; i < 6; i++)
        {
            ulong r = Kr.Bits(PEmit, (ulong)k, (ulong)i); int em = (int)((k + i) % 16);
            e.Cola.Add(new Cmd { Tipo = (ushort)(r % 12), Emisor = em, Seq = ++e.SecEmisor[em], Celda = (int)((r >> 16) % (ulong)e.N), Valor = (long)((r >> 40) % 100000) });
        }
        e.Cola.Sort(Orden);
        // plants: one sixteenth per step
        int slice = (int)(k % 16);
        Parallel.For(0, 64, po, part =>
        {
            int n = e.PlId.Length, a = (int)((long)n * part / 64), b = (int)((long)n * (part + 1) / 64);
            for (int i = a; i < b; i++) if ((i & 15) == slice) { e.PlBio[i] += (long)(Kr.Bits(PBio, (ulong)e.PlId[i], (ulong)k) % 100); e.PlEdad[i]++; }
        });
        // phase 3: water (integer, exact volume): face fluxes, then gather
        Agua(e, po);
        if (k % 8 == 0) Humedad(e, po);
        Resumir(e, (int)(k % Estado.R));
        if (k % 8 == 0) e.LaminaPedidaPaso = k;
        for (int i = 0; i < e.AcumResto.Length; i++) e.AcumResto[i] = (e.AcumResto[i] + 1461) % 240;
        e.Paso = k + 1;
    }

    static void Agua(Estado e, ParallelOptions po)
    {
        int W = e.W, N = e.N;
        if (_fx == null || _fx.Length != N) { _fx = new int[N]; _fy = new int[N]; }
        int[] fx = _fx, fy = _fy!; var h = e.Altura; var v = e.V;
        Parallel.For(0, W, po, y =>
        {
            for (int x = 0; x < W; x++)
            {
                int k = y * W + x; long s = h[k] + (long)v[k] / 4;
                fx[k] = x < W - 1 ? Flujo(s, h[k + 1] + (long)v[k + 1] / 4, v[k], v[k + 1]) : 0;
                fy[k] = y < W - 1 ? Flujo(s, h[k + W] + (long)v[k + W] / 4, v[k], v[k + W]) : 0;
            }
        });
        Parallel.For(0, W, po, y =>
        {
            for (int x = 0; x < W; x++)
            {
                int k = y * W + x; int d = -fx[k] - fy[k];
                if (x > 0) d += fx[k - 1]; if (y > 0) d += fy[k - W];
                v[k] += d; e.Qx[k] = fx[k]; e.Qy[k] = fy[k];
            }
        });
    }

    // Each cell gives at most a quarter of its water per face, so V never goes negative.
    static int Flujo(long si, long sj, int vi, int vj)
    {
        long d = (si - sj) / 2;
        return d > 0 ? (int)Math.Min(d, vi / 4) : -(int)Math.Min(-d, vj / 4);
    }

    static void Humedad(Estado e, ParallelOptions po)
    {
        int W = e.W;
        Parallel.For(0, W, po, y =>
        {
            for (int k = y * W, end = k + W; k < end; k++)
            {
                uint w = e.Wf[k]; uint rest = (uint)e.RestoF[k] + (w & 0x3FF);
                long nw = (long)w - (w >> 10) + (rest >> 16) + (e.V[k] > 0 ? 655360 : 0);
                e.Wf[k] = (uint)Math.Min(nw, 2_000_000_000); e.RestoF[k] = (ushort)rest;
            }
        });
    }

    public static void Resumir(Estado e, int slot)
    {
        int baseI = slot * e.NC * 2;
        Parallel.For(0, e.CW, cy =>
        {
            for (int cx = 0; cx < e.CW; cx++)
            {
                int mx = 0, act = 0;
                for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) { int vv = e.V[(cy * 16 + y) * e.W + cx * 16 + x]; if (vv > mx) mx = vv; if (vv > 0) act++; }
                int c = cy * e.CW + cx; e.Resumen[baseI + 2 * c] = mx; e.Resumen[baseI + 2 * c + 1] = act;
            }
        });
    }
}
