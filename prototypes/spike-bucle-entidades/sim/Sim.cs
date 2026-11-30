// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-2 y SP-3 (bucle, coste por paso, almacenamiento de entidades) / Fecha: 2026-11-30
using System.Diagnostics;

namespace Base;

public sealed class DailyTimes { public double Plants, Piles, Colonos, Soil, Climate; public double Total => Plants + Piles + Colonos + Soil + Climate; }

/// <summary>Common step driver: phase 1 (commands), phase 2 (colonos), publication; phase 3/5 daily close at the last step of the day.</summary>
public sealed class Sim
{
    public readonly P P; public readonly WorldBase W; public readonly Ctx C;
    public readonly int StepsPerDay;
    public long StepInDay; public int Day = 1;
    private List<Cmd> _pending = new();
    private readonly long[] _pubX, _pubY; private readonly byte[] _pubK;
    public DailyTimes? LastDaily;

    public static WorldBase Make(string opt) => opt switch { "S" => new SoaWorld(), "A" => new ArchWorld(), "F" => new FrifloWorld(), _ => throw new ArgumentException(opt) };

    public Sim(P p, string opt, int colonos, long pasoS, int threads, bool credit, bool naive)
    {
        P = p; W = Make(opt);
        if (86400 % pasoS != 0 || 1800 % pasoS != 0) throw new ArgumentException("paso_mundo_s must divide 86400 and 1800");
        StepsPerDay = (int)(86400 / pasoS);
        var g = new Grids(p.lado_celdas);
        g.Generate(p.seed);
        C = new Ctx { P = p, G = g, Spots = MakeCells(p, p.colonos.sitios, Purp.Spot), Services = MakeCells(p, p.colonos.puntos_servicio, Purp.Service), Dt = pasoS, Credit = credit, Naive = naive, Threads = threads };
        _pubX = new long[colonos]; _pubY = new long[colonos]; _pubK = new byte[colonos];
    }

    /// <summary>Distinct cells inside the colony radius, by key.</summary>
    private static int[] MakeCells(P p, int count, ulong purpose)
    {
        int n = p.lado_celdas; long cc = n / 2, r = p.radio_colonia_cm / p.celda_cm;
        var set = new SortedSet<int>(); var list = new List<int>();
        for (ulong i = 0; list.Count < count; i++)
        {
            ulong h = XxHash.Key(p.seed, purpose, i, 1000, 0);
            long x = cc + (long)(h % (ulong)(2 * r + 1)) - r, y = cc + (long)((h >> 24) % (ulong)(2 * r + 1)) - r;
            int cell = (int)(y * n + x);
            if (set.Add(cell)) list.Add(cell);
        }
        return list.ToArray();
    }

    public void Populate(int colonos, int plants)
    {
        var cp = P.colonos;
        for (long id = 1; id <= colonos; id++)
        {
            var a = new Act(); var m = new Move(); var n = new Needs();
            for (int j = 0; j < 4; j++) n.V[j] = cp.umbral_ppm + (long)(XxHash.Key(P.seed, Purp.Home, (ulong)id, (ulong)j, 0) % (ulong)(cp.lleno_ppm - cp.umbral_ppm));
            Logic.NextJob(id, C, ref m, ref a);
            int home = C.Spots[(int)(XxHash.Key(P.seed, Purp.Home, (ulong)id, 99, 0) % (ulong)C.Spots.Length)];
            C.CellCenter(home, out long hx, out long hy);
            var at = new Attrs(); for (int i = 0; i < 10; i++) at.V[i] = 10.0;
            W.CreateColono(id, new Pos { X = hx, Y = hy }, m, n, a, at, new Life { AgeDays = 20 * 360 });
        }
        for (int i = 0; i < P.fallecidos; i++)
        {
            var at = new Attrs(); for (int j = 0; j < 10; j++) at.V[j] = 50.0;
            W.CreateDead(colonos + 1 + i, at, new Life { AgeDays = 60 * 360 }, new Ficha { DeathDay = -i });
        }
        foreach (int cell in C.Spots) W.Add(cell, P.montones.cantidad_inicial_cm3);
        var G = C.G; int cap = P.plantas.max_por_celda;
        for (ulong i = 0; W.NextPlantId <= plants; i++)
        {
            ulong h = XxHash.Key(P.seed, Purp.PlantInit, i, 0, 0);
            int cell = (int)(h % (ulong)G.Cells);
            if (G.PlantCount[cell] >= cap) continue;
            G.PlantCount[cell]++;
            short sp = (short)(XxHash.Key(P.seed, Purp.Species, i, 0, 0) % (ulong)P.plantas.especies);
            W.CreatePlant(W.NextPlantId++, new PlantCell { Cell = cell, Species = sp }, new PlantGrowth { Bio = (long)(h >> 40) % 40000, Age = (int)((h >> 20) % 3000) });
        }
        W.PlantTarget = plants;
    }

    /// <summary>One step: phase 1 (commands of k - 1 in key order), phase 2 (colonos), publication. Returns true if it closed the day.</summary>
    public bool Step()
    {
        if (!C.Naive) _pending.Sort(CmdKeyComparer.I);
        W.ApplyCommands(_pending, C);
        _pending.Clear();
        W.StepColonos(C); // emits into C.Next (empty here)
        W.Publish(_pubX, _pubY, _pubK);
        (_pending, C.Next) = (C.Next, _pending);
        StepInDay++;
        if (StepInDay < StepsPerDay) return false;
        LastDaily = Daily();
        StepInDay = 0; Day++;
        return true;
    }

    private DailyTimes Daily()
    {
        var t = new DailyTimes();
        C.Day = Day;
        var pp = P.plantas;
        double pDeath = 1.0 / pp.vida_media_dias;
        C.DeathThresh = (ulong)(pDeath * 1.8446744073709552E19);
        int cur = Math.Max(1, W.PlantCount);
        double pSeed = Math.Min(0.999, pDeath * W.PlantTarget / cur * 1.3);
        C.SeedThresh = (ulong)(pSeed * 1.8446744073709552E19);
        long t0 = Stopwatch.GetTimestamp();
        W.DailyPlants(C); t.Plants = Ms(ref t0);
        W.DailyPiles(C); t.Piles = Ms(ref t0);
        W.DailyColonos(C); t.Colonos = Ms(ref t0);
        C.G.SoilDaily(P, Day, C.Threads); t.Soil = Ms(ref t0);
        C.G.ClimatePhoto(P, C.Threads); t.Climate = Ms(ref t0);
        return t;
    }

    private static double Ms(ref long t0) { long t1 = Stopwatch.GetTimestamp(); double ms = (t1 - t0) * 1000.0 / Stopwatch.Frequency; t0 = t1; return ms; }

    public void Export(BinaryWriter w)
    {
        w.Write(Day); w.Write(StepInDay); w.Write(W.NextPileId); w.Write(W.NextPlantId); w.Write(W.PlantTarget);
        // Canonical: pending commands in key order (emission order depends on the storage's iteration order).
        var pend = new List<Cmd>(_pending);
        if (!C.Naive) pend.Sort(CmdKeyComparer.I);
        w.Write(pend.Count);
        foreach (var c in pend) { w.Write(c.Emitter); w.Write(c.Seq); w.Write((byte)c.Kind); w.Write(c.Need); w.Write(c.Cell); }
        W.ExportEntities(w);
        C.G.Export(w);
    }

    public void Import(BinaryReader r)
    {
        Day = r.ReadInt32(); StepInDay = r.ReadInt64(); W.NextPileId = r.ReadInt64(); W.NextPlantId = r.ReadInt64(); W.PlantTarget = r.ReadInt64();
        int n = r.ReadInt32();
        _pending.Clear();
        for (int i = 0; i < n; i++) _pending.Add(new Cmd { Emitter = r.ReadInt64(), Seq = r.ReadInt32(), Kind = (CmdKind)r.ReadByte(), Need = r.ReadByte(), Cell = r.ReadInt32() });
        W.ImportEntities(r);
        C.G.Import(r);
    }

    public byte[] ExportBytes()
    {
        using var ms = new MemoryStream();
        using (var w = new BinaryWriter(ms, System.Text.Encoding.UTF8, true)) Export(w);
        return ms.ToArray();
    }

    public string HashHex() => XxHash.Hash(ExportBytes(), 0).ToString("x16");
}
