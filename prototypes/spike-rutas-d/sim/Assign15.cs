// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-6b ¿cumplen D3, D6, D7, D8, D11 y D12 de ADR-0014 los criterios 3 a 6 y el reparto 2+1+1? / Fecha: 2026-12-06
// Synthetic load of ADR-0015 inside the day: flooded buildings (D7), key indexes refreshed by marks (D2), work coverage by classes
// with a heap (D5) at shift changes, and the recount of exploitation zones over their chunks (D1, D5) at band boundaries.
// Sizes from ADR-0015 criterion 8 (1,000 colonists, 3,000 posts, 300 storages, 10^5 plants). It is a stand-in to measure the order of
// magnitude of the cost, not the real systems.
namespace Rutas;

public sealed class Assign15
{
    readonly Nav g; readonly RP p;
    readonly int[][] ring;                       // per building: cells around its footprint
    long[] storageKeys; readonly int[] storagePrio; // (resource, priority desc, storage id) sorted
    readonly double[,] suit;                     // suitability cache (colonist, class)
    readonly int[] classLevel, classVacancies;
    readonly int[][] zoneChunks; readonly List<int>[] chunkPlants; readonly byte[] plantOk;
    readonly int chunkW;
    public long Flooded, Assigned, Counted;

    public Assign15(Nav nav, Colony col, ulong seed)
    {
        g = nav; p = nav.Rp; var rng = new Xs(seed);
        ring = col.Rects.Select(r =>
        {
            var l = new List<int>();
            for (int i = r.x - 1; i <= r.x + r.s; i++) { l.Add((r.y - 1) * g.W + i); l.Add((r.y + r.s) * g.W + i); }
            for (int j = r.y; j < r.y + r.s; j++) { l.Add(j * g.W + r.x - 1); l.Add(j * g.W + r.x + r.s); }
            return l.ToArray();
        }).ToArray();
        storagePrio = new int[p.almacenamientos]; for (int s = 0; s < storagePrio.Length; s++) storagePrio[s] = rng.Int(5);
        storageKeys = new long[p.almacenamientos * p.recursos]; int k = 0;
        for (int s = 0; s < p.almacenamientos; s++) for (int r = 0; r < p.recursos; r++) storageKeys[k++] = Key(r, storagePrio[s], s);
        Array.Sort(storageKeys);
        suit = new double[p.colonos, p.clases_puesto];
        for (int c = 0; c < p.colonos; c++) for (int j = 0; j < p.clases_puesto; j++) suit[c, j] = rng.Dbl();
        classLevel = new int[p.clases_puesto]; classVacancies = new int[p.clases_puesto];
        for (int j = 0; j < p.clases_puesto; j++) { classLevel[j] = j % p.niveles_prioridad; classVacancies[j] = p.puestos_total / p.clases_puesto; }
        // plants on chunks around the colony, zones as rectangles of chunks
        chunkW = (g.W + 15) >> 4; chunkPlants = new List<int>[chunkW * chunkW]; plantOk = new byte[p.plantas];
        for (int i = 0; i < p.plantas; i++)
        {
            int x = Math.Clamp(col.Cx + rng.Int(1500) - 750, 0, g.W - 1), y = Math.Clamp(col.Cy + rng.Int(1500) - 750, 0, g.W - 1);
            int ch = (y >> 4) * chunkW + (x >> 4); (chunkPlants[ch] ??= new List<int>()).Add(i); plantOk[i] = (byte)rng.Int(2);
        }
        zoneChunks = new int[p.zonas_explotacion][];
        for (int z = 0; z < zoneChunks.Length; z++)
        {
            int cx = (col.Cx >> 4) + rng.Int(40) - 20, cy = (col.Cy >> 4) + rng.Int(40) - 20, w = 5 + rng.Int(10), h = 5 + rng.Int(10);
            var l = new List<int>(); for (int j = cy; j < cy + h; j++) for (int i = cx; i < cx + w; i++) if ((uint)i < (uint)chunkW && (uint)j < (uint)chunkW) l.Add(j * chunkW + i);
            zoneChunks[z] = l.ToArray();
        }
    }

    static long Key(int resource, int prio, int storage) => ((long)resource << 40) | ((long)(255 - prio) << 32) | (uint)storage;

    /// <summary>Every step: flooded buildings (reads the water band of the ring cells, in building order).</summary>
    public void FloodedBuildings()
    {
        long n = 0; foreach (var r in ring) { foreach (int c in r) if ((uint)c < (uint)g.N && g.Band[c] != 0) { n++; break; } }
        Flooded += n;
    }

    /// <summary>Refresh of a key index with `marks` dirty storages: each one changes priority and is re-placed (binary search + shift).</summary>
    public void RefreshIndexes(int marks, ref Xs rng)
    {
        for (int m = 0; m < marks; m++)
        {
            int s = rng.Int(storagePrio.Length); int np = rng.Int(5); if (np == storagePrio[s]) np = (np + 1) % 5;
            for (int r = 0; r < p.recursos; r++)
            {
                long old = Key(r, storagePrio[s], s), nk = Key(r, np, s);
                int i = Array.BinarySearch(storageKeys, old); int j = ~Array.BinarySearch(storageKeys, nk);
                if (j > i) { Array.Copy(storageKeys, i + 1, storageKeys, i, j - 1 - i); storageKeys[j - 1] = nk; }
                else { Array.Copy(storageKeys, j, storageKeys, j + 1, i - j); storageKeys[j] = nk; }
            }
            storagePrio[s] = np;
        }
    }

    /// <summary>Work coverage at a shift change (ADR-0015 D5): `free` colonists, heap of (suitability desc, colonist, head) per level.</summary>
    public void Coverage(int free)
    {
        var vac = (int[])classVacancies.Clone(); var taken = new bool[free]; var head = new int[vac.Length];
        var pq = new PriorityQueue<(int c, int j, int h), (double s, int c, int h)>();
        for (int lvl = 0; lvl < p.niveles_prioridad; lvl++)
        {
            pq.Clear();
            for (int c = 0; c < free; c++) if (!taken[c]) for (int j = 0; j < vac.Length; j++) if (classLevel[j] == lvl && vac[j] > 0) pq.Enqueue((c, j, head[j]), (-suit[c, j], c, j * 100000 + head[j]));
            while (pq.TryDequeue(out var e, out _))
            {
                if (taken[e.c] || vac[e.j] == 0) continue;
                if (e.h != head[e.j]) { pq.Enqueue((e.c, e.j, head[e.j]), (-suit[e.c, e.j], e.c, e.j * 100000 + head[e.j])); continue; }   // stale head
                taken[e.c] = true; vac[e.j]--; head[e.j]++; Assigned++;
            }
        }
    }

    /// <summary>Band boundary: recount of the content of every exploitation zone over its chunks.</summary>
    public void Recount()
    {
        long n = 0;
        foreach (var z in zoneChunks) foreach (int ch in z) { var l = chunkPlants[ch]; if (l == null) continue; foreach (int pl in l) n += plantOk[pl]; }
        Counted += n;
    }
}
