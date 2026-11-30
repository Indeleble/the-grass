// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-2 y SP-3 (bucle, coste por paso, almacenamiento de entidades) / Fecha: 2026-11-30
using System.Runtime.CompilerServices;
using Friflo.Engine.ECS;

namespace Base;

// Components (plain structs; IComponent is Friflo's marker, ignored by Arch and by the own tables).
[InlineArray(4)] public struct L4 { private long _e; }
[InlineArray(10)] public struct D10 { private double _e; }

public struct CId : IComponent { public long V; }
public struct Pos : IComponent { public long X, Y; }
public struct Move : IComponent { public long TX, TY, CreditMs; }
public struct Needs : IComponent { public L4 V; public L4 Rem; }
public struct Act : IComponent { public CmdKind Pending; public byte Kind; public byte Need; public int TargetCell; public int Seq; public long Carry; public long WorkedMs; }
public struct Attrs : IComponent { public D10 V; }
public struct Life : IComponent { public int AgeDays; }
public struct Ficha : IComponent { public int DeathDay; }
public struct PileId : IComponent { public long V; }
public struct PileCell : IComponent { public int V; }
public struct PileAmt : IComponent { public long V; }
public struct PlantId : IComponent { public long V; }
public struct PlantCell : IComponent { public int Cell; public short Species; }
public struct PlantGrowth : IComponent { public long Bio; public int Age; }

public static class Kind { public const byte ToPick = 1, ToDrop = 2, Service = 3, Work = 4; }

public struct Claim { public int Cell; public ulong Key; public short Species; }

/// <summary>Per-run context shared by every option: parameters, grids, spots, and the step/day being simulated.</summary>
public sealed class Ctx
{
    public required P P;
    public required Grids G;
    public required int[] Spots;
    public required int[] Services;
    public long Dt;          // paso_mundo_s
    public bool Credit;      // C2 option (ii)
    public bool Naive;       // control: first-come claims and emission-order commands
    public int Threads = 1;
    public int Day;
    public List<Cmd> Next = new();
    public ulong DeathThresh, SeedThresh;

    public void CellCenter(int cell, out long x, out long y)
    {
        int n = G.N; long c = P.celda_cm;
        x = (cell % n) * c + c / 2; y = (cell / n) * c + c / 2;
    }
}

/// <summary>Behaviour shared by the three storages: each one only iterates and hands out refs.</summary>
public static class Logic
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int Pick(int[] arr, ulong h) => arr[(int)(h % (ulong)arr.Length)];

    public static void SetTarget(Ctx c, ref Move m, ref Act a, byte kind, int cell)
    {
        a.Kind = kind; a.TargetCell = cell;
        c.CellCenter(cell, out m.TX, out m.TY);
    }

    public static void NextJob(long id, Ctx c, ref Move m, ref Act a)
    {
        ulong h = XxHash.Key(c.P.seed, Purp.Spot, (ulong)id, (ulong)a.Seq, 0);
        byte kind = id % c.P.colonos.acarreo_cada == 0 ? Kind.ToPick : Kind.Work;
        SetTarget(c, ref m, ref a, kind, Pick(c.Spots, h));
    }

    public static void StepColono(long id, ref Pos p, ref Move m, ref Needs n, ref Act a, Ctx c)
    {
        var cp = c.P.colonos;
        long kNum = c.P.k_num, kDen = c.P.k_den;
        for (int j = 0; j < 4; j++)
        {
            long v = cp.necesidades_ppm_por_s[j] * c.Dt * kNum + n.Rem[j];
            n.Rem[j] = v % kDen;
            n.V[j] = Math.Max(0, n.V[j] - v / kDen);
        }
        if (a.Pending != 0) return; // waiting for its command to be applied in phase 1 of k + 1

        if (a.Kind != Kind.Service && a.Carry == 0)
        {
            int jm = 0;
            for (int j = 1; j < 4; j++) if (n.V[j] < n.V[jm]) jm = j;
            if (n.V[jm] < cp.umbral_ppm)
            {
                a.Need = (byte)jm;
                SetTarget(c, ref m, ref a, Kind.Service, Pick(c.Services, XxHash.Key(c.P.seed, Purp.Service, (ulong)id, (ulong)a.Seq, 0)));
            }
        }

        long budget = c.Dt * 1000 + m.CreditMs;
        long dx = m.TX - p.X, dy = m.TY - p.Y;
        double dist = Math.Sqrt((double)dx * dx + (double)dy * dy);
        double travelMs = dist * 1000.0 / cp.velocidad_cm_s;
        if (travelMs <= budget)
        {
            p.X = m.TX; p.Y = m.TY;
            m.CreditMs = c.Credit ? budget - (long)Math.Ceiling(travelMs) : 0;
            CmdKind k = a.Kind switch { Kind.Service => CmdKind.Serve, Kind.ToPick => CmdKind.Pick, Kind.ToDrop => CmdKind.Drop, _ => CmdKind.Work };
            a.Pending = k;
            c.Next.Add(new Cmd { Emitter = id, Seq = a.Seq, Kind = k, Need = a.Need, Cell = a.TargetCell });
        }
        else
        {
            double f = budget * (double)cp.velocidad_cm_s / 1000.0 / dist;
            p.X += (long)(dx * f); p.Y += (long)(dy * f);
            m.CreditMs = 0;
        }
    }

    public static void ApplyCommand(in Cmd cmd, ref Move m, ref Needs n, ref Act a, Ctx c, WorldBase piles)
    {
        var cp = c.P.colonos;
        long id = cmd.Emitter;
        switch (cmd.Kind)
        {
            case CmdKind.Serve: n.V[cmd.Need] = cp.lleno_ppm; a.Pending = 0; NextJob(id, c, ref m, ref a); break;
            case CmdKind.Pick:
                a.Pending = 0;
                if (piles.TryTake(cmd.Cell, cp.carga_cm3, out long t))
                {
                    a.Carry = t;
                    SetTarget(c, ref m, ref a, Kind.ToDrop, Pick(c.Spots, XxHash.Key(c.P.seed, Purp.Spot, (ulong)id, (ulong)a.Seq, 1)));
                }
                else SetTarget(c, ref m, ref a, Kind.ToPick, Pick(c.Spots, XxHash.Key(c.P.seed, Purp.Spot, (ulong)id, (ulong)a.Seq, 2)));
                break;
            case CmdKind.Drop: piles.Add(cmd.Cell, a.Carry); a.Carry = 0; a.Pending = 0; NextJob(id, c, ref m, ref a); break;
            default: a.WorkedMs += cp.trabajo_ms; a.Pending = 0; NextJob(id, c, ref m, ref a); break;
        }
        a.Seq++;
    }

    public static void ColonoDaily(long id, ref Attrs at, ref Life life, Ctx c)
    {
        life.AgeDays++;
        var cp = c.P.colonos;
        for (int i = 0; i < 10; i++)
        {
            long hours = (long)(XxHash.Key(c.P.seed, Purp.Hours, (ulong)id, (ulong)c.Day, (ulong)i) % (ulong)(cp.horas_max_dia + 1));
            double v = at.V[i];
            at.V[i] = v + (100.0 - v) * (1.0 - OwnMath.Exp(-cp.k_atributo * hours));
        }
    }

    /// <summary>Daily plant update. Returns true if the plant dies today; may add a seed claim.</summary>
    public static bool PlantDaily(long id, ref PlantCell pc, ref PlantGrowth g, Ctx c, List<Claim> claims, bool atomicLitter)
    {
        var pp = c.P.plantas; var G = c.G;
        int cell = pc.Cell;
        double m = G.Moist[cell] / 65535.0;
        g.Bio += (long)(pp.crecimiento_mg_dia * (1.0 - OwnMath.Exp(-pp.c_humedad * m)));
        g.Age++;
        int litter = (int)(g.Bio * pp.hojarasca_ppm / 1_000_000);
        if (atomicLitter) Interlocked.Add(ref G.Litter[cell], litter); else G.Litter[cell] += litter;
        ulong seed = c.P.seed, day = (ulong)c.Day;
        if (XxHash.Key(seed, Purp.PlantDeath, (ulong)id, day, 0) < c.DeathThresh) return true;
        if (g.Bio >= pp.biomasa_semilla_mg && XxHash.Key(seed, Purp.PlantSeed, (ulong)id, day, 0) < c.SeedThresh)
        {
            ulong h = XxHash.Key(seed, Purp.PlantTarget, (ulong)id, day, 0);
            int r = pp.radio_dispersion_celdas, span = 2 * r + 1, n = G.N;
            int tx = cell % n + (int)(h % (ulong)span) - r, ty = cell / n + (int)((h >> 20) % (ulong)span) - r;
            if (tx >= 0 && ty >= 0 && tx < n && ty < n)
            {
                claims.Add(new Claim { Cell = ty * n + tx, Key = XxHash.Key(seed, Purp.PlantClaim, (ulong)id, day, 0), Species = pc.Species });
                g.Bio -= pp.biomasa_semilla_mg / 2;
            }
        }
        return false;
    }

    /// <summary>Keyed: lowest key wins each cell (order-independent). Naive control: first claim in iteration order wins.</summary>
    public static List<Claim> ResolveBirths(List<Claim> claims, Ctx c)
    {
        var res = new List<Claim>();
        var G = c.G; int cap = c.P.plantas.max_por_celda;
        if (!c.Naive)
        {
            claims.Sort((a, b) => a.Cell != b.Cell ? a.Cell.CompareTo(b.Cell) : a.Key.CompareTo(b.Key));
            for (int i = 0; i < claims.Count; i++)
            {
                if (i > 0 && claims[i].Cell == claims[i - 1].Cell) continue;
                if (G.PlantCount[claims[i].Cell] < cap) { G.PlantCount[claims[i].Cell]++; res.Add(claims[i]); }
            }
        }
        else
        {
            var taken = new HashSet<int>();
            foreach (var cl in claims)
                if (taken.Add(cl.Cell) && G.PlantCount[cl.Cell] < cap) { G.PlantCount[cl.Cell]++; res.Add(cl); }
        }
        return res;
    }
}

/// <summary>What every option implements; the driver (Sim) is common.</summary>
public abstract class WorldBase
{
    public readonly Dictionary<int, long> PileByCell = new(); // spatial index: same own structure in every option (ADR-0015 territory)
    public long NextPileId = 1, NextPlantId = 1;
    public long PlantTarget;
    public abstract string Name { get; }
    public abstract int ColonoCount { get; }
    public abstract int PlantCount { get; }
    public abstract int PileCount { get; }

    public abstract void CreateColono(long id, Pos p, Move m, Needs n, Act a, Attrs at, Life l);
    public abstract void CreateDead(long id, Attrs at, Life l, Ficha f);
    public abstract void CreatePile(long id, int cell, long amount);
    public abstract void CreatePlant(long id, PlantCell pc, PlantGrowth g);
    protected abstract ref long PileAmount(long id);
    protected abstract void DestroyPile(long id);

    public abstract void StepColonos(Ctx c);
    public abstract void ApplyCommands(List<Cmd> cmds, Ctx c);
    public abstract void Publish(long[] xs, long[] ys, byte[] kinds);
    public abstract void DailyPlants(Ctx c);
    public abstract void DailyPiles(Ctx c);
    public abstract void DailyColonos(Ctx c);
    public abstract void ExportEntities(BinaryWriter w);
    public abstract List<long> PlantIdsInIterationOrder();

    /// <summary>Descents in iteration order: 0 means the storage iterates plants in id order.</summary>
    public int PlantOrderBreaks() { var l = PlantIdsInIterationOrder(); int b = 0; for (int i = 1; i < l.Count; i++) if (l[i] < l[i - 1]) b++; return b; }
    public abstract void ImportEntities(BinaryReader r);

    public bool TryTake(int cell, long max, out long taken)
    {
        if (!PileByCell.TryGetValue(cell, out long id)) { taken = 0; return false; }
        ref long amt = ref PileAmount(id);
        taken = Math.Min(max, amt);
        amt -= taken;
        if (amt == 0) { DestroyPile(id); PileByCell.Remove(cell); }
        return true;
    }

    public void Add(int cell, long amount)
    {
        if (PileByCell.TryGetValue(cell, out long id)) { PileAmount(id) += amount; return; }
        id = NextPileId++;
        CreatePile(id, cell, amount);
        PileByCell[cell] = id;
    }

    /// <summary>Daily pile decay (× k); piles under the minimum are removed after the pass.</summary>
    protected static bool DecayPile(ref long amt, Ctx c)
    {
        var mp = c.P.montones;
        amt -= amt * mp.deterioro_ppm_dia * c.P.k_num / (1_000_000L * c.P.k_den);
        return amt < mp.minimo_cm3;
    }

    protected void RemovePileFromIndex(int cell) => PileByCell.Remove(cell);

    protected static void WriteColono(BinaryWriter w, long id, in Pos p, in Move m, in Needs n, in Act a, in Attrs at, in Life l)
    {
        w.Write(id); w.Write(p.X); w.Write(p.Y); w.Write(m.TX); w.Write(m.TY); w.Write(m.CreditMs);
        for (int j = 0; j < 4; j++) { w.Write(n.V[j]); w.Write(n.Rem[j]); }
        w.Write((byte)a.Pending); w.Write(a.Kind); w.Write(a.Need); w.Write(a.TargetCell); w.Write(a.Seq); w.Write(a.Carry); w.Write(a.WorkedMs);
        for (int i = 0; i < 10; i++) w.Write(at.V[i]);
        w.Write(l.AgeDays);
    }

    protected static void ReadColono(BinaryReader r, out long id, out Pos p, out Move m, out Needs n, out Act a, out Attrs at, out Life l)
    {
        id = r.ReadInt64(); p = new Pos { X = r.ReadInt64(), Y = r.ReadInt64() };
        m = new Move { TX = r.ReadInt64(), TY = r.ReadInt64(), CreditMs = r.ReadInt64() };
        n = default; for (int j = 0; j < 4; j++) { n.V[j] = r.ReadInt64(); n.Rem[j] = r.ReadInt64(); }
        a = new Act { Pending = (CmdKind)r.ReadByte(), Kind = r.ReadByte(), Need = r.ReadByte(), TargetCell = r.ReadInt32(), Seq = r.ReadInt32(), Carry = r.ReadInt64(), WorkedMs = r.ReadInt64() };
        at = default; for (int i = 0; i < 10; i++) at.V[i] = r.ReadDouble();
        l = new Life { AgeDays = r.ReadInt32() };
    }

    protected static void WriteDead(BinaryWriter w, long id, in Attrs at, in Life l, in Ficha f)
    {
        w.Write(id); for (int i = 0; i < 10; i++) w.Write(at.V[i]); w.Write(l.AgeDays); w.Write(f.DeathDay);
    }

    protected static void ReadDead(BinaryReader r, out long id, out Attrs at, out Life l, out Ficha f)
    {
        id = r.ReadInt64(); at = default; for (int i = 0; i < 10; i++) at.V[i] = r.ReadDouble();
        l = new Life { AgeDays = r.ReadInt32() }; f = new Ficha { DeathDay = r.ReadInt32() };
    }

    protected static void WritePlant(BinaryWriter w, long id, in PlantCell pc, in PlantGrowth g)
    { w.Write(id); w.Write(pc.Cell); w.Write(pc.Species); w.Write(g.Bio); w.Write(g.Age); }

    protected static void ReadPlant(BinaryReader r, out long id, out PlantCell pc, out PlantGrowth g)
    { id = r.ReadInt64(); pc = new PlantCell { Cell = r.ReadInt32(), Species = r.ReadInt16() }; g = new PlantGrowth { Bio = r.ReadInt64(), Age = r.ReadInt32() }; }

    /// <summary>Sorts parallel arrays by id (used by the ECS options to export in canonical order).</summary>
    protected static int[] OrderById(long[] ids, int count)
    {
        var idx = new int[count];
        for (int i = 0; i < count; i++) idx[i] = i;
        var keys = ids.AsSpan(0, count).ToArray();
        Array.Sort(keys, idx);
        return idx;
    }
}
