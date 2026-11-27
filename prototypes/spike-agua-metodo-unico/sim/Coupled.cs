// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿qué método de agua único cabe a todas las velocidades? / Fecha: 2026-11-27
namespace SpikeAgua;

/// <summary>
/// Candidate 1: 1D network over the whole river (compound section) plus 2D patches only where the water overflows or ponds.
/// The river is a chain of sections marched downstream every world step. A 2D reach replaces a run of consecutive sections:
/// it receives the 1D discharge at its upstream edge, runs the explicit 2D model on a slice of the terrain, and returns the discharge
/// that leaves its downstream column to the 1D chain. The reach set is a pure function of the simulated state (activation threshold
/// over the bank depth, buffer, static zones for built works), so it does not depend on the game speed.
/// </summary>
public sealed class CoupledMethod : IMethod
{
    public string Name { get; }
    public Terrain T { get; }
    private readonly Params _p;
    private readonly int _threads;
    private readonly float _threshold;
    private readonly SectionTable _tab;
    private readonly River1D _river;
    private readonly int _stride;
    private readonly int[] _ctl;
    private readonly double[] _ctlQ;
    private readonly float[] _qOut;
    private readonly List<(int s0, int s1)> _staticZones = new();
    private readonly List<Reach> _reaches = new();
    public long Activations, Deactivations;
    public long CellsLast;
    public double Ms2D, Ms1D;

    private sealed class Reach
    {
        public int S0, S1, Cx0, Cx1, Y0, Y1, Nx, Ny;
        public Water W = null!;
        public bool IsStatic;
        public List<(int k, int local)> Ctl = new();
        public double PrevOut;
    }

    public CoupledMethod(string name, Terrain t, Params p, int threads, float threshold, int[] ctlCols, IEnumerable<(float x0, float x1)>? staticZonesM = null)
    {
        Name = name; T = t; _p = p; _threads = threads; _threshold = threshold; _ctl = ctlCols; _ctlQ = new double[ctlCols.Length];
        _tab = new SectionTable(p.valle, p.agua, p.acoplado);
        _stride = p.acoplado.zancada_columnas;
        _river = new River1D(t, _tab, _stride);
        _qOut = new float[_river.N];
        if (staticZonesM != null)
            foreach (var (x0, x1) in staticZonesM)
                _staticZones.Add((Math.Max(0, (int)(x0 / t.Cell) / _stride), Math.Min(_river.N - 1, (int)(x1 / t.Cell) / _stride)));
    }

    public void Init(float qBase)
    {
        _river.SeedSteady(qBase);
        foreach (var z in _staticZones) Activate(z.s0, z.s1, true);
    }

    private bool InStatic(int i) { foreach (var z in _staticZones) if (i >= z.s0 && i <= z.s1) return true; return false; }

    private Reach? ReachAt(int section) { foreach (var r in _reaches) if (section >= r.S0 && section <= r.S1) return r; return null; }

    private float EquivalentDepth(Reach r, int i)
    {
        int c0 = i * _stride - r.Cx0, c1 = c0 + _stride; double vol = 0;
        for (int y = 0; y < r.Ny; y++) { long row = (long)y * r.Nx; for (int x = c0; x < c1 && x < r.Nx; x++) vol += r.W.D[row + x]; }
        vol *= (double)T.Cell * T.Cell;
        return _tab.DepthOfArea((float)(vol / _river.Ds[i]));
    }

    private void Activate(int s0, int s1, bool isStatic)
    {
        var r = new Reach { S0 = s0, S1 = s1, Cx0 = s0 * _stride, Cx1 = (s1 + 1) * _stride, IsStatic = isStatic };
        r.Cx1 = Math.Min(r.Cx1, T.Nx);
        float cmin = float.MaxValue, cmax = float.MinValue;
        for (int x = r.Cx0; x < r.Cx1; x++) { cmin = MathF.Min(cmin, T.CentreY[x]); cmax = MathF.Max(cmax, T.CentreY[x]); }
        r.Y0 = Math.Max(0, (int)((cmin - _p.acoplado.banda_2d_m) / T.Cell)); r.Y1 = Math.Min(T.Ny, (int)((cmax + _p.acoplado.banda_2d_m) / T.Cell) + 1);
        r.Nx = r.Cx1 - r.Cx0; r.Ny = r.Y1 - r.Y0;
        var z = new float[(long)r.Nx * r.Ny];
        for (int y = 0; y < r.Ny; y++) Array.Copy(T.Z, (long)(r.Y0 + y) * T.Nx + r.Cx0, z, (long)y * r.Nx, r.Nx);
        r.W = new Water(r.Nx, r.Ny, T.Cell, z, _p.agua, _threads);
        var inlet = new List<int>();
        for (int y = 0; y < r.Ny; y++) if (T.IsChannel(r.Cx0, r.Y0 + y)) inlet.Add(y * r.Nx);
        r.W.SetInlet(inlet);
        r.W.SetOutletColumn(r.Nx - 1);
        var local = new List<int>();
        for (int k = 0; k < _ctl.Length; k++) if (_ctl[k] >= r.Cx0 && _ctl[k] < r.Cx1 - 1) { r.Ctl.Add((k, local.Count)); local.Add(_ctl[k] - r.Cx0); }
        r.W.SetControlColumns(local.ToArray());
        // initial state: each section's 1D volume spread over its channel cells
        for (int i = s0; i <= s1; i++)
        {
            int c0 = i * _stride, c1 = Math.Min(c0 + _stride, T.Nx);
            var chan = new List<long>();
            for (int x = c0; x < c1; x++) for (int y = r.Y0; y < r.Y1; y++) if (T.IsChannel(x, y)) chan.Add((long)(y - r.Y0) * r.Nx + (x - r.Cx0));
            if (chan.Count == 0) continue;
            float d = (float)((double)_river.Area[i] * _river.Ds[i] / (chan.Count * (double)T.Cell * T.Cell));
            foreach (long c in chan) r.W.SetDepth(c, d);
        }
        _reaches.Add(r); Activations++;
    }

    private void Deactivate(Reach r)
    {
        for (int i = r.S0; i <= r.S1; i++)
        {
            int c0 = i * _stride - r.Cx0, c1 = Math.Min(c0 + _stride, r.Nx); double vol = 0;
            for (int y = 0; y < r.Ny; y++) { long row = (long)y * r.Nx; for (int x = c0; x < c1; x++) vol += r.W.D[row + x]; }
            _river.Area[i] = (float)(vol * T.Cell * T.Cell / _river.Ds[i]);
        }
        _reaches.Remove(r); Deactivations++;
    }

    private void UpdateReaches()
    {
        int n = _river.N, buf = _p.acoplado.buffer_secciones;
        var flag = new bool[n];
        for (int i = 0; i < n; i++)
        {
            if (InStatic(i)) { flag[i] = true; continue; }
            var r = ReachAt(i);
            float h = r != null ? EquivalentDepth(r, i) : _river.DepthAt(i);
            float thr = _tab.BankDepth + _threshold - (r != null ? _p.acoplado.histeresis_m : 0f);
            if (h > thr) flag[i] = true;
        }
        var want = new bool[n];
        for (int i = 0; i < n; i++) if (flag[i]) for (int j = Math.Max(0, i - buf); j <= Math.Min(n - 1, i + buf); j++) want[j] = true;
        // sections of a static zone already belong to its permanent reach: dynamic reaches never overlap them
        for (int i = 0; i < n; i++) if (InStatic(i)) want[i] = false;
        // desired intervals
        var intervals = new List<(int a, int b)>();
        for (int i = 0; i < n;) { if (!want[i]) { i++; continue; } int j = i; while (j + 1 < n && want[j + 1]) j++; intervals.Add((i, j)); i = j + 1; }
        // keep reaches that still contain their interval with limited slack; replace the rest
        foreach (var r in _reaches.ToArray())
        {
            bool keep = false;
            foreach (var (a, b) in intervals)
                if (a >= r.S0 && b <= r.S1 && (r.S1 - r.S0) <= (b - a) + 8 * buf + 8) { keep = true; break; }
            if (r.IsStatic) keep = true;
            if (!keep) Deactivate(r);
        }
        foreach (var (a, b) in intervals)
        {
            bool covered = false; foreach (var r in _reaches) if (a >= r.S0 && b <= r.S1) { covered = true; break; }
            if (covered) continue;
            // merge any existing reach overlapping the interval to avoid overlaps
            int s0 = Math.Max(0, a - 2 * buf), s1 = Math.Min(n - 1, b + 2 * buf);
            while (s0 <= s1 && InStatic(s0)) s0++;
            while (s1 >= s0 && InStatic(s1)) s1--;
            foreach (var r in _reaches.ToArray()) if (!r.IsStatic && r.S1 >= s0 && r.S0 <= s1) { s0 = Math.Min(s0, r.S0); s1 = Math.Max(s1, r.S1); Deactivate(r); }
            if (s0 <= s1) Activate(s0, s1, false);
        }
        _reaches.Sort((x, y) => x.S0.CompareTo(y.S0));
    }

    public void Advance(float dt, float q)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        UpdateReaches();
        Array.Clear(_ctlQ);
        float qUp = q; _river.VolumeIn += (double)q * dt; CellsLast = 0;
        int i = 0, n = _river.N;
        while (i < n)
        {
            var r = _reaches.FirstOrDefault(x => x.S0 == i);
            if (r == null)
            {
                qUp = _river.StepSection(i, dt, qUp); _qOut[i] = qUp; i++;
                continue;
            }
            r.W.ResetControl();
            r.W.Advance(dt, qUp);
            double o = r.W.VolumeOut();
            qUp = (float)((o - r.PrevOut) / dt); r.PrevOut = o;
            foreach (var (k, local) in r.Ctl) _ctlQ[k] = r.W.ControlQ(local, dt);
            CellsLast += r.W.CellsProcessedLastTick;
            for (int s = r.S0; s <= r.S1; s++) _qOut[s] = qUp;
            i = r.S1 + 1;
        }
        _river.VolumeOut += (double)qUp * dt;
        for (int k = 0; k < _ctl.Length; k++)
            if (ReachAtColumn(_ctl[k]) == null) _ctlQ[k] = _qOut[Math.Min(_river.N - 1, _ctl[k] / _stride)];
        Ms1D += sw.Elapsed.TotalMilliseconds;
    }

    private Reach? ReachAtColumn(int c) { foreach (var r in _reaches) if (c >= r.Cx0 && c < r.Cx1 - 1) return r; return null; }

    public double QAt(int k, double seconds) => _ctlQ[k];

    public float DepthAt(int x, int y)
    {
        var r = ReachAtColumn(x);
        if (r != null) { int ly = y - r.Y0; return ly >= 0 && ly < r.Ny ? r.W.D[(long)ly * r.Nx + (x - r.Cx0)] : 0f; }
        int i = Math.Min(_river.N - 1, x / _stride);
        float h = _river.DepthAt(i);
        float py = (y + 0.5f) * T.Cell;
        if (MathF.Abs(py - T.CentreY[x]) > _p.fidelidad.banda_inundacion_m) return 0f;
        float above = T.Z[(long)y * T.Nx + x] - T.BedAt((x + 0.5f) * T.Cell);
        return MathF.Max(0f, h - above);
    }

    public double TotalVolume()
    {
        double s = 0;
        for (int i = 0; i < _river.N; i++) if (ReachAt(i) == null) s += (double)_river.Area[i] * _river.Ds[i];
        foreach (var r in _reaches) s += r.W.TotalVolume();
        return s;
    }

    public ulong Hash()
    {
        ulong h = 14695981039346656037UL;
        for (int i = 0; i < _river.N; i++) h = (h ^ BitConverter.SingleToUInt32Bits(_river.Area[i])) * 1099511628211UL;
        foreach (var r in _reaches) h = (h ^ r.W.Hash()) * 1099511628211UL;
        return h;
    }

    public (double vin, double vout) Ledger() => (_river.VolumeIn, _river.VolumeOut);
    public string Info() => $"reaches={_reaches.Count} reach_sections={_reaches.Sum(r => r.S1 - r.S0 + 1)}/{_river.N} cells_2d={CellsLast:N0} activations={Activations} deactivations={Deactivations}";
}
