// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-2 y SP-3 (bucle, coste por paso, almacenamiento de entidades) / Fecha: 2026-11-30
using System.Diagnostics;
using System.Globalization;
using Arch.Core;
using Friflo.Engine.ECS;

namespace Base;

/// <summary>M6: create, iterate, destroy 50 % by key, recreate, iterate (fragmented), random access by handle; bytes per plant.</summary>
public static class Micro
{
    private static string F(double v, string fmt = "0.0") => v.ToString(fmt, CultureInfo.InvariantCulture);
    private static double Ns(long t0, int n) => Stopwatch.GetElapsedTime(t0).TotalMilliseconds * 1e6 / n;

    private interface IOps
    {
        void Create(int n);
        long Iterate(); // read PlantCell, write PlantGrowth
        void DestroyHalf(ulong seed);
        long RandomAccess(int[] idx);
        int Count { get; }
        void Release();
    }

    public static void Run(Args a, Registro log)
    {
        int n = a.Int("plantas", 1_000_000), reps = a.Int("reps", 3);
        ulong seed = 12345;
        foreach (string opt in a.Str("opts", "S,A,F").Split(','))
        {
            var res = new Dictionary<string, List<double>>();
            void Add(string k, double v) { if (!res.TryGetValue(k, out var l)) res[k] = l = new(); l.Add(v); }
            for (int r = 0; r < reps + 1; r++) // first round = warm-up, discarded
            {
                GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                long m0 = GC.GetTotalMemory(true);
                IOps ops = opt switch { "S" => new SOps(), "A" => new AOps(), _ => new FOps() };
                long t = Stopwatch.GetTimestamp(); ops.Create(n); double create = Ns(t, n);
                long m1 = GC.GetTotalMemory(true);
                t = Stopwatch.GetTimestamp(); long chk = ops.Iterate(); double it1 = Ns(t, n);
                t = Stopwatch.GetTimestamp(); ops.DestroyHalf(seed); double destroy = Ns(t, n - ops.Count);
                int destroyed = n - ops.Count;
                t = Stopwatch.GetTimestamp(); ops.Create(destroyed); double recreate = Ns(t, destroyed);
                t = Stopwatch.GetTimestamp(); chk += ops.Iterate(); double it2 = Ns(t, ops.Count);
                var idx = new int[1_000_000];
                for (int i = 0; i < idx.Length; i++) idx[i] = (int)(XxHash.Key(seed, 77, (ulong)i, 0, 0) % (ulong)ops.Count);
                t = Stopwatch.GetTimestamp(); chk += ops.RandomAccess(idx); double rnd = Ns(t, idx.Length);
                if (r > 0)
                {
                    Add("crear_ns", create); Add("recorrer_ns", it1); Add("destruir_ns", destroy); Add("recrear_ns", recreate);
                    Add("recorrer_tras_bajas_ns", it2); Add("acceso_aleatorio_ns", rnd); Add("bytes_por_planta", (m1 - m0) / (double)n);
                }
                ops.Release();
                if (chk == 42) log.Line("");
            }
            log.Line($"opt={opt} plantas={n} " + string.Join(' ', res.Select(kv => $"{kv.Key}={F(Banco.Mediana(kv.Value))}(max {F(kv.Value.Max())})")));
        }
    }

    private static bool Dies(ulong seed, long id) => (XxHash.Key(seed, 55, (ulong)id, 0, 0) & 1) == 0;

    private sealed class SOps : IOps
    {
        private long[] _id = new long[16]; private PlantCell[] _c = new PlantCell[16]; private PlantGrowth[] _g = new PlantGrowth[16];
        private int _n; private long _next = 1;
        public int Count => _n;
        public void Create(int n)
        {
            for (int i = 0; i < n; i++)
            {
                if (_n == _id.Length) { int s = _n * 2; Array.Resize(ref _id, s); Array.Resize(ref _c, s); Array.Resize(ref _g, s); }
                _id[_n] = _next; _c[_n] = new PlantCell { Cell = (int)_next, Species = 1 }; _g[_n] = default; _n++; _next++;
            }
        }
        public long Iterate() { long s = 0; for (int i = 0; i < _n; i++) { _g[i].Bio += _c[i].Species; s += _g[i].Bio; } return s; }
        public void DestroyHalf(ulong seed)
        {
            for (int i = 0; i < _n; i++) if (Dies(seed, _id[i])) _id[i] = 0;
            int w = 0;
            for (int i = 0; i < _n; i++) if (_id[i] != 0) { _id[w] = _id[i]; _c[w] = _c[i]; _g[w] = _g[i]; w++; }
            _n = w;
        }
        public long RandomAccess(int[] idx) { long s = 0; foreach (int i in idx) s += _g[i].Bio; return s; }
        public void Release() { }
    }

    private sealed class AOps : IOps
    {
        private readonly World _w = World.Create();
        private readonly QueryDescription _q = new QueryDescription().WithAll<PlantId, PlantCell, PlantGrowth>();
        private readonly List<Arch.Core.Entity> _handles = new();
        private long _next = 1;
        public int Count => _w.CountEntities(in _q);
        public void Create(int n) { for (int i = 0; i < n; i++) { _w.Create(new PlantId { V = _next }, new PlantCell { Cell = (int)_next, Species = 1 }, new PlantGrowth()); _next++; } }
        public long Iterate() { long s = 0; _w.Query(in _q, (ref PlantCell c, ref PlantGrowth g) => { g.Bio += c.Species; s += g.Bio; }); return s; }
        public void DestroyHalf(ulong seed)
        {
            var dead = new List<Arch.Core.Entity>();
            _w.Query(in _q, (Arch.Core.Entity e, ref PlantId id) => { if (Dies(seed, id.V)) dead.Add(e); });
            foreach (var e in dead) _w.Destroy(e);
        }
        public long RandomAccess(int[] idx)
        {
            if (_handles.Count == 0) _w.Query(in _q, (Arch.Core.Entity e) => _handles.Add(e));
            long s = 0; foreach (int i in idx) s += _w.Get<PlantGrowth>(_handles[i]).Bio; return s;
        }
        public void Release() => World.Destroy(_w);
    }

    private sealed class FOps : IOps
    {
        private readonly EntityStore _s = new();
        private readonly ArchetypeQuery<PlantId, PlantCell, PlantGrowth> _q;
        private readonly List<Friflo.Engine.ECS.Entity> _handles = new();
        private long _next = 1;
        public FOps() { _q = _s.Query<PlantId, PlantCell, PlantGrowth>(); }
        public int Count => _q.Count;
        public void Create(int n) { for (int i = 0; i < n; i++) { _s.CreateEntity(new PlantId { V = _next }, new PlantCell { Cell = (int)_next, Species = 1 }, new PlantGrowth()); _next++; } }
        public long Iterate()
        {
            long s = 0;
            foreach (var (_, cs, gs, _) in _q.Chunks) { var c = cs.Span; var g = gs.Span; for (int i = 0; i < c.Length; i++) { g[i].Bio += c[i].Species; s += g[i].Bio; } }
            return s;
        }
        public void DestroyHalf(ulong seed)
        {
            var dead = new List<Friflo.Engine.ECS.Entity>();
            foreach (var (ids, _, _, ents) in _q.Chunks) { var idS = ids.Span; for (int i = 0; i < idS.Length; i++) if (Dies(seed, idS[i].V)) dead.Add(ents.EntityAt(i)); }
            foreach (var e in dead) e.DeleteEntity();
        }
        public long RandomAccess(int[] idx)
        {
            if (_handles.Count == 0) foreach (var (_, _, _, ents) in _q.Chunks) for (int i = 0; i < ents.Length; i++) _handles.Add(ents.EntityAt(i));
            long s = 0; foreach (int i in idx) s += _handles[i].GetComponent<PlantGrowth>().Bio; return s;
        }
        public void Release() { }
    }
}
