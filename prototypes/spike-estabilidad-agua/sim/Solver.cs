// SPIKE — NO PARA PRODUCCIÓN / Pregunta: S-7 (ADR-0020) canales de cara y obras hidráulicas en el solver / Fecha: 2026-12-03
// CPU twin of the 2 m integer water (ADR-0001: 0.1 L units, local-inertial faces, donor cap, float32 flow) with face channels
// (ADR-0008 D4: width and bed per face) and the S-7 options:
//  - links d = 0 east, 1 south (orthogonal faces: surface + channel), 2 south-east and 3 south-west (option D: channel only);
//  - per link: width W, absolute bed B, gradient length L (option SC shortens it in a diagonal run) and conduit height H (option C2);
//  - per cell, derived from its links (not state): trench width, bottom, length, conduit roof and Preissmann slot width;
//  - donor cap 1/(4 + diagonal links of the donor) so that no cell goes negative with option D.
// S-7f (2026-12-03): remedies behind CanalWater.Rem (theta diffusion, Courant/Froude limiters, implicit friction, planner options).
// Every float expression is written in the same order as the GLSL kernel (godot/GpuCanal.cs); only cbrt (C#) vs pow (GLSL) differ.
namespace Canales;

public sealed class Geo
{
    public readonly int Nx, Ny, N; public readonly float Dx;
    public readonly float[] Z;
    public readonly float[][] W, B, L, H, K; public readonly bool[][] Free; // [link][cell]; K: local loss coefficient of a conduit (entrance + exit), 0 otherwise
    // S-7e: gate face. Its roof H is the leaf (not inherited by the cells) and K and the free outfall act only while the leaf touches the water
    public readonly bool[][] Gate, GateFace; // GateFace: marks the face as a gate (its record stays extended at any opening)
    public float[] Wc = [], Zc = [], Lc = [], Zr = [], Ws = []; public byte[] Nd = [];
    public bool[] Sink, Inlet;
    public float SlotFrac;
    public int BoostSteps; public readonly Dictionary<int, float> Opening = new(); // S-7f CE: steps left with the reopening boost; last opening per gate face

    public Geo(int nx, int ny, float dx, float[] z)
    {
        Nx = nx; Ny = ny; N = nx * ny; Dx = dx; Z = z;
        W = new float[NL][]; B = new float[NL][]; L = new float[NL][]; H = new float[NL][]; K = new float[NL][]; Free = new bool[NL][]; Gate = new bool[NL][]; GateFace = new bool[NL][];
        for (int d = 0; d < NL; d++) { W[d] = new float[N]; B[d] = new float[N]; L[d] = new float[N]; H[d] = new float[N]; K[d] = new float[N]; Free[d] = new bool[N]; Gate[d] = new bool[N]; GateFace[d] = new bool[N]; Array.Fill(H[d], float.PositiveInfinity); }
        Sink = new bool[N]; Inlet = new bool[N];
    }

    public const int NL = 6; // links: 0 E, 1 S, 2 SE, 3 SW (option D), 4 E2, 5 S2 (option C3: conduit link over the wall cell)
    public int Nb(int i, int d) => d switch { 0 => i + 1, 1 => i + Nx, 2 => i + Nx + 1, 3 => i + Nx - 1, 4 => i + 2, _ => i + 2 * Nx };
    public bool HasNb(int i, int d)
    {
        int x = i % Nx, y = i / Nx;
        return d switch { 0 => x + 1 < Nx, 1 => y + 1 < Ny, 2 => x + 1 < Nx && y + 1 < Ny, 3 => x > 0 && y + 1 < Ny, 4 => x + 2 < Nx, _ => y + 2 < Ny };
    }
    public static float DefaultLength(float dx, int d) => d < 2 ? dx : d < 4 ? dx * MathF.Sqrt(2f) : 2f * dx; // √2: geometric constant

    /// <summary>Sets a channel on link d of cell i (a ChannelEdit). width 0 removes it.</summary>
    public void SetChannel(int i, int d, float width, float bed, float length = 0f, float conduit = float.PositiveInfinity, float loss = 0f)
    {
        W[d][i] = width; B[d][i] = bed; L[d][i] = length > 0 ? length : DefaultLength(Dx, d); H[d][i] = conduit; K[d][i] = loss;
    }

    /// <summary>Per-cell trench derived from the links that touch the cell (the canonical state is the face table).</summary>
    public void Derive()
    {
        Wc = new float[N]; Zc = new float[N]; Lc = new float[N]; Zr = new float[N]; Ws = new float[N]; Nd = new byte[N];
        for (int i = 0; i < N; i++)
        {
            float w = 0, zc = float.PositiveInfinity, sumL = 0, zr = float.PositiveInfinity; int cnt = 0, nd = 0;
            void Take(int owner, int d)
            {
                if (owner < 0 || owner >= N || W[d][owner] <= 0) return;
                w = MathF.Max(w, W[d][owner]); zc = MathF.Min(zc, B[d][owner]); sumL += L[d][owner]; cnt++;
                if (!float.IsPositiveInfinity(H[d][owner]) && !Gate[d][owner]) zr = MathF.Min(zr, B[d][owner] + H[d][owner]);
                if (d >= 2) nd++;
            }
            int x = i % Nx, y = i / Nx;
            Take(i, 0); Take(i, 1); for (int dd = 2; dd < NL; dd++) if (HasNb(i, dd)) Take(i, dd);
            if (x > 1) Take(i - 2, 4);
            if (y > 1) Take(i - 2 * Nx, 5);
            if (x > 0) Take(i - 1, 0);
            if (y > 0) Take(i - Nx, 1);
            if (x > 0 && y > 0) Take(i - Nx - 1, 2);
            if (x + 1 < Nx && y > 0) Take(i - Nx + 1, 3);
            Nd[i] = (byte)nd;
            if (cnt == 0 || zc >= Z[i]) continue; // no trench below this cell's ground
            Wc[i] = w; Zc[i] = zc; Lc[i] = cnt >= 2 ? sumL * 0.5f : sumL; Zr[i] = zr;
            if (zr < Z[i]) Ws[i] = SlotFrac * w;
        }
    }

    public float MinChannelLength()
    {
        float m = Dx;
        for (int d = 0; d < NL; d++) for (int i = 0; i < N; i++) if (W[d][i] > 0) m = MathF.Min(m, L[d][i]);
        return m;
    }
}

/// <summary>S-7f remedies (all off by default = the S-7e core).</summary>
public sealed class Remedies
{
    public float Theta = 1f;      // Rθ: de Almeida theta on the surface flow (1 = off)
    public float ThetaMinH;       // Rθh: theta only on surface faces with flow depth >= this (m; 0 = every wet face)
    public float CourantBeta;     // CL: |q| <= h·max(0, β·L/dt − √(gh)) on every face (0 = off)
    public float FroudeMax;       // CF: |q|/h <= Fr·√(gh) on every face (0 = off)
    public bool ImplicitFriction; // Rf: friction with the new q (root of the quadratic)
    public float PlannerAlphaScale = 1f; // Rα: N1 (surface) with α × this (1/√2 for the 2D limit)
    public bool PlannerVelocity;  // CV: summary carries the max wave speed |q|/h + √(gh) of surface and channel faces
    public bool PlannerEdit;      // CE: N2 × (1 + √2) during R steps after a ChannelEdit that raises an opening
    public override string ToString() => $"theta={Theta} th_h={ThetaMinH} cl={CourantBeta} cf={FroudeMax} fi={ImplicitFriction} pa={PlannerAlphaScale} pv={PlannerVelocity} pe={PlannerEdit}";
    public static Remedies Parse(string? s)
    {
        var r = new Remedies(); if (string.IsNullOrEmpty(s) || s == "none") return r;
        foreach (var kv in s.Split(','))
        {
            var p = kv.Split('='); float v = float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture);
            switch (p[0]) { case "theta": r.Theta = v; break; case "th_h": r.ThetaMinH = v; break; case "cl": r.CourantBeta = v; break; case "cf": r.FroudeMax = v; break; case "fi": r.ImplicitFriction = v != 0; break; case "pa": r.PlannerAlphaScale = v; break; case "pv": r.PlannerVelocity = v != 0; break; case "pe": r.PlannerEdit = v != 0; break; default: throw new ArgumentException(p[0]); }
        }
        return r;
    }
}

public sealed class CanalWater
{
    public static Remedies Rem = new(); // S-7f: set once per process from --rem
    private readonly float[][] _qoOld = new float[2][]; // S-7f Rθ: old surface flows (neighbour faces read them; Qo is written in place)
    public long PondCapHits; public bool[]? PondMask; // S-7f: donor-cap hits whose donor is a pond cell (K4)
    public readonly Queue<float> VsLag = new(), VcLag = new(); // S-7f CV: lagged max wave speeds
    public readonly Geo G; public readonly AguaP P;
    public readonly int[] V; private readonly int[] _vNew;
    public readonly float[][] Qo = new float[2][], Qc = new float[Geo.NL][], Rm = new float[Geo.NL][];
    private readonly int[][] _m = new int[Geo.NL][];
    private readonly float[] _eta;
    private readonly float _uToD, _toUnitsPerM3, _area, _unit;
    public long UnitsIn, UnitsOut, UnitsStart;
    public int Threads = 16;
    public bool PlannerUsesMinLength;
    public float PlannerFloorH; // "con río" load: the deepest water of the map (the river) fixes the step, as in the 4 km map
    public readonly Queue<float> HLag = new();
    // S-7b, option SCp: the summary also carries the deepest channel flow depth (cells with a trench), lagged R steps like h_max;
    // the planner adds the CFL of the shortest channel face with that depth (global here; per tile in the game)
    public bool PlannerChannelAware;
    public readonly Queue<float> HcLag = new();
    private float _minChannelLength = -1f;
    public int LastN; public long Substeps;
    // diagnostics (twin only)
    public float MaxCourantChannel, MaxCourantSurface, MaxCourantSlot; public int MaxCourantChannelAt = -1; public long CapHits, Negatives;
    public int WatchLink = -1, WatchCell = -1; public int SignFlips; private float _lastWatch;
    public List<int> NHistory = new();
    public bool Measuring = true; // Courant and cap diagnostics; the scenarios turn them on after the warm-up (2R steps) too
    public Action<int>? AfterSubstep;

    public CanalWater(Geo g, AguaP p, int[] v0)
    {
        G = g; P = p; int n = g.N; V = (int[])v0.Clone(); _vNew = new int[n]; _eta = new float[n];
        for (int d = 0; d < 2; d++) { Qo[d] = new float[n]; _qoOld[d] = new float[n]; }
        for (int d = 0; d < Geo.NL; d++) { Qc[d] = new float[n]; Rm[d] = new float[n]; _m[d] = new int[n]; }
        _unit = (float)p.UnitM3; _area = g.Dx * g.Dx; _uToD = _unit / _area; _toUnitsPerM3 = 1f / _unit;
        foreach (var x in V) UnitsStart += x;
        // steps 0..R-1 use the summary of the initial state (agua-nucleo §4)
        float h0 = 0f; for (int i = 0; i < g.N; i++) if (V[i] > 0) h0 = MathF.Max(h0, FlowDepth(i, V[i]));
        for (int k = 0; k < p.retardo_r; k++) HLag.Enqueue(h0);
        float hc0 = ChannelDepth();
        for (int k = 0; k < p.retardo_r; k++) HcLag.Enqueue(hc0);
        for (int k = 0; k < p.retardo_r; k++) { VsLag.Enqueue(0f); VcLag.Enqueue(0f); } // still water at start
    }

    /// <summary>Deepest flow depth over the cells with a trench (the summary field of option SCp).</summary>
    public float ChannelDepth()
    {
        float h = 0f; for (int i = 0; i < G.N; i++) if (G.Wc[i] > 0f && V[i] > 0) h = MathF.Max(h, FlowDepth(i, V[i]));
        return h;
    }

    /// <summary>Free surface of cell i (trench, conduit + slot, then the whole cell). Same expression order as the GLSL eta().</summary>
    public float Eta(int i, int v)
    {
        float z = G.Z[i], wc = G.Wc[i];
        if (wc <= 0f) return z + (float)v * _uToD;
        float lc = G.Lc[i], zc = G.Zc[i], zr = G.Zr[i];
        float top = MathF.Min(z, zr);
        float vt = wc * lc * (top - zc) / _unit;
        if ((float)v <= vt) return zc + (float)v * _unit / (wc * lc);
        if (zr < z)
        {
            float ws = G.Ws[i];
            float vs = ws * lc * (z - zr) / _unit;
            if ((float)v - vt <= vs) return zr + ((float)v - vt) * _unit / (ws * lc);
            return z + ((float)v - vt - vs) * _uToD;
        }
        return z + ((float)v - vt) * _uToD;
    }
    public float FlowDepth(int i, int v) => Eta(i, v) - (G.Wc[i] > 0 ? G.Zc[i] : G.Z[i]);
    /// <summary>Water above the cell's own ground (outside the trench/conduit/slot), m³.</summary>
    public double AboveGround(int i) => Math.Max(0.0, Eta(i, V[i]) - G.Z[i]) * _area;

    private float Inertial(float q, float h, float slope, float dt, float kl = 0f, float qAvg = 0f, float theta = 1f)
    {
        float g = P.g, n2 = P.manning_n * P.manning_n;
        // local loss (option C3K): steady state gives the orifice law ΔH = K·v²/(2g); with kl = 0 the term adds exactly 0
        // S-7f Rθ: numerator θ·q + (1 − θ)·avg(neighbours); with θ = 1 the original expression is kept as is
        float num = theta < 1f ? theta * q + (1f - theta) * qAvg - g * h * dt * slope : q - g * h * dt * slope;
        if (Rem.ImplicitFriction)
        {
            // S-7f Rf: q·(1 + a·|q|) = num with the new q: q = 2·num / (1 + √(1 + 4·a·|num|))
            float a = g * dt * n2 / (h * h * MathF.Cbrt(h)) + dt * kl / h;
            return 2f * num / (1f + MathF.Sqrt(1f + 4f * a * MathF.Abs(num)));
        }
        return num / (1f + g * dt * n2 * MathF.Abs(q) / (h * h * MathF.Cbrt(h)) + dt * kl * MathF.Abs(q) / h);
    }

    /// <summary>S-7f CL and CF: limits a face flow by the face Courant (β) or Froude number. Off: returns q unchanged.</summary>
    private float Limit(float q, float h, float l, float dt)
    {
        float c = MathF.Sqrt(P.g * h);
        if (Rem.CourantBeta > 0f) { float lim = h * MathF.Max(0f, Rem.CourantBeta * l / dt - c); q = MathF.Min(MathF.Max(q, -lim), lim); }
        if (Rem.FroudeMax > 0f) { float lim = Rem.FroudeMax * h * c; q = MathF.Min(MathF.Max(q, -lim), lim); }
        return q;
    }

    /// <summary>S-7f Rθ: mean of the old flows of the faces before and after this one in the same direction (own flow at the border).</summary>
    private float NeighbourAvg(int i, int j, int d, float own)
    {
        int x = i % G.Nx, y = i / G.Nx, xj = j % G.Nx, yj = j / G.Nx;
        float qp = d == 0 ? (x > 0 ? _qoOld[0][i - 1] : own) : (y > 0 ? _qoOld[1][i - G.Nx] : own);
        float qn = d == 0 ? (xj + 1 < G.Nx ? _qoOld[0][j] : own) : (yj + 1 < G.Ny ? _qoOld[1][j] : own);
        return 0.5f * (qp + qn);
    }

    /// <summary>Integer move over link d of cell i (positive: i → neighbour). Writes the link state only when commit is true.</summary>
    private int Link(int i, int d, float dt, bool diag)
    {
        int j = G.Nb(i, d);
        float ei = _eta[i], ej = _eta[j]; int vi = V[i], vj = V[j];
        float wch = G.W[d][i], hmin = P.profundidad_min_flujo_m, flux = 0f;
        float qo = d < 2 ? Qo[d][i] : 0f, qc = Qc[d][i], rem = Rm[d][i];
        float ho = 0f, hc = 0f;
        if (d < 2)
        {
            ho = MathF.Max(ei, ej) - MathF.Max(G.Z[i], G.Z[j]);
            if (ho > hmin) { float slope = (ej - ei) / G.Dx; float th = ho >= Rem.ThetaMinH ? Rem.Theta : 1f; qo = Inertial(qo, ho, slope, dt, 0f, th < 1f ? NeighbourAvg(i, j, d, qo) : 0f, th); qo = Limit(qo, ho, G.Dx, dt); flux += qo * (G.Dx - wch); } else { qo = 0f; ho = 0f; }
        }
        if (wch > 0f)
        {
            float hr = MathF.Max(ei, ej) - G.B[d][i];
            hc = MathF.Min(hr, G.H[d][i]);
            if (hc > hmin)
            {
                // S-7e: a gate leaf above the water is an open channel (no loss, no outfall); conduits always count
                bool touch = !G.Gate[d][i] || hr > G.H[d][i];
                // free outfall (option C3KF): neither end of a conduit link counts below the conduit mid-height (head of an orifice)
                float fe = G.Free[d][i] && touch ? G.B[d][i] + 0.5f * hc : float.NegativeInfinity;
                float kk = touch ? G.K[d][i] : 0f;
                float slope = (MathF.Max(ej, fe) - MathF.Max(ei, fe)) / G.L[d][i]; qc = Inertial(qc, hc, slope, dt, kk / (2f * G.L[d][i])); qc = Limit(qc, hc, G.L[d][i], dt); flux += qc * wch;
            }
            else { qc = 0f; hc = 0f; }
        }
        else qc = 0f; // S-7e: ADR-0020 D1, a closed gate (no channel width) drops its channel flow
        int m = 0;
        if (flux != 0f)
        {
            int donor = flux > 0f ? i : j; int donorV = flux > 0f ? vi : vj; int div = 4 + G.Nd[donor];
            float capFlux = (float)donorV * _unit / ((float)div * dt);
            if (MathF.Abs(flux) > capFlux) { float s = capFlux / MathF.Abs(flux); qo *= s; qc *= s; flux *= s; if (diag && Measuring) { Interlocked.Increment(ref CapHits); if (PondMask != null && PondMask[donor]) Interlocked.Increment(ref PondCapHits); } }
            float tot = rem + flux * dt * _toUnitsPerM3;
            m = (int)tot; int capU = donorV / div;
            if (m > capU) { m = capU; rem = 0f; } else if (m < -capU) { m = -capU; rem = 0f; } else rem = tot - (float)m;
        }
        else rem = 0f;
        if (diag && Measuring)
        {
            // Courant with the applied (capped) flow
            if (ho > hmin) Courant(qo, ho, dt, G.Dx, ref MaxCourantSurface);
            if (hc > hmin)
            {
                float before = MaxCourantChannel; Courant(qc, hc, dt, G.L[d][i], ref MaxCourantChannel); SlotCourant(i, j, d, dt);
                if (MaxCourantChannel > before) MaxCourantChannelAt = i * 8 + d; // S-7e: where (cell, link); racy but only a diagnostic
            }
        }
        if (d < 2) Qo[d][i] = qo;
        Qc[d][i] = qc; Rm[d][i] = rem;
        return m;
    }

    private void Courant(float q, float h, float dt, float l, ref float max)
    {
        float c = (MathF.Abs(q) / h + MathF.Sqrt(P.g * h)) * dt / l;
        float cur; do { cur = max; if (c <= cur) return; } while (Interlocked.CompareExchange(ref max, c, cur) != cur);
    }

    /// <summary>Courant of the pressure wave in a Preissmann slot (c = √(g·A/w_s)) when a conduit cell is above its roof.</summary>
    private void SlotCourant(int i, int j, int d, float dt)
    {
        foreach (int c in new[] { i, j })
        {
            if (G.Ws[c] <= 0f || _eta[c] <= G.Zr[c]) continue;
            float a = G.Wc[c] * (G.Zr[c] - G.Zc[c]);
            Courant(0f, a / G.Ws[c], dt, G.L[d][i], ref MaxCourantSlot);
        }
    }

    public int PlanSubsteps()
    {
        float h = MathF.Max(HLag.Dequeue(), PlannerFloorH);
        float hc = HcLag.Dequeue(), vs = VsLag.Dequeue(), vc = VcLag.Dequeue();
        float lmin = PlannerUsesMinLength ? G.MinChannelLength() : G.Dx;
        int n = P.Substeps(lmin, h, Rem.PlannerAlphaScale);
        if (PlannerChannelAware)
        {
            if (_minChannelLength < 0f) _minChannelLength = G.MinChannelLength();
            int n2 = P.Substeps(_minChannelLength, hc);
            // S-7f CE: the edit is CPU state of this step; u <= √(2gΔη) with Δη <= h bounds the face Courant by (1 + √2)·√(gh)
            if (Rem.PlannerEdit && G.BoostSteps > 0) { n2 = (int)MathF.Ceiling(n2 * (1f + MathF.Sqrt(2f))); G.BoostSteps--; }
            n = Math.Max(n, n2);
            if (Rem.PlannerVelocity) n = Math.Max(n, P.SubstepsSpeed(_minChannelLength, vc));
        }
        if (Rem.PlannerVelocity) n = Math.Max(n, P.SubstepsSpeed(G.Dx, vs));
        return n;
    }

    /// <summary>S-7f CV: max wave speed |q|/h + √(gh) over the wet surface faces and the wet channel faces of the current state.</summary>
    private (float s, float c) WaveSpeeds()
    {
        float ms = 0f, mc = 0f, hmin = P.profundidad_min_flujo_m;
        for (int i = 0; i < G.N; i++) _eta[i] = Eta(i, V[i]);
        for (int i = 0; i < G.N; i++)
            for (int d = 0; d < Geo.NL; d++)
            {
                if (!G.HasNb(i, d)) continue; int j = G.Nb(i, d); float ei = _eta[i], ej = _eta[j];
                if (d < 2) { float ho = MathF.Max(ei, ej) - MathF.Max(G.Z[i], G.Z[j]); if (ho > hmin) ms = MathF.Max(ms, MathF.Abs(Qo[d][i]) / ho + MathF.Sqrt(P.g * ho)); }
                if (G.W[d][i] > 0f) { float hc = MathF.Min(MathF.Max(ei, ej) - G.B[d][i], G.H[d][i]); if (hc > hmin) mc = MathF.Max(mc, MathF.Abs(Qc[d][i]) / hc + MathF.Sqrt(P.g * hc)); }
            }
        return (ms, mc);
    }

    /// <summary>One world step with n substeps; units[k] go to the inlet cells at the end of substep k.</summary>
    public void Advance(int n, int[] units, bool diag = true)
    {
        float dt = P.paso_mundo_s / n;
        var po = new ParallelOptions { MaxDegreeOfParallelism = Threads };
        int inletCount = 0; for (int i = 0; i < G.N; i++) if (G.Inlet[i]) inletCount++;
        for (int k = 0; k < n; k++)
        {
            Parallel.For(0, G.Ny, po, y => { for (int x = 0; x < G.Nx; x++) { int i = y * G.Nx + x; _eta[i] = Eta(i, V[i]); } });
            if (Rem.Theta < 1f) { Array.Copy(Qo[0], _qoOld[0], G.N); Array.Copy(Qo[1], _qoOld[1], G.N); }
            Parallel.For(0, G.Ny, po, y =>
            {
                for (int x = 0; x < G.Nx; x++)
                {
                    int i = y * G.Nx + x;
                    for (int d = 0; d < Geo.NL; d++)
                    {
                        if (!G.HasNb(i, d) || (d >= 2 && G.W[d][i] <= 0f)) { _m[d][i] = 0; if (d < 2) Qo[d][i] = 0f; Qc[d][i] = 0f; Rm[d][i] = 0f; continue; }
                        if (V[i] == 0 && V[G.Nb(i, d)] == 0) { _m[d][i] = 0; if (d < 2) Qo[d][i] = 0f; Qc[d][i] = 0f; Rm[d][i] = 0f; continue; }
                        _m[d][i] = Link(i, d, dt, diag);
                    }
                }
            });
            long sunk = 0;
            object lk = new();
            Parallel.For(0, G.Ny, po, () => 0L, (y, _, acc) =>
            {
                for (int x = 0; x < G.Nx; x++)
                {
                    int i = y * G.Nx + x;
                    int val = V[i] - _m[0][i] - _m[1][i] - _m[2][i] - _m[3][i] - _m[4][i] - _m[5][i];
                    if (x > 0) val += _m[0][i - 1];
                    if (y > 0) val += _m[1][i - G.Nx];
                    if (x > 0 && y > 0) val += _m[2][i - G.Nx - 1];
                    if (x + 1 < G.Nx && y > 0) val += _m[3][i - G.Nx + 1];
                    if (x > 1) val += _m[4][i - 2];
                    if (y > 1) val += _m[5][i - 2 * G.Nx];
                    if (G.Sink[i] && val > 0) { acc += val; val = 0; }
                    if (G.Inlet[i]) val += units[k] / inletCount + (InletRank(i) < units[k] % inletCount ? 1 : 0);
                    if (val < 0) Interlocked.Increment(ref Negatives);
                    _vNew[i] = val;
                }
                return acc;
            }, acc => { lock (lk) sunk += acc; });
            Array.Copy(_vNew, V, V.Length);
            UnitsOut += sunk; UnitsIn += units[k];
            if (WatchLink >= 0 && diag)
            {
                float q = Qc[WatchLink][WatchCell];
                if (k > 0 && q * _lastWatch < 0f) SignFlips++;
                _lastWatch = q;
            }
            AfterSubstep?.Invoke(k);
        }
        float hmax = 0f; for (int i = 0; i < G.N; i++) if (V[i] > 0) hmax = MathF.Max(hmax, FlowDepth(i, V[i]));
        HLag.Enqueue(hmax); HcLag.Enqueue(ChannelDepth());
        if (Rem.PlannerVelocity) { var (ws, wc) = WaveSpeeds(); VsLag.Enqueue(ws); VcLag.Enqueue(wc); } else { VsLag.Enqueue(0f); VcLag.Enqueue(0f); } LastN = n; Substeps += n; NHistory.Add(n);
    }

    private int[]? _inletRank;
    private int InletRank(int i)
    {
        if (_inletRank == null) { _inletRank = new int[G.N]; int r = 0; for (int c = 0; c < G.N; c++) if (G.Inlet[c]) _inletRank[c] = r++; }
        return _inletRank[i];
    }

    public int MoveOf(int d, int i) => _m[d][i];
    public long Stored() { long s = 0; foreach (var x in V) s += x; return s; }
    public long Imbalance() => UnitsStart + UnitsIn - UnitsOut - Stored();
    public ulong Hash()
    {
        ulong h = Fnv.Add(Fnv.Seed, V);
        for (int d = 0; d < 2; d++) h = Fnv.Add(h, Qo[d]);
        for (int d = 0; d < Geo.NL; d++) { h = Fnv.Add(h, Qc[d]); h = Fnv.Add(h, Rm[d]); }
        return h;
    }
    /// <summary>Hash of the water only (comparable with the GPU, which keeps its link state in another layout).</summary>
    public ulong HashV() => Fnv.Add(Fnv.Seed, V);

    /// <summary>Units for each substep of a step from a constant inflow (carry in double, deterministic).</summary>
    public static int[] InflowUnits(ref double carry, double q, int n, float worldDt, double unitM3)
    {
        var u = new int[n]; float dt = worldDt / n;
        for (int k = 0; k < n; k++) { carry += q * dt / unitM3; long x = (long)Math.Floor(carry); carry -= x; u[k] = (int)x; }
        return u;
    }
}
