// SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-6d ¿cabe en el presupuesto de rutas el ocio elegido cerca de donde está el colono (R25), sin campos de casa? / Fecha: 2026-12-07 (copiado de SP-6c y SP-6b)
// One synthetic day with the rules of ADR-0014 (D3 lists, D5 connectivity, D7 cache emptied on any change, D8 queue with count and
// nominal-work caps and three-phase batches in fixed blocks, D9 replans, D10 routes as state, D11 fields from window copies usable at a
// fixed step, cost requests by command) plus the ADR-0015/0028 load. State (hash and save) is in St; everything else is derived.
using System.Collections.Concurrent;
using System.Diagnostics;
using Gen;

namespace Rutas;

public struct QE { public int Enq; public byte Ord; public int Id, Label, Src, Dst; public byte Motive; public bool Dead; public int Bound; }   // SP-6d: Bound = disc radius in cells (0 = none)
public struct Resp { public byte Ord; public int Id, Label, Cost, GridStep; }

public sealed class Demand
{
    public int Id, Birth, Pile, Round = -1; public int[] Asked = []; public int[] Cost = []; public bool Done;
    public Demand Clone() => new() { Id = Id, Birth = Birth, Pile = Pile, Round = Round, Asked = (int[])Asked.Clone(), Cost = (int[])Cost.Clone(), Done = Done };
}

/// <summary>Simulation state of the prototype: what enters the hash and the save (ADR-0014 D8, D10, D11; ADR-0028 D6).</summary>
public sealed class St
{
    public List<QE> Queue = new(); public int Head;
    public int[] PendingIdx = [];                     // queue index of the live route request of each colonist, -1
    public int[][] Route = []; public int[] RouteEnd = [], RouteSrc = [], RouteDst = [];
    public bool[] Unreach = []; public int[] UnSrc = [], UnDst = [];
    public int RouteGridStep = -1, DailyChangeStep;
    public int[] FieldP = []; public bool[] FieldUsable = [];
    public List<QE> NextCommands = new();             // cost requests emitted in this step, applied in phase 1 of the next
    public List<Resp> Responses = new();              // written by settler_transport.step in this step
    public int[] ChooseSince = [], ChooseAsk0 = [], ChooseAsk1 = [], ChooseCost0 = [], ChooseCost1 = [];   // needs: choosing among 2 canteens
    public List<Demand> Demands = new(); public int NextDemand; public int[] PorterBusyUntil = [], PorterPos = [], ChooseSrc = [];
    // SP-6d leisure (colonos/ocio rules 8-10 with R25): where the colonist is, next decision step (-1 none, -2 waiting for its route), legs, tries, last rejected
    public int[] LeisPos = [], LeisNext = [], LeisLegs = [], LeisTries = [], LeisFail = [];
    public ulong Hash = 1469598103934665603UL;

    public St Clone()
    {
        var s = (St)MemberwiseClone();
        s.Queue = new List<QE>(Queue); s.PendingIdx = (int[])PendingIdx.Clone();
        s.Route = Route.Select(r => r).ToArray(); s.RouteEnd = (int[])RouteEnd.Clone(); s.RouteSrc = (int[])RouteSrc.Clone(); s.RouteDst = (int[])RouteDst.Clone();
        s.Unreach = (bool[])Unreach.Clone(); s.UnSrc = (int[])UnSrc.Clone(); s.UnDst = (int[])UnDst.Clone();
        s.FieldP = (int[])FieldP.Clone(); s.FieldUsable = (bool[])FieldUsable.Clone();
        s.NextCommands = new List<QE>(NextCommands); s.Responses = new List<Resp>(Responses);
        s.ChooseSince = (int[])ChooseSince.Clone(); s.ChooseAsk0 = (int[])ChooseAsk0.Clone(); s.ChooseAsk1 = (int[])ChooseAsk1.Clone();
        s.ChooseCost0 = (int[])ChooseCost0.Clone(); s.ChooseCost1 = (int[])ChooseCost1.Clone();
        s.Demands = Demands.Select(d => d.Clone()).ToList(); s.PorterBusyUntil = (int[])PorterBusyUntil.Clone();
        s.PorterPos = (int[])PorterPos.Clone(); s.ChooseSrc = (int[])ChooseSrc.Clone();
        s.LeisPos = (int[])LeisPos.Clone(); s.LeisNext = (int[])LeisNext.Clone(); s.LeisLegs = (int[])LeisLegs.Clone(); s.LeisTries = (int[])LeisTries.Clone(); s.LeisFail = (int[])LeisFail.Clone();
        return s;   // route vertex arrays are immutable once written, so they are shared
    }
}

public sealed class FSlot
{
    public int Dest; public bool To; public int X0, Y0, FW, FH, Radius; public bool House;
    public volatile int Gen; public Field? Live; public Task<Field?>? Build;
    public long SubmitTs, FinishTs;   // SP-6c: build latency (wall time of this machine, never simulation input)
    public bool Contains(int c, int W) { int x = c % W - X0, y = c / W - Y0; return (uint)x < (uint)FW && (uint)y < (uint)FH; }
}

public sealed class FieldBuilder : IDisposable
{
    readonly BlockingCollection<Action> jobs = new(); readonly Thread[] th;
    public FieldBuilder(int n)
    {
        th = Enumerable.Range(0, Math.Max(1, n)).Select(i => new Thread(() => { foreach (var a in jobs.GetConsumingEnumerable()) a(); }) { IsBackground = true, Name = "field-" + i }).ToArray();
        foreach (var t in th) t.Start();
    }
    public Task<Field?> Submit(WindowCopy w, int dest, bool to, Func<bool> stale, Action<long>? done = null)
    {
        var tcs = new TaskCompletionSource<Field?>(TaskCreationOptions.RunContinuationsAsynchronously);
        jobs.Add(() =>
        {
            try { var f = stale() ? null : Field.BuildFromCopy(w, dest, to, heap.Value!, stale); done?.Invoke(Stopwatch.GetTimestamp()); tcs.SetResult(f); }
            catch (Exception ex) { tcs.SetException(ex); }
        });
        return tcs.Task;
    }
    readonly ThreadLocal<Heap> heap = new(() => new Heap());
    public void Dispose() { jobs.CompleteAdding(); foreach (var t in th) t.Join(); }
}

/// <summary>Per-step measurements (wall time of this machine; never simulation input).</summary>
public struct StepM
{
    public double Routes, Idx, Sheet, Wait, Copy, Phase1, Phase2, Conn, ConnEdge, Replan, Close, Leisure;
    public int Batch, Work, Frontier, HousePend, SharedPend;   // Frontier bits: 1 daily, 2 shift window (R23), 4 band, 8 general flood, 16 leisure window (R23)
    public int FrontierSp6c, Searches, LeisSearches, LeisDecisions;   // SP-6d: FrontierSp6c = the single-step definition of SP-6b/6c
}

public sealed class DayStats
{
    public StepM[] Steps = new StepM[1440];
    public int CacheChecked, CacheMismatch, RouteReq, CostReq, Searches, CacheHits, Dups, FieldHits, Unreachable, Replans, Requeued, Fallbacks, SearchBecausePending;
    public int MaxWaitRoute, MaxWaitCost, MaxQueue, PendingEnd, CacheClears;
    public int FieldPendDaily, FieldPendSheet, FieldPendRoad, FieldWaits; public double FieldWaitMs, FieldWaitMaxMs, CopyMaxMs;
    public long CopyBytes; public int[] FieldPendingSteps = new int[12], FieldPendingFloodSteps = new int[12];
    public int Demands, DemandsDone, DemandRoundsMax, DemandWaitMax, CostRequestsLog, CostRequestsNeeds, ChooseWaitMax, Chooses;
    public double CloseMudMs, CloseEdgeMs; public int CloseMudCells; public int SheetReadings, GeneralFloods, MaxDirtySectors;
    public long CacheEntriesMax; public ulong Hash;
    public List<int> WaitsRoute = new();
    // SP-6c build latency of the shared fields
    public List<double> LatHouseMs = new(), LatSharedMs = new();
    // SP-6d: leisure chosen around the position (R25), bounded routes
    public int LeisDecisions, LeisRequested, LeisOk, LeisRejected, LeisRetries, LeisBackRejected, LeisNoCandidate, LeisCandidatesSum, LeisFallbacks, LeisFieldHits, LeisCacheHits, LeisDups, LeisKilled;
    public List<double> LeisSearchMs = new(), LeisLegM = new();
}

public sealed class Router2 : IDisposable
{
    readonly Env e; readonly Nav g; public Sectors Sec; readonly RP rp; readonly int threads; readonly double paceMs;
    readonly List<Req>[] day; readonly List<int> newRoad, bridges; readonly HashSet<int> pileDst = new();
    readonly Dictionary<long, int[]> cache = new();
    readonly FSlot[] slots; readonly FieldBuilder builder; readonly int radius;
    readonly Dictionary<long, int> sharedIdx = new(); readonly int nShared;   // looked up by key, never iterated
    readonly int[] secStamp; readonly List<int>?[] secCells;
    // SP-6d: walk points (colonos/ocio rule 11), one per 16x16 chunk (32 m = lado_celda_paseo_m = the chunk of ADR-0008/0015); -1 none
    readonly int[] walkPt; readonly int chunkW; readonly ulong leisSeed = XxHash64.OfText("ocio-sp6d");
    readonly List<QE> leisQ = new(); readonly List<(long key, int pt)> cand = new();
    readonly List<int> pathA = new(), pathB = new();
    readonly Searcher seq; readonly ConcurrentBag<Searcher> pool = new();
    readonly Assign15 a15; Xs idxRng;
    public St S; public DayStats D = new();
    static readonly int[] Unreach = [-1, 0];
    bool PorterFlag(int c) => c % rp.porteador_cada == 0;

    public Router2(Env env, List<Req>[] dayReqs, int threads, int fieldThreads, double paceMs, EdgeMode mode, St? state = null, Sectors? sec = null)
    {
        e = env; g = env.G; rp = env.Rp; day = dayReqs; this.threads = threads; this.paceMs = paceMs;
        newRoad = env.NewRoad; bridges = env.Bridges; radius = rp.flow_field_radius_m / 2;
        foreach (var l in day) foreach (var r in l) if (r.Motive == 3 && !env.C.Almacen.Contains(r.Dst) && !env.C.Work.Contains(r.Dst)) pileDst.Add(r.Dst);
        Sec = sec ?? new Sectors(g, 16, mode);
        seq = new Searcher(g);
        var dests = env.C.Comedor.Concat(env.C.Almacen).ToList();
        var sl = new List<FSlot>();
        FSlot NewSlot(int d, bool to, int r, bool house)
        {
            int dx = d % g.W, dy = d / g.W; var s = new FSlot { Dest = d, To = to, Radius = r, House = house };
            s.X0 = Math.Max(0, dx - r); s.Y0 = Math.Max(0, dy - r); s.FW = Math.Min(g.W, dx + r + 1) - s.X0; s.FH = Math.Min(g.W, dy + r + 1) - s.Y0;
            return s;
        }
        for (int i = 0; i < dests.Count; i++)
            for (int t = 0; t < 2; t++) { sharedIdx[((long)dests[i] << 1) | (t == 0 ? 1L : 0L)] = sl.Count; sl.Add(NewSlot(dests[i], t == 0, radius, false)); }
        nShared = sl.Count;
        slots = sl.ToArray();
        D.FieldPendingSteps = new int[slots.Length]; D.FieldPendingFloodSteps = new int[slots.Length];
        secStamp = Enumerable.Repeat(-1, Sec.NS).ToArray(); secCells = new List<int>?[Sec.NS];
        chunkW = (g.W + 15) >> 4; walkPt = WalkPoints();
        builder = new FieldBuilder(fieldThreads);
        a15 = new Assign15(g, env.C, 15); idxRng = new Xs(77);
        int n = rp.colonos;
        S = state ?? new St
        {
            PendingIdx = Enumerable.Repeat(-1, n).ToArray(), Route = new int[n][], RouteEnd = new int[n], RouteSrc = new int[n], RouteDst = new int[n],
            Unreach = new bool[n], UnSrc = new int[n], UnDst = new int[n], FieldP = new int[slots.Length], FieldUsable = new bool[slots.Length],
            ChooseSince = Enumerable.Repeat(-1, n).ToArray(), ChooseAsk0 = new int[n], ChooseAsk1 = new int[n], ChooseCost0 = new int[n], ChooseCost1 = new int[n],
            PorterBusyUntil = new int[n], DailyChangeStep = 0, ChooseSrc = new int[n],
            PorterPos = Enumerable.Range(0, n).Select(i => env.C.HomeOf(i)).ToArray(),
            LeisPos = Enumerable.Repeat(-1, n).ToArray(), LeisNext = Enumerable.Repeat(-1, n).ToArray(), LeisLegs = new int[n], LeisTries = new int[n],
            LeisFail = Enumerable.Repeat(-1, n).ToArray(),
        };
    }

    /// <summary>Walk point of each chunk: the dry, walkable cell outside buildings nearest the chunk centre (ties by index). Computed once (daily step, rule 11).</summary>
    int[] WalkPoints()
    {
        var pts = new int[chunkW * chunkW];
        for (int cy = 0; cy < chunkW; cy++)
            for (int cx = 0; cx < chunkW; cx++)
            {
                int best = -1, bestD = int.MaxValue;
                for (int y = cy * 16; y < Math.Min(g.W, cy * 16 + 16); y++)
                    for (int x = cx * 16; x < Math.Min(g.W, cx * 16 + 16); x++)
                    {
                        int c = y * g.W + x; if (g.SlowDry[c] == 0 || g.WaterDepth[c] > 0 || g.Occ[c] == 1) continue;
                        int dx = 2 * x - (2 * cx * 16 + 15), dy = 2 * y - (2 * cy * 16 + 15), d = dx * dx + dy * dy;
                        if (d < bestD) { bestD = d; best = c; }   // row-major scan: the first at equal distance has the lower index
                    }
                pts[cy * chunkW + cx] = best;
            }
        return pts;
    }

    public void Dispose() => builder.Dispose();

    // ------------------------------------------------------------------ fields
    void Pend(int i, int step, StepM m)
    {
        var s = slots[i]; int gen = ++s.Gen; S.FieldP[i] = step; S.FieldUsable[i] = false; s.Live = null;
        var t0 = Stopwatch.GetTimestamp(); var w = new WindowCopy(g, s.Dest, s.Radius); double cms = Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
        D.CopyBytes += w.Bytes; D.CopyMaxMs = Math.Max(D.CopyMaxMs, cms);
        s.SubmitTs = Stopwatch.GetTimestamp(); s.FinishTs = 0;
        s.Build = builder.Submit(w, s.Dest, s.To, () => s.Gen != gen, ts => { if (s.Gen == gen) Volatile.Write(ref s.FinishTs, ts); });
    }

    /// <summary>Load: usable fields are rebuilt now from the reconstructed grid; pending ones keep their step and copy the window now.</summary>
    public int RestoreFields(Field?[]? reference)
    {
        int diffs = 0;
        for (int i = 0; i < slots.Length; i++)
        {
            var s = slots[i]; int gen = ++s.Gen; var w = new WindowCopy(g, s.Dest, s.Radius); s.SubmitTs = Stopwatch.GetTimestamp(); s.FinishTs = 0;
            if (S.FieldUsable[i])
            {
                s.Live = Field.BuildFromCopy(w, s.Dest, s.To, new Heap());
                if (reference != null && (reference[i] == null || !s.Live!.SameAs(reference[i]!))) diffs++;
            }
            else s.Build = builder.Submit(w, s.Dest, s.To, () => s.Gen != gen, ts => { if (s.Gen == gen) Volatile.Write(ref s.FinishTs, ts); });
        }
        return diffs;
    }

    public Field?[] LiveFields() => slots.Select(s => s.Live).ToArray();

    void FieldsBecomeUsable(int step, ref StepM m)
    {
        for (int i = 0; i < slots.Length; i++)
        {
            if (S.FieldUsable[i] || S.FieldP[i] + rp.flow_field_delay_steps != step) continue;
            var s = slots[i]; var t0 = Stopwatch.GetTimestamp();
            if (!s.Build!.IsCompleted) { D.FieldWaits++; s.Build.Wait(); double w = Stopwatch.GetElapsedTime(t0).TotalMilliseconds; m.Wait += w; D.FieldWaitMs += w; D.FieldWaitMaxMs = Math.Max(D.FieldWaitMaxMs, w); }
            s.Live = s.Build.Result ?? throw new InvalidOperationException("field build discarded but still current");
            long fin = Volatile.Read(ref s.FinishTs); if (fin == 0) fin = Stopwatch.GetTimestamp();
            double lat = (fin - s.SubmitTs) * 1000.0 / Stopwatch.Frequency; (s.House ? D.LatHouseMs : D.LatSharedMs).Add(lat);
            S.FieldUsable[i] = true;
        }
    }

    /// <summary>Shared-destination slot (D11) by key; house fields are read only by leisure (SP-6c).</summary>
    int SlotOf(int dest, bool to) => sharedIdx.TryGetValue(((long)dest << 1) | (to ? 1L : 0L), out int i) ? i : -1;

    /// <summary>Changed cells bucketed by sector, so that each field tests only the sectors of its window (exact per cell).</summary>
    void BucketChanged(List<int> changed, int k)
    {
        foreach (int c in changed)
        {
            int s = Sec.SecOf(c);
            if (secStamp[s] != k) { secStamp[s] = k; (secCells[s] ??= new List<int>()).Clear(); }
            secCells[s]!.Add(c);
        }
    }

    bool Touched(FSlot f, int k)
    {
        int sh = Sec.Shift, sx0 = f.X0 >> sh, sx1 = (f.X0 + f.FW - 1) >> sh, sy0 = f.Y0 >> sh, sy1 = (f.Y0 + f.FH - 1) >> sh;
        for (int sy = sy0; sy <= sy1; sy++)
            for (int sx = sx0; sx <= sx1; sx++)
            {
                int s = sy * Sec.SW + sx; if (secStamp[s] != k) continue;
                foreach (int c in secCells[s]!) if (f.Contains(c, g.W)) return true;
            }
        return false;
    }

    /// <summary>IPathCost.Query: zones differ → -2 (infinite); usable "to" field of b with a in its window → cost; else -1 (NoField).</summary>
    int Query(int a, int b)
    {
        if (!Sec.Reachable(a, b)) return -2;
        int i = SlotOf(b, true); if (i < 0 || !S.FieldUsable[i]) return -1;
        int c = slots[i].Live!.Cost(g, a); return c < 0 ? -1 : c;
    }

    // ------------------------------------------------------------------ one day
    public void RunDay(int from = 0, int to = 1440, Action<int>? atEndOfStep = null)
    {
        var pace = Stopwatch.StartNew();
        for (int k = from; k < to; k++)
        {
            long stepStart = Stopwatch.GetTimestamp();
            var m = new StepM(); Step(k, ref m); D.Steps[k] = m;
            atEndOfStep?.Invoke(k);
            if (paceMs > 0) { while (Stopwatch.GetElapsedTime(stepStart).TotalMilliseconds < paceMs) Thread.SpinWait(50); }
        }
    }

    readonly List<int> lost = new(), regained = new();
    readonly List<int> arrivals = new();
    readonly List<QE> arrivalQ = new();

    void Step(int k, ref StepM m)
    {
        long t0 = Stopwatch.GetTimestamp();
        // ---- roads.route_grid (phase 2): inputs of this step → D3 lists, connectivity, RouteGridStep
        lost.Clear(); regained.Clear(); List<int>? changed = null; int dirtyCount = 0;
        if (k == rp.paso_camino_terminado) { foreach (int c in newRoad) g.Road[c] = 1; changed = g.Refresh(newRoad, lost, regained); }
        bool reading = k >= rp.paso_crecida && k <= rp.paso_fin_crecida && (k - rp.paso_crecida) % rp.road_sheet_cadence_steps == 0;
        if (reading)
        {
            var ts = Stopwatch.GetTimestamp();
            changed = g.FloodReading(FloodLevel(k), bridges, lost, regained);   // producing the list is the water/roads reading, not routes
            m.Sheet = Stopwatch.GetElapsedTime(ts).TotalMilliseconds; D.SheetReadings++;
        }
        long tr = Stopwatch.GetTimestamp();
        if (changed != null && changed.Count > 0)
        {
            var tc = Stopwatch.GetTimestamp(); var dirty = Sec.DirtyOf(changed); dirtyCount = dirty.Count; Sec.Update(dirty);
            m.Conn = Stopwatch.GetElapsedTime(tc).TotalMilliseconds; m.ConnEdge = Sec.LastEdgeCostMs; S.RouteGridStep = k;
            D.MaxDirtySectors = Math.Max(D.MaxDirtySectors, dirtyCount);
            if (reading && dirtyCount >= rp.crecida_general_min_sectores) { m.Frontier |= 8; D.GeneralFloods++; }
        }
        if (k == S.DailyChangeStep) { m.Frontier |= 1; S.RouteGridStep = k; }
        bool shiftStep = Array.IndexOf(rp.pasos_turno, k) >= 0;
        if (Array.IndexOf(rp.pasos_franja, k) >= 0) m.Frontier |= 4;
        m.FrontierSp6c = m.Frontier | (shiftStep ? 2 : 0);
        // SP-6d, R23: the whole stagger window of the shift and of leisure is a frontier
        int ss = Math.Max(1, rp.shift_stagger_steps), ls = Math.Max(1, rp.leisure_stagger_steps);
        foreach (int t in rp.pasos_turno) if (k >= t && k < t + ss) m.Frontier |= 2;
        if (k >= rp.leisure_start_step && k < rp.leisure_start_step + ls) m.Frontier |= 16;

        // ---- settler_transport.invalidate: cache, fields to pending with a new copy, replans (D9), unreachable re-evaluation
        bool anyChange = changed != null && changed.Count > 0;
        if (anyChange || k == S.DailyChangeStep)
        {
            if (!rp.control_vaciado_solo_transitabilidad || lost.Count > 0 || regained.Count > 0) { cache.Clear(); D.CacheClears++; }
            var tcp = Stopwatch.GetTimestamp(); bool daily = k == S.DailyChangeStep;
            if (!daily) BucketChanged(changed!, k);
            for (int i = 0; i < slots.Length; i++)
            {
                if (!daily && !Touched(slots[i], k)) continue;
                Pend(i, k, m);
                m.SharedPend++; if (daily) D.FieldPendDaily++; else if (reading) D.FieldPendSheet++; else D.FieldPendRoad++;
            }
            m.Copy = Stopwatch.GetElapsedTime(tcp).TotalMilliseconds;
        }
        if (lost.Count > 0)
        {
            var tp = Stopwatch.GetTimestamp(); var lostSec = new bool[Sec.NS]; foreach (int c in lost) lostSec[Sec.SecOf(c)] = true;
            for (int i = 0; i < rp.colonos; i++)
            {
                var r = S.Route[i]; if (r == null || S.RouteEnd[i] <= k || S.PendingIdx[i] >= 0) continue;
                if (RouteCrosses(r, lostSec)) { Enqueue(new QE { Enq = k, Ord = 0, Id = i, Src = S.RouteSrc[i], Dst = S.RouteDst[i], Motive = 5 }); D.Replans++; }
            }
            m.Replan = Stopwatch.GetElapsedTime(tp).TotalMilliseconds;
        }
        if (regained.Count > 0)
            for (int i = 0; i < rp.colonos; i++)
                if (S.Unreach[i] && S.PendingIdx[i] < 0 && Sec.Reachable(S.UnSrc[i], S.UnDst[i])) { S.Unreach[i] = false; Enqueue(new QE { Enq = k, Ord = 0, Id = i, Src = S.UnSrc[i], Dst = S.UnDst[i], Motive = 6 }); D.Requeued++; }
        double routesA = Stopwatch.GetElapsedTime(tr).TotalMilliseconds;

        // ---- fields usable from p + delay (waiting is real time lost, not counted in the step)
        FieldsBecomeUsable(k, ref m);

        // ---- ADR-0015 / ADR-0028: indexes, flooded buildings, coverage, recount; needs.step chooses a canteen
        long ti = Stopwatch.GetTimestamp();
        a15.FloodedBuildings();
        int marks = 0; foreach (var r in day[k]) if (r.Motive == 3) marks++;
        a15.RefreshIndexes(marks, ref idxRng);
        if (shiftStep) a15.Coverage(rp.colonos);
        if ((m.Frontier & 4) != 0) a15.Recount();
        NeedsStep(k);
        double idxA = Stopwatch.GetElapsedTime(ti).TotalMilliseconds;

        // ---- settler_transport.step: phase 1 commands + this step's requests, batch in three phases
        long ts2 = Stopwatch.GetTimestamp();
        S.Responses.Clear();
        double routesL = 0;
        { long tle = Stopwatch.GetTimestamp(); LeisureStep(k, ref m); m.Leisure = Stopwatch.GetElapsedTime(tle).TotalMilliseconds; routesL = m.Leisure; }
        long ts3 = Stopwatch.GetTimestamp();
        arrivalQ.Clear(); arrivalQ.AddRange(S.NextCommands); S.NextCommands.Clear(); arrivalQ.AddRange(leisQ);
        foreach (var r in day[k]) if (!(r.Motive == 1 && e.C.Comedor.Contains(r.Dst))) arrivalQ.Add(new QE { Enq = k, Ord = 0, Id = r.Col, Src = SrcOf(r, k), Dst = r.Dst, Motive = r.Motive });
        arrivalQ.Sort((x, y) => x.Ord != y.Ord ? x.Ord.CompareTo(y.Ord) : x.Id != y.Id ? x.Id.CompareTo(y.Id) : x.Label.CompareTo(y.Label));
        foreach (var q in arrivalQ) { var qq = q; qq.Enq = k; Enqueue(qq); }
        Batch(k, ref m);
        double routesB = Stopwatch.GetElapsedTime(ts3).TotalMilliseconds + (ts3 - ts2) * 1000.0 / Stopwatch.Frequency - routesL;   // leisure measured apart

        // ---- logistics.trips: porters for loose piles (lower bound and rounds of cost requests)
        long tl = Stopwatch.GetTimestamp();
        foreach (var r in day[k]) if (r.Motive == 3 && pileDst.Contains(r.Dst)) { S.Demands.Add(new Demand { Id = S.NextDemand++, Birth = k, Pile = r.Dst }); D.Demands++; }
        LogisticsTrips(k);
        foreach (var r in day[k]) if (PorterFlag(r.Col)) S.PorterPos[r.Col] = r.Dst;
        double idxB = Stopwatch.GetElapsedTime(tl).TotalMilliseconds;

        m.Routes = routesA + routesB; m.Idx = idxA + idxB;
        D.MaxQueue = Math.Max(D.MaxQueue, LiveQueue());
        D.CacheEntriesMax = Math.Max(D.CacheEntriesMax, cache.Count);
        for (int i = 0; i < slots.Length; i++) if (!S.FieldUsable[i]) { D.FieldPendingSteps[i]++; if (k >= rp.paso_crecida && k <= rp.paso_fin_crecida) D.FieldPendingFloodSteps[i]++; }
    }


    int FloodLevel(int k)
    {
        int peak = rp.crecida_nivel_max_mm * 10;
        if (k <= rp.paso_pico_crecida) return (int)((long)peak * (k - rp.paso_crecida) / (rp.paso_pico_crecida - rp.paso_crecida));
        return (int)((long)peak * (rp.paso_fin_crecida - k) / (rp.paso_fin_crecida - rp.paso_pico_crecida));
    }

    bool RouteCrosses(int[] v, bool[] lostSec)
    {
        // v = [cost, wet, cell0, turn..., last]: walk the straight runs between turn vertices
        for (int i = 2; i + 1 < v.Length; i++)
        {
            int a = v[i], b = v[i + 1]; int ax = a % g.W, ay = a / g.W, bx = b % g.W, by = b / g.W;
            int sx = Math.Sign(bx - ax), sy = Math.Sign(by - ay); int x = ax, y = ay;
            while (true)
            {
                int c = y * g.W + x; if (lostSec[Sec.SecOf(c)] && g.Slow[c] == 0) return true;
                if (x == bx && y == by) break; x += sx; y += sy;
            }
        }
        return false;
    }

    // ------------------------------------------------------------------ colonos/ocio rules 8-10 with R25 (SP-6d): chosen around the position, bounded route
    /// <summary>The canteen request that ends leisure leaves from where leisure left the colonist.</summary>
    int SrcOf(Req r, int k) => k == rp.leisure_end_step && S.LeisPos[r.Col] >= 0 ? S.LeisPos[r.Col] : r.Src;

    /// <summary>Keyed draw u(seed, colonist, step, purpose, j) in [0, 1) (colonos/ocio rule 17, F3): no sequential stream.</summary>
    double U(int col, int k, int purpose, int j) => (XxHash64.Of4(leisSeed, (ulong)col, (ulong)k, (ulong)purpose, (ulong)j) >> 11) * (1.0 / (1UL << 53));

    int BoundCells => (int)(rp.leisure_radius_m * rp.leisure_bound_factor / 2);

    void LeisureStep(int k, ref StepM m)
    {
        leisQ.Clear(); int n = rp.colonos;
        if (k == rp.leisure_start_step)
        {
            int ls = Math.Max(1, rp.leisure_stagger_steps);
            for (int i = 0; i < n; i++) { S.LeisPos[i] = e.C.LeisureStartPos[i]; S.LeisNext[i] = k + i % ls; S.LeisLegs[i] = 0; S.LeisTries[i] = 0; S.LeisFail[i] = -1; }
        }
        if (k < rp.leisure_start_step || k >= rp.leisure_end_step) return;
        for (int i = 0; i < n; i++)
        {
            if (S.LeisNext[i] != k) continue;
            D.LeisDecisions++; m.LeisDecisions++;
            int pos = S.LeisPos[i], dst = Choose(i, k, pos);
            if (dst < 0) { S.LeisNext[i] = -1; D.LeisNoCandidate++; S.Hash = XxHash64.Of4(S.Hash, 0x4E, (ulong)i, 0, (ulong)k); continue; }   // back to the anchor
            leisQ.Add(new QE { Enq = k, Ord = 0, Id = i, Src = pos, Dst = dst, Motive = 4, Bound = BoundCells });
            S.LeisNext[i] = -2; D.LeisRequested++;
            S.Hash = XxHash64.Of4(S.Hash, 0x4F, (ulong)i, (ulong)dst, (ulong)k);
        }
    }

    /// <summary>Candidates around the position: N nearest walk points by the chunk index (leisure_pick 1) or N keyed draws in the ring (0, F3); then a keyed draw.</summary>
    int Choose(int col, int k, int pos)
    {
        cand.Clear();
        int px = pos % g.W, py = pos / g.W, rMax = rp.leisure_radius_m / 2, rMin = rp.leisure_rmin_m / 2, N = Math.Max(1, rp.leisure_candidates);
        long rMax2 = (long)rMax * rMax, rMin2 = (long)rMin * rMin;
        bool Ok(int pt) => pt >= 0 && pt != pos && pt != S.LeisFail[col] && Sec.Reachable(pos, pt);
        if (rp.leisure_pick == 1)
        {
            // index per chunk (ADR-0015 D1): rings of chunks by Chebyshev distance, key (squared distance, cell); stops when no further ring can enter
            int cx = px >> 4, cy = py >> 4;
            for (int d = 0; ; d++)
            {
                long ringMin = d == 0 ? 0 : (long)(d - 1) * 16 + 1;   // lower bound (cells) of the distance from pos to any cell of ring d
                if (ringMin * ringMin > rMax2) break;
                if (cand.Count >= N && ringMin * ringMin > cand[N - 1].key >> 24) break;
                for (int y = cy - d; y <= cy + d; y++)
                {
                    if ((uint)y >= (uint)chunkW) continue;
                    int stepX = (y == cy - d || y == cy + d) ? 1 : 2 * d;
                    for (int x = cx - d; x <= cx + d; x += stepX)
                    {
                        if ((uint)x >= (uint)chunkW) continue;
                        int pt = walkPt[y * chunkW + x]; if (pt < 0) continue;
                        long dx = pt % g.W - px, dy = pt / g.W - py, d2 = dx * dx + dy * dy;
                        if (d2 < rMin2 || d2 > rMax2 || !Ok(pt)) continue;
                        Insert((d2 << 24) | (uint)pt, pt, N);
                    }
                }
            }
        }
        else
        {
            // F3 with the anchor at the position: N keyed draws uniform in the area of the ring [rMin, R]
            for (int j = 0; j < N; j++)
            {
                double th = 2 * Math.PI * U(col, k, 1, 2 * j), r = Math.Sqrt(rMin2 + U(col, k, 1, 2 * j + 1) * (rMax2 - rMin2));
                int x = px + (int)Math.Round(Math.Cos(th) * r), y = py + (int)Math.Round(Math.Sin(th) * r);
                if ((uint)x >= (uint)g.W || (uint)y >= (uint)g.W) continue;
                int pt = walkPt[(y >> 4) * chunkW + (x >> 4)];
                if (!Ok(pt)) continue;
                bool dup = false; foreach (var c in cand) if (c.pt == pt) { dup = true; break; }
                if (!dup) cand.Add((j, pt));
            }
        }
        D.LeisCandidatesSum += cand.Count;
        if (cand.Count == 0) return -1;
        int pick = (int)(U(col, k, 2, 0) * cand.Count);
        return cand[Math.Min(pick, cand.Count - 1)].pt;
    }

    void Insert(long key, int pt, int n)
    {
        if (cand.Count >= n && key >= cand[n - 1].key) return;
        int at = cand.Count; while (at > 0 && cand[at - 1].key > key) at--;
        cand.Insert(at, (key, pt)); if (cand.Count > n) cand.RemoveAt(cand.Count - 1);
    }

    /// <summary>Phase 3: what leisure does with the answer to its leg (rule 9 and the rejection of R25).</summary>
    void LeisureAnswer(int k, QE q, int[] v)
    {
        int i = q.Id; if (S.LeisNext[i] != -2) return;
        if (ReferenceEquals(v, Unreach) || v[0] < 0)
        {
            D.LeisRejected++; S.LeisFail[i] = q.Dst; S.LeisTries[i]++;
            if (S.LeisTries[i] <= rp.leisure_retries_max) { S.LeisNext[i] = k + 1; D.LeisRetries++; }
            else { S.LeisNext[i] = -1; D.LeisBackRejected++; }   // back to the anchor: waits outside
            return;
        }
        D.LeisOk++; D.LeisLegM.Add(Dist(q.Src, q.Dst));
        S.LeisPos[i] = q.Dst; S.LeisLegs[i]++; S.LeisTries[i] = 0; S.LeisFail[i] = -1;
        S.LeisNext[i] = S.LeisLegs[i] < rp.leisure_legs_max ? k + rp.leisure_stop_min_steps + (int)(U(i, k, 3, 0) * rp.leisure_stop_span_steps) : -1;
    }

    double Dist(int a, int b) { double dx = a % g.W - b % g.W, dy = a / g.W - b / g.W; return 2 * Math.Sqrt(dx * dx + dy * dy); }

    public int SlotCount => slots.Length; public int SharedCount => nShared;

    void Enqueue(QE q)
    {
        if (q.Ord == 0 && q.Label == 0)
        {
            int old = S.PendingIdx[q.Id];
            if (old >= 0) { var o = S.Queue[old]; o.Dead = true; S.Queue[old] = o; }   // one live intention per colonist
            S.PendingIdx[q.Id] = S.Queue.Count; D.RouteReq++;
        }
        else D.CostReq++;
        S.Queue.Add(q);
    }

    int LiveQueue() { int n = 0; for (int i = S.Head; i < S.Queue.Count; i++) if (!S.Queue[i].Dead) n++; return n; }

    // ------------------------------------------------------------------ needs.step (ADR-0028 D5)
    void NeedsStep(int k)
    {
        // responses written in k-1 are readable now (before settler_transport.step clears them)
        foreach (var r in S.Responses)
        {
            if (r.Ord != 0 || r.Label == 0 || S.ChooseSince[r.Id] < 0) continue;
            if (r.Label == 1) S.ChooseCost0[r.Id] = r.Cost; else S.ChooseCost1[r.Id] = r.Cost;
        }
        for (int i = 0; i < rp.colonos; i++)
        {
            if (S.ChooseSince[i] < 0) continue;
            if ((S.ChooseAsk0[i] != 0 && S.ChooseCost0[i] == int.MinValue) || (S.ChooseAsk1[i] != 0 && S.ChooseCost1[i] == int.MinValue)) continue;
            ChooseCanteen(k, i, S.ChooseCost0[i], S.ChooseCost1[i]);
        }
        foreach (var r in day[k])
        {
            if (r.Motive != 1 || !e.C.Comedor.Contains(r.Dst)) continue;
            int src = SrcOf(r, k);
            int c0 = Query(src, e.C.Comedor[0]), c1 = Query(src, e.C.Comedor[1]);
            S.ChooseSince[r.Col] = k; S.ChooseAsk0[r.Col] = 0; S.ChooseAsk1[r.Col] = 0; S.ChooseCost0[r.Col] = c0; S.ChooseCost1[r.Col] = c1;
            S.ChooseSrc[r.Col] = src;
            if (c0 != -1 && c1 != -1) { ChooseCanteen(k, r.Col, c0, c1); continue; }
            // NoField: with two candidates both fit in one round; ask the ones without cost
            if (c0 == -1) { S.ChooseAsk0[r.Col] = 1; S.ChooseCost0[r.Col] = int.MinValue; S.NextCommands.Add(new QE { Ord = 0, Id = r.Col, Label = 1, Src = src, Dst = e.C.Comedor[0] }); D.CostRequestsNeeds++; }
            if (c1 == -1) { S.ChooseAsk1[r.Col] = 1; S.ChooseCost1[r.Col] = int.MinValue; S.NextCommands.Add(new QE { Ord = 0, Id = r.Col, Label = 2, Src = src, Dst = e.C.Comedor[1] }); D.CostRequestsNeeds++; }
        }
    }

    void ChooseCanteen(int k, int col, int c0, int c1)
    {
        int pick = c0 < 0 && c1 < 0 ? -1 : c0 < 0 ? 1 : c1 < 0 ? 0 : (c1 < c0 ? 1 : 0);
        D.ChooseWaitMax = Math.Max(D.ChooseWaitMax, k - S.ChooseSince[col]); D.Chooses++;
        S.ChooseSince[col] = -1;
        if (pick < 0) return;
        Enqueue(new QE { Enq = k, Ord = 0, Id = col, Src = S.ChooseSrc[col], Dst = e.C.Comedor[pick], Motive = 1 });
    }

    // ------------------------------------------------------------------ logistics.trips (ADR-0028 D2, D3)
    void LogisticsTrips(int k)
    {
        foreach (var r in S.Responses) if (r.Ord == 1) { var d = S.Demands[r.Id]; int j = Array.IndexOf(d.Asked, r.Label); if (j >= 0) d.Cost[j] = r.Cost; }
        int emitted = 0;
        foreach (var d in S.Demands)
        {
            if (d.Done) continue;
            if (d.Round >= 0 && d.Cost.Any(c => c == int.MinValue)) continue;   // waiting for the whole round
            // known costs: answered candidates still free and in the zone, plus free porters whose cost can be read now
            long best = long.MaxValue; int bestP = -1; long lbUnknown = long.MaxValue; var unknown = new List<(long lb, int p)>();
            for (int j = 0; j < d.Asked.Length; j++)
            {
                int p = d.Asked[j]; if (S.PorterBusyUntil[p] > k || d.Cost[j] < 0 || !Sec.Reachable(S.PorterPos[p], d.Pile)) continue;
                if (d.Cost[j] < best || (d.Cost[j] == best && p < bestP)) { best = d.Cost[j]; bestP = p; }
            }
            for (int p = 0; p < rp.colonos; p += rp.porteador_cada)
            {
                if (S.PorterBusyUntil[p] > k || Array.IndexOf(d.Asked, p) >= 0) continue;
                int q = Query(S.PorterPos[p], d.Pile); if (q == -2) continue;
                if (q >= 0) { if (q < best || (q == best && p < bestP)) { best = q; bestP = p; } continue; }
                long lb = g.Octile(S.PorterPos[p], d.Pile); unknown.Add((lb, p)); lbUnknown = Math.Min(lbUnknown, lb);
            }
            bool roundsLeft = d.Round + 1 < rp.path_cost_rounds_max;
            if (bestP >= 0 && (unknown.Count == 0 || best <= lbUnknown || !roundsLeft))
            {
                S.PorterBusyUntil[bestP] = k + (int)(best / 60000) + 10; d.Done = true; D.DemandsDone++;
                D.DemandWaitMax = Math.Max(D.DemandWaitMax, k - d.Birth); D.DemandRoundsMax = Math.Max(D.DemandRoundsMax, d.Round + 1);
                S.Hash = XxHash64.Of4(S.Hash, 0xD, (ulong)d.Id, (ulong)bestP, (ulong)k);
                continue;
            }
            if (bestP < 0 && !roundsLeft) { d.Round = -1; d.Asked = []; d.Cost = []; continue; }   // nobody left: starts again
            if (unknown.Count == 0 || !roundsLeft) continue;   // waits for an event (a porter becomes free)
            if (emitted + rp.path_cost_requests_per_round > rp.path_cost_requests_per_step_max) continue;   // starts next step, in order
            unknown.Sort(); int n = Math.Min(rp.path_cost_requests_per_round, unknown.Count);
            d.Round++; d.Asked = d.Asked.Concat(unknown.Take(n).Select(u => u.p)).ToArray(); d.Cost = d.Cost.Concat(Enumerable.Repeat(int.MinValue, n)).ToArray();
            foreach (var u in unknown.Take(n)) { S.NextCommands.Add(new QE { Ord = 1, Id = d.Id, Label = u.p, Src = S.PorterPos[u.p], Dst = d.Pile }); D.CostRequestsLog++; emitted++; }
        }
    }

    // ------------------------------------------------------------------ the batch (D8)
    enum Kind : byte { Unreach, Field, Search, Hit, Dup }
    struct Item { public int Qi; public Kind K; public int Work; public int Slot; public int Owner; public int[]? Res; public List<int>? Corr; }
    readonly List<Item> items = new(); readonly List<int> workIdx = new(); readonly Dictionary<long, int> owner = new();
    readonly Stack<List<int>> corrPool = new();

    bool FieldFor(int src, int dst, out int slot)
    {
        slot = SlotOf(dst, true);
        if (slot >= 0 && S.FieldUsable[slot] && slots[slot].Live!.Cost(g, src) >= 0) return true;
        slot = SlotOf(src, false);
        if (slot >= 0 && S.FieldUsable[slot] && slots[slot].Live!.Cost(g, dst) >= 0) return true;
        slot = -1; return false;
    }

    bool SharedPending(int src, int dst)
    {
        int a = SlotOf(dst, true), b = SlotOf(src, false);
        return (a >= 0 && !S.FieldUsable[a]) || (b >= 0 && !S.FieldUsable[b]);
    }

    void Batch(int k, ref StepM m)
    {
        long t1 = Stopwatch.GetTimestamp();
        workIdx.Clear(); owner.Clear();
        int countCap = rp.routes_max_per_step, workCap = rp.route_work_max_per_step, unit = rp.route_work_unit_lower_bound_ms;
        long sumWork = 0; int i = S.Head;
        // phase 1 (sequential, queue order): zone, field, corridor (also for cache hits: nominal work), cache, duplicates; close by caps
        for (; i < S.Queue.Count; i++)
        {
            var q = S.Queue[i]; if (q.Dead) continue;
            if (items.Count >= countCap) break;
            if (workCap > 0 && items.Count > 0 && sumWork >= workCap) break;
            var it = new Item { Qi = i, Owner = -1, Slot = -1 };
            if (!Sec.Reachable(q.Src, q.Dst)) { it.K = Kind.Unreach; it.Work = 1; it.Res = Unreach; }
            else if (FieldFor(q.Src, q.Dst, out int sl)) { it.K = Kind.Field; it.Work = 1; it.Slot = sl; }
            else
            {
                if (SharedPending(q.Src, q.Dst)) D.SearchBecausePending++;
                it.K = Kind.Search;
                // SP-6d: the corridor is no longer computed here (ADR-0014 D8 as adopted): phase 2 computes it only for what is searched
                it.Work = unit > 0 ? (int)Math.Max(1, (g.Octile(q.Src, q.Dst) + unit - 1) / unit) : 1;
                long key = Key(q);
                if (cache.TryGetValue(key, out var hit)) { it.K = Kind.Hit; it.Res = hit; D.CacheHits++; if (q.Motive == 4) D.LeisCacheHits++; }
                else if (owner.TryGetValue(key, out int o)) { it.K = Kind.Dup; it.Owner = o; D.Dups++; if (q.Motive == 4) D.LeisDups++; }
                else { owner[key] = items.Count; workIdx.Add(items.Count); }
            }
            if (it.K == Kind.Field) { workIdx.Add(items.Count); if (q.Motive == 4) D.LeisFieldHits++; }
            sumWork += it.Work; items.Add(it);
            int wait = k - q.Enq;
            if (q.Ord == 0 && q.Label == 0) { D.MaxWaitRoute = Math.Max(D.MaxWaitRoute, wait); D.WaitsRoute.Add(wait); } else D.MaxWaitCost = Math.Max(D.MaxWaitCost, wait);
        }
        // the head skips everything consumed or dead before i
        S.Head = i;
        m.Phase1 = Stopwatch.GetElapsedTime(t1).TotalMilliseconds; m.Batch = items.Count; m.Work = (int)Math.Min(int.MaxValue, sumWork);

        // phase 2 (parallel in fixed-size blocks, ADR-0002 D6): searches and field extractions
        long t2 = Stopwatch.GetTimestamp();
        int bs = Math.Max(1, rp.batch_block_size), nb = (workIdx.Count + bs - 1) / bs;
        var itemsArr = items; var qArr = S.Queue;
        if (itemMs.Length < items.Count) itemMs = new double[Math.Max(items.Count, 2 * itemMs.Length)];
        var msArr = itemMs;
        if (threads <= 1 || nb <= 1) { var s = Rent(); for (int b = 0; b < nb; b++) Block(s, b); pool.Add(s); }
        else Parallel.For(0, nb, new ParallelOptions { MaxDegreeOfParallelism = threads }, Rent, (b, _, s) => { Block(s, b); return s; }, s => pool.Add(s));
        m.Phase2 = Stopwatch.GetElapsedTime(t2).TotalMilliseconds;

        // phase 3 (sequential, queue order): cache, delivery, cost responses, hash
        for (int j = 0; j < items.Count; j++)
        {
            var it = items[j]; var q = S.Queue[it.Qi];
            var v = it.K == Kind.Dup ? items[it.Owner].Res! : it.Res!;
            if (rp.validar_cache && it.K == Kind.Hit)
            {
                List<int>? none = null; var fresh = SearchRoute(seq, q, ref none); D.CacheChecked++;
                if (!fresh.AsSpan().SequenceEqual(v)) D.CacheMismatch++;
            }
            if (it.K == Kind.Search && !ReferenceEquals(v, Unreach)) cache[Key(q)] = v;
            switch (it.K) { case Kind.Search: D.Searches++; m.Searches++; if (q.Motive == 4) { m.LeisSearches++; D.LeisSearchMs.Add(itemMs[j]); } break; case Kind.Field: D.FieldHits++; break; case Kind.Unreach: D.Unreachable++; break; }
            if (q.Motive == 4 && q.Ord == 0 && q.Label == 0)
            {
                // leisure leg: delivered or rejected; a rejection is not the Unreachable state of transport (the colonist chooses again)
                S.PendingIdx[q.Id] = -1;
                if (!ReferenceEquals(v, Unreach) && v[0] >= 0) { S.Unreach[q.Id] = false; S.Route[q.Id] = v; S.RouteSrc[q.Id] = q.Src; S.RouteDst[q.Id] = q.Dst; S.RouteEnd[q.Id] = k + Math.Max(1, v[0] / 60000); }
                LeisureAnswer(k, q, v);
            }
            else if (q.Ord == 0 && q.Label == 0)
            {
                S.PendingIdx[q.Id] = -1;
                if (ReferenceEquals(v, Unreach) || v[0] < 0) { S.Unreach[q.Id] = true; S.UnSrc[q.Id] = q.Src; S.UnDst[q.Id] = q.Dst; S.Route[q.Id] = null!; }
                else { S.Unreach[q.Id] = false; S.Route[q.Id] = v; S.RouteSrc[q.Id] = q.Src; S.RouteDst[q.Id] = q.Dst; S.RouteEnd[q.Id] = k + Math.Max(1, v[0] / 60000); }
            }
            else S.Responses.Add(new Resp { Ord = q.Ord, Id = q.Id, Label = q.Label, Cost = v[0], GridStep = S.RouteGridStep });
            ulong vh = 0; for (int x = 2; x < v.Length; x++) vh = vh * 1099511628211UL + (uint)v[x];
            S.Hash = XxHash64.Of4(S.Hash, ((ulong)q.Ord << 56) | ((ulong)(uint)q.Label << 24) | (uint)q.Id, (ulong)(uint)v[0], vh, (ulong)k);
        }
        items.Clear();
        if (S.Head > 4096 && S.Head * 2 > S.Queue.Count) Compact();

        void Block(Searcher s, int b)
        {
            for (int x = b * bs; x < Math.Min(workIdx.Count, (b + 1) * bs); x++)
            {
                int j = workIdx[x]; var it = itemsArr[j]; var q = qArr[it.Qi];
                long ti = Stopwatch.GetTimestamp();
                if (it.K == Kind.Field)
                {
                    var f = slots[it.Slot].Live!; bool to = slots[it.Slot].To; int c = to ? q.Src : q.Dst;
                    f.Extract(g, c, s.Path); it.Res = Bench.Vertices(s.Path, f.Cost(g, c), false);
                }
                else it.Res = SearchRoute(s, q, ref it.Corr);
                msArr[j] = Stopwatch.GetElapsedTime(ti).TotalMilliseconds;
                itemsArr[j] = it;
            }
        }
    }

    double[] itemMs = new double[256];

    /// <summary>Cache and duplicate key: (source, destination), with bit 30 of the destination marking a bounded leisure leg (cells &lt; 2^24).</summary>
    static long Key(QE q) => ((long)q.Src << 32) | (uint)(q.Bound > 0 ? q.Dst | (1 << 30) : q.Dst);

    /// <summary>SP-6d: leisure leg bounded to a disc of q.Bound cells around the origin: the D6 corridor cut to the disc; if it gives
    /// no route, A* of cells inside the disc; no route inside the disc = rejection.</summary>
    int[] SearchBounded(Searcher s, QE q, ref List<int>? corr)
    {
        int ox = q.Src % g.W, oy = q.Src / g.W, cost = -1;
        if (Sec.SecOf(q.Src) != Sec.SecOf(q.Dst))
        {
            corr ??= new List<int>();
            if (!s.CorridorList(Sec, q.Src, q.Dst, Bench2.Dilate, corr)) corr.Clear();
            corr.RemoveAll(sc => !SecInDisc(sc, ox, oy, q.Bound));
            if (corr.Count > 0) { s.StampList(Sec, corr); cost = s.AStar(q.Src, q.Dst, 100, true); }
            if (cost < 0) Interlocked.Increment(ref D.LeisFallbacks);
        }
        if (cost < 0)
        {
            var disc = new List<int>();
            int r = q.Bound, sx0 = Math.Max(0, (ox - r) >> Sec.Shift), sx1 = Math.Min(Sec.SW - 1, (ox + r) >> Sec.Shift), sy0 = Math.Max(0, (oy - r) >> Sec.Shift), sy1 = Math.Min(Sec.SW - 1, (oy + r) >> Sec.Shift);
            for (int sy = sy0; sy <= sy1; sy++) for (int sx = sx0; sx <= sx1; sx++) { int sc = sy * Sec.SW + sx; if (SecInDisc(sc, ox, oy, r)) disc.Add(sc); }
            s.StampList(Sec, disc); cost = s.AStar(q.Src, q.Dst, 100, true);
        }
        return cost < 0 ? Unreach : Bench.Vertices(s.Path, cost, false);
    }

    bool SecInDisc(int sc, int ox, int oy, int r)
    {
        int size = 1 << Sec.Shift, x0 = (sc % Sec.SW) << Sec.Shift, y0 = (sc / Sec.SW) << Sec.Shift;
        long dx = Math.Max(0, Math.Max(x0 - ox, ox - (x0 + size - 1))), dy = Math.Max(0, Math.Max(y0 - oy, oy - (y0 + size - 1)));
        return dx * dx + dy * dy <= (long)r * r;
    }

    int[] SearchRoute(Searcher s, QE q, ref List<int>? corr)
    {
        if (q.Bound > 0) return SearchBounded(s, q, ref corr);
        int cost;
        if (Sec.SecOf(q.Src) == Sec.SecOf(q.Dst)) cost = s.AStar(q.Src, q.Dst, 100, false);
        else
        {
            if (corr == null) { var tmp = new List<int>(); if (!s.CorridorList(Sec, q.Src, q.Dst, Bench2.Dilate, tmp)) tmp.Clear(); corr = tmp; }
            if (corr.Count == 0) cost = -1;
            else { s.StampList(Sec, corr); cost = s.AStar(q.Src, q.Dst, 100, true); }
            if (cost < 0) { Interlocked.Increment(ref D.Fallbacks); cost = s.AStar(q.Src, q.Dst, 100, false); }
        }
        return cost < 0 ? Unreach : Bench.Vertices(s.Path, cost, false);
    }

    Searcher Rent() => pool.TryTake(out var s) ? s : new Searcher(g);

    void Compact()
    {
        var nq = new List<QE>(S.Queue.Count - S.Head);
        for (int i = S.Head; i < S.Queue.Count; i++) nq.Add(S.Queue[i]);
        S.Queue = nq; S.Head = 0;
        Array.Fill(S.PendingIdx, -1);
        for (int i = 0; i < nq.Count; i++) if (!nq[i].Dead && nq[i].Ord == 0 && nq[i].Label == 0) S.PendingIdx[nq[i].Id] = i;
    }

    public void Finish()
    {
        D.PendingEnd = LiveQueue();
        ulong h = S.Hash; for (int i = S.Head; i < S.Queue.Count; i++) { var q = S.Queue[i]; if (!q.Dead) h = XxHash64.Of4(h, (ulong)q.Enq, ((ulong)q.Ord << 56) | (uint)q.Id, (ulong)(uint)q.Label, (ulong)(uint)q.Dst); }
        D.Hash = h;
    }
}
