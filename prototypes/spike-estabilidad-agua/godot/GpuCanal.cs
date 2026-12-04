// SPIKE — NO PARA PRODUCCIÓN / Pregunta: S-7 (ADR-0020) canales de cara en el núcleo fusionado de la GPU / Fecha: 2026-12-03
// S-7f (2026-12-04): XL of S-7d (links 2–5 only in tiles with an extended cell in reach) and the remedies theta (de Almeida) and
// CL (face Courant limiter), compiled in from a Remedies object (same expressions as sim/Solver.cs).
// S-7b (2026-12-03): modes 3 (packed by index) and 4 (packed by tile), tile flag (FLAG) with a uniform fast path, bindings 16–19.
// Fused kernel (one dispatch per substep, 16×16 workgroups, every tile dispatched) with face channels. Same arithmetic as the twin
// (sim/Solver.cs) except pow vs cbrt. Each thread owns the links of its cell (E, S and, in sparse mode, SE, SW, E2, S2), shares the
// moves in shared memory and recomputes the incoming links of other tiles from the owner's inputs (same function, same inputs).
// Modes: 0 = no channels (current core), 1 = dense (E and S words + trench word per cell, orthogonal channels only),
//        2 = sparse (index per cell into a channel table with all link types, conduits and losses).
using System.Diagnostics;
using System.Runtime.InteropServices;
using Canales;
using Godot;

namespace SpikeGodot;

public sealed class GpuCanal : IDisposable
{
    public const int CsStride = 44, DynStride = 12; // static: wc zc lc zr ws nd inlet sink + 6 links × (W B L H K F); dyn: qc[6] rem[2..5]
    private const float Big = 3.0e38f;            // stands for +∞ (no roof, no conduit cap) in the GPU tables

    private const string Src = @"#version 450
#define MODE __MODE__
#define FLAG __FLAG__
#define XL __XL__
#define THETA_ON __THON__
#define THETA __THETA__
#define THETA_H __THETAH__
#define CL_ON __CLON__
#define CLB __CLB__
#define EXT 0x20000000u
#define INL 0x08000000u
#define SNK 0x10000000u
layout(local_size_x = 16, local_size_y = 16, local_size_z = 1) in;
layout(set = 0, binding = 16, std430) restrict readonly buffer PR { uvec4 prec[]; };
layout(set = 0, binding = 17, std430) restrict readonly buffer TB { uint tb[]; };
layout(set = 0, binding = 18, std430) restrict readonly buffer D2I { vec2 d2in[]; };
layout(set = 0, binding = 19, std430) restrict writeonly buffer D2O { vec2 d2out[]; };
layout(set = 0, binding = 0, std430) restrict readonly buffer ZB { float z[]; };
layout(set = 0, binding = 1, std430) restrict readonly buffer VI { int vin[]; };
layout(set = 0, binding = 2, std430) restrict writeonly buffer VO { int vout[]; };
layout(set = 0, binding = 3, std430) restrict readonly buffer QI { vec4 qin[]; };
layout(set = 0, binding = 4, std430) restrict writeonly buffer QO { vec4 qout[]; };
layout(set = 0, binding = 5, std430) restrict readonly buffer IX { int idx[]; };
layout(set = 0, binding = 6, std430) restrict readonly buffer CS { float cst[]; };
layout(set = 0, binding = 7, std430) restrict readonly buffer DI { float din[]; };
layout(set = 0, binding = 8, std430) restrict writeonly buffer DO { float dout[]; };
layout(set = 0, binding = 9, std430) restrict readonly buffer SU { int stepUnits[]; };
layout(set = 0, binding = 10, std430) restrict buffer SK { int sinkAcc[]; };
layout(set = 0, binding = 11, std430) restrict readonly buffer DE { uint dE[]; };
layout(set = 0, binding = 12, std430) restrict readonly buffer DS { uint dS[]; };
layout(set = 0, binding = 13, std430) restrict readonly buffer DT { uint dT[]; };
layout(set = 0, binding = 14, std430) restrict readonly buffer QCI { vec2 qcin[]; };
layout(set = 0, binding = 15, std430) restrict writeonly buffer QCO { vec2 qcout[]; };
layout(push_constant, std430) uniform P {
    int nx; int ny; int k; int ntx;
    float dt; float dx; float g; float n2;
    float hmin; float unit; float uToD; float toU;
} p;

const int OX[6] = int[6](1, 0, 1, -1, 2, 0);
const int OY[6] = int[6](0, 1, 1, 1, 0, 2);
shared int sm[6][256];
bool gExt; // S-7f XL: the tile has an extended cell within 2 cells (links 2–5 needed); always true without XL
bool gCh; // this workgroup runs the channel path (uniform per workgroup: tile flag)

// k: S-7 row (modes 2, and 3/4 for extended cells) or -1; r: packed record (modes 3/4) or -1
struct Ch { bool has; int k; int r; float wc; float zc; float lc; float zr; float ws; int nd; bool inlet; bool sink; uvec4 pw; };

void readRow(inout Ch c, int k) {
    int b = k * 44; c.has = true; c.k = k;
    c.wc = cst[b]; c.zc = cst[b + 1]; c.lc = cst[b + 2]; c.zr = cst[b + 3]; c.ws = cst[b + 4]; c.nd = int(cst[b + 5]);
    c.inlet = cst[b + 6] != 0.0; c.sink = cst[b + 7] != 0.0;
}

int recOf(int i, int x, int y) {
#if MODE == 3
    return idx[i];
#elif MODE == 4
    int b = ((y >> 4) * p.ntx + (x >> 4)) * 12;
    int base = int(tb[b]); if (base < 0) return -1;
    int li = ((y & 15) << 4) | (x & 15); int w = li >> 5; uint m = tb[b + 1 + w];
    uint bit = 1u << uint(li & 31); if ((m & bit) == 0u) return -1;
    uint pre = (tb[b + 9 + (w >> 2)] >> uint((w & 3) * 8)) & 0xFFu;
    return base + int(pre) + bitCount(m & (bit - 1u));
#else
    return -1;
#endif
}

Ch getCh(int i, int x, int y) {
    Ch c; c.has = false; c.k = -1; c.r = -1; c.wc = 0.0; c.zc = 0.0; c.lc = 0.0; c.zr = 3.0e38; c.ws = 0.0; c.nd = 0; c.inlet = false; c.sink = false; c.pw = uvec4(0u);
    if (!gCh) return c;
#if MODE == 2
    int k = idx[i];
    if (k >= 0) readRow(c, k);
#elif MODE == 3 || MODE == 4
    int r = recOf(i, x, y);
    if (r >= 0) {
        uvec4 w = prec[r]; c.has = true; c.r = r; c.pw = w;
        if ((w.w & EXT) != 0u) readRow(c, int(w.w & 0x1FFFFFFFu));
        else {
            precise float wc = float(w.x & 0xFFFFu) * 0.01; c.wc = wc;
            if (w.x != 0u) { precise float zc = z[i] - float(w.x >> 16) * 0.0001; c.zc = zc; precise float lc = float((w.w >> 18) & 0x1FFu) * 0.01; c.lc = lc; }
            c.inlet = (w.w & INL) != 0u; c.sink = (w.w & SNK) != 0u;
        }
    }
#elif MODE == 1
    uint t = dT[i];
    c.has = true; c.k = i;
    if (t != 0u) { c.wc = float(t & 0xFFFFu) / 100.0; c.zc = z[i] - float(t >> 16) / 100.0; c.lc = p.dx; }
#endif
    return c;
}

// link parameters W, B, L, H, K, F of link d owned by cell i (j = its neighbour)
void linkP(int i, int j, int d, Ch c, out float W, out float B, out float L, out float H, out float K, out float F) {
    W = 0.0; B = 0.0; L = p.dx; H = 3.0e38; K = 0.0; F = 0.0;
#if MODE == 2 || MODE == 3 || MODE == 4
    if (c.k >= 0) { int b = c.k * 44 + 8 + d * 6; W = cst[b]; B = cst[b + 1]; L = cst[b + 2]; H = cst[b + 3]; K = cst[b + 4]; F = cst[b + 5]; }
#endif
#if MODE == 3 || MODE == 4
    else if (c.r >= 0 && d < 2) {
        uint w = d == 0 ? c.pw.y : c.pw.z;
        if (w != 0u) {
            precise float ww = float(w & 0xFFFFu) * 0.01; W = ww;
            precise float bb = max(z[i], z[j]) - float(w >> 16) * 0.0001; B = bb;
            precise float ll = float((c.pw.w >> uint(d * 9)) & 0x1FFu) * 0.01; L = ll;
        }
    }
#elif MODE == 1
    if (d < 2) { uint w = d == 0 ? dE[i] : dS[i]; if (w != 0u) { W = float(w & 0xFFFFu) / 100.0; B = max(z[i], z[j]) - float(w >> 16) / 100.0; } }
#endif
}

float eta(int i, int v, Ch c) {
    precise float zi = z[i];
    if (c.wc <= 0.0) return zi + float(v) * p.uToD;
    precise float top = min(zi, c.zr);
    precise float vt = c.wc * c.lc * (top - c.zc) / p.unit;
    if (float(v) <= vt) return c.zc + float(v) * p.unit / (c.wc * c.lc);
    if (c.zr < zi) {
        precise float vs = c.ws * c.lc * (zi - c.zr) / p.unit;
        if (float(v) - vt <= vs) return c.zr + (float(v) - vt) * p.unit / (c.ws * c.lc);
        return zi + (float(v) - vt - vs) * p.uToD;
    }
    return zi + (float(v) - vt) * p.uToD;
}

// surf: surface face (theta applies there only; the channel is a 1D chain, as in the twin)
float inertial(float q, float h, float slope, float kl, float qa, bool surf) {
#if THETA_ON == 1
    precise float num = surf && h >= THETA_H ? THETA * q + (1.0 - THETA) * qa - p.g * h * p.dt * slope : q - p.g * h * p.dt * slope;
#else
    precise float num = q - p.g * h * p.dt * slope;
#endif
    precise float den = 1.0 + p.g * p.dt * p.n2 * abs(q) / (h * h * pow(h, 1.0 / 3.0)) + p.dt * kl * abs(q) / h;
    return num / den;
}

// S-7f CL: |q| <= h·max(0, β·L/dt − √(gh))
float limitQ(float q, float h, float l) {
#if CL_ON == 1
    precise float c = sqrt(p.g * h);
    precise float lim = h * max(0.0, CLB * l / p.dt - c);
    q = min(max(q, -lim), lim);
#endif
    return q;
}

// S-7f theta: mean of the old flows of the faces before and after face (i → j) in direction d (own flow at the border)
float qavg(int i, int j, int x, int y, int d, float own) {
    float qp; float qn;
    if (d == 0) { qp = x > 0 ? qin[i - 1].x : own; qn = x + 2 < p.nx ? qin[j].x : own; }
    else { qp = y > 0 ? qin[i - p.nx].z : own; qn = y + 2 < p.ny ? qin[j].z : own; }
    return 0.5 * (qp + qn);
}

int link(int i, int j, int d, Ch ci, Ch cj, float ei, float ej, int vi, int vj, inout float qo, inout float qc, inout float rem, float qa) {
    float W, B, L, H, K; float F;
    linkP(i, j, d, ci, W, B, L, H, K, F);
    precise float flux = 0.0;
    if (d < 2) {
        precise float ho = max(ei, ej) - max(z[i], z[j]);
        if (ho > p.hmin) { precise float slope = (ej - ei) / p.dx; qo = limitQ(inertial(qo, ho, slope, 0.0, qa, true), ho, p.dx); flux += qo * (p.dx - W); } else qo = 0.0;
    }
    if (W > 0.0) {
        precise float hr = max(ei, ej) - B;
        precise float hc = min(hr, H);
        if (hc > p.hmin) {
            bool touch = F < 1.5 || hr > H; // S-7e: a gate leaf above the water is an open channel
            precise float fe = (F != 0.0 && touch) ? B + 0.5 * hc : -3.0e38;
            precise float kk = touch ? K : 0.0;
            precise float slope = (max(ej, fe) - max(ei, fe)) / L;
            qc = limitQ(inertial(qc, hc, slope, kk / (2.0 * L), 0.0, false), hc, L); flux += qc * W;
        } else qc = 0.0;
    } else qc = 0.0; // S-7e: ADR-0020 D1
    int m = 0;
    if (flux != 0.0) {
        bool pos = flux > 0.0;
        int donorV = pos ? vi : vj; int dv = 4 + (pos ? ci.nd : cj.nd);
        precise float capFlux = float(donorV) * p.unit / (float(dv) * p.dt);
        if (abs(flux) > capFlux) { precise float s = capFlux / abs(flux); qo *= s; qc *= s; flux *= s; }
        precise float tot = rem + flux * p.dt * p.toU;
        m = int(tot); int capU = donorV / dv;
        if (m > capU) { m = capU; rem = 0.0; } else if (m < -capU) { m = -capU; rem = 0.0; } else rem = tot - float(m);
    } else rem = 0.0;
    return m;
}

bool linkExists(int x, int y, int d, Ch c, int i) {
    int xx = x + OX[d], yy = y + OY[d];
    if (xx < 0 || xx >= p.nx || yy >= p.ny) return false;
    if (d < 2) return true;
#if MODE == 2 || MODE == 3 || MODE == 4
    return c.k >= 0 && cst[c.k * 44 + 8 + d * 6] > 0.0;
#else
    return false;
#endif
}

// dynamic state of the links of a cell: qc[0..5], rem[2..5] (rem of E and S live in qin)
void loadDyn(Ch c, int i, inout float dy[10]) {
    for (int t = 0; t < 10; t++) dy[t] = 0.0;
#if MODE == 2 || MODE == 3 || MODE == 4
    if (c.k >= 0) { int b = c.k * 12; for (int t = 0; t < 10; t++) dy[t] = din[b + t]; }
#endif
#if MODE == 3 || MODE == 4
    else if (c.r >= 0) { vec2 q = d2in[c.r]; dy[0] = q.x; dy[1] = q.y; }
#elif MODE == 1
    vec2 q = qcin[i]; dy[0] = q.x; dy[1] = q.y;
#endif
}

void main() {
    int lx = int(gl_LocalInvocationID.x), ly = int(gl_LocalInvocationID.y), li = ly * 16 + lx;
    int x = int(gl_GlobalInvocationID.x), y = int(gl_GlobalInvocationID.y);
    int wg = int(gl_WorkGroupID.y) * p.ntx + int(gl_WorkGroupID.x);
#if MODE == 0
    gCh = false;
#elif MODE == 4
    uint fl = tb[wg * 12 + 11]; gCh = fl != 0u;
#elif FLAG == 1
    gCh = tb[wg] != 0u;
#else
    gCh = true;
#endif
    gExt = true;
#if MODE == 4 && XL == 1
    gExt = (fl & 2u) != 0u;
#endif
    int nl = gCh && gExt ? 6 : 2;
    bool inside = x < p.nx && y < p.ny;
    int i = y * p.nx + x;
    int mo[6] = int[6](0, 0, 0, 0, 0, 0);
    Ch ci; int vi = 0; float ei = 0.0;
    if (inside) {
        ci = getCh(i, x, y); vi = vin[i]; ei = eta(i, vi, ci);
        vec4 qs = qin[i];
        float dy[10]; loadDyn(ci, i, dy);
        for (int d = 0; d < nl; d++) {
            if (!linkExists(x, y, d, ci, i)) { if (d == 0) { qs.x = 0.0; qs.y = 0.0; } if (d == 1) { qs.z = 0.0; qs.w = 0.0; } continue; }
            int j = (y + OY[d]) * p.nx + x + OX[d];
            Ch cj = getCh(j, x + OX[d], y + OY[d]); int vj = vin[j]; float ej = eta(j, vj, cj);
            float qo = d == 0 ? qs.x : (d == 1 ? qs.z : 0.0);
            float rem = d == 0 ? qs.y : (d == 1 ? qs.w : dy[4 + d]);
            float qc = dy[d];
            float qa = 0.0;
#if THETA_ON == 1
            if (d < 2) qa = qavg(i, j, x, y, d, qo);
#endif
            mo[d] = link(i, j, d, ci, cj, ei, ej, vi, vj, qo, qc, rem, qa);
            if (d == 0) { qs.x = qo; qs.y = rem; } else if (d == 1) { qs.z = qo; qs.w = rem; } else dy[4 + d] = rem;
            dy[d] = qc;
        }
        qout[i] = qs;
#if MODE == 2 || MODE == 3 || MODE == 4
        if (ci.k >= 0) { int b = ci.k * 12; for (int t = 0; t < 10; t++) dout[b + t] = dy[t]; }
#endif
#if MODE == 3 || MODE == 4
        else if (ci.r >= 0) d2out[ci.r] = vec2(dy[0], dy[1]);
#elif MODE == 1
        qcout[i] = vec2(dy[0], dy[1]);
#endif
    }
    for (int d = 0; d < 6; d++) sm[d][li] = mo[d];
    barrier();
    if (inside) {
        int val = vi - mo[0] - mo[1] - mo[2] - mo[3] - mo[4] - mo[5];
        for (int d = 0; d < nl; d++) {
            int sx = x - OX[d], sy = y - OY[d];
            if (sx < 0 || sx >= p.nx || sy < 0) continue;
            int lsx = lx - OX[d], lsy = ly - OY[d];
            if (lsx >= 0 && lsx < 16 && lsy >= 0 && lsy < 16) { val += sm[d][lsy * 16 + lsx]; continue; }
            int si = sy * p.nx + sx; Ch cs = getCh(si, sx, sy);
            if (!linkExists(sx, sy, d, cs, si)) continue;
            int vs = vin[si]; float es = eta(si, vs, cs);
            vec4 q4 = qin[si]; float dy2[10]; loadDyn(cs, si, dy2);
            float qo = d == 0 ? q4.x : (d == 1 ? q4.z : 0.0);
            float rem = d == 0 ? q4.y : (d == 1 ? q4.w : dy2[4 + d]);
            float qc = dy2[d];
            float qa = 0.0;
#if THETA_ON == 1
            if (d < 2) qa = qavg(si, i, sx, sy, d, qo);
#endif
            val += link(si, i, d, cs, ci, es, ei, vs, vi, qo, qc, rem, qa);
        }
        if (ci.sink && val > 0) { atomicAdd(sinkAcc[0], val); val = 0; }
        if (ci.inlet) val += stepUnits[p.k];
        vout[i] = val;
    }
}";

    // apply_sources of contract B/BT: one invocation walks the canonical list (small) in order; exact integers (64-bit products by hand)
    private const string ApplySrc = @"#version 450
layout(local_size_x = 1, local_size_y = 1, local_size_z = 1) in;
layout(set = 0, binding = 0, std430) restrict buffer VB { int v[]; };
layout(set = 0, binding = 1, std430) restrict readonly buffer EB { uvec4 e[]; };   // cell, amount, kind, dest
layout(set = 0, binding = 2, std430) restrict buffer SB { uint served[]; };
layout(push_constant, std430) uniform P { int count; int transfers; int pad0; int pad1; } p;
// floor(a·b / c) with a·b < 2^64 and the result < 2^32: schoolbook division of the 64-bit product
uint mulDiv(uint a, uint b, uint c) {
    uint hi, lo; umulExtended(a, b, hi, lo);
    uint q = 0u; uint r = 0u;
    for (int bit = 63; bit >= 0; bit--) {
        uint top = r >> 31;
        r = (r << 1) | ((bit >= 32 ? (hi >> (bit - 32)) : (lo >> bit)) & 1u);
        if (top != 0u || r >= c) { r -= c; if (bit < 32) q |= (1u << bit); }
    }
    return q;
}
void main() {
    int i = 0;
    while (i < p.count && e[i].z != 1u) {
        int j = i; uint total = 0u; uint cell = e[i].x;
        while (j < p.count && e[j].z != 1u && e[j].x == cell) { total += e[j].y; j++; }
        uint have = uint(max(v[cell], 0));
        uint s = min(total, have); uint given = 0u;
        for (int k = i; k < j; k++) { uint sv = mulDiv(e[k].y, s, total); served[k] = sv; given += sv; }
        uint left = s - given;
        for (int k = i; k < j && left > 0u; k++) { served[k] += 1u; left--; }
        v[cell] -= int(s);
        i = j;
    }
    for (int k = 0; k < p.count; k++) {
        if (e[k].z == 1u) { v[e[k].x] += int(e[k].y); served[k] = 0u; }
        else if (e[k].z == 2u && p.transfers != 0) v[e[k].w] += int(served[k]);
    }
}";

    private readonly RenderingDevice _rd;
    private readonly Rid[] _b = new Rid[20];
    private readonly Rid _sh, _pipe, _set0, _set1;
    private readonly Geo _g; private readonly AguaP _p; private readonly int _mode; private readonly int _nCh; private readonly bool _flag;
    private readonly byte[] _push = new byte[48];
    private readonly int _maxSub;
    public long UnitsIn, UnitsOut, UnitsStart;
    public string Device => _rd.GetDeviceName();
    public int Channels => _nCh;
    public long ChannelBytes { get; }
    public int MarkedTiles { get; }
    public int ExtendedCells { get; }

    /// <summary>mode: 0 none, 1 dense, 2 S-7 sparse, 3 packed by index, 4 packed by tile (always flagged); flag: tile flag (modes 2, 3).</summary>
    /// <summary>S-7f: xl = option XL of S-7d (mode 4); rem = the remedies compiled in (null: CanalWater.Rem, the twin's).</summary>
    public GpuCanal(RenderingDevice rd, Geo g, AguaP p, int mode, int[] v0, bool flag = false, int maxSub = 4096, bool xl = false, Remedies? rem = null)
    {
        _rd = rd; _g = g; _p = p; _mode = mode; _maxSub = maxSub; _flag = flag || mode == 4; int n = g.N;
        if (xl && mode != 4) throw new ArgumentException("XL is for mode 4");
        rem ??= CanalWater.Rem; var ic = System.Globalization.CultureInfo.InvariantCulture;
        _sh = Compile(_rd, Src.Replace("__MODE__", mode.ToString()).Replace("__FLAG__", _flag ? "1" : "0").Replace("__XL__", xl ? "1" : "0")
            .Replace("__THON__", rem.Theta < 1f ? "1" : "0").Replace("__THETA__", rem.Theta.ToString("0.0######", ic)).Replace("__THETAH__", rem.ThetaMinH.ToString("0.0######", ic))
            .Replace("__CLON__", rem.CourantBeta > 0f ? "1" : "0").Replace("__CLB__", rem.CourantBeta.ToString("0.0######", ic)));
        _pipe = _rd.ComputePipelineCreate(_sh);
        _b[0] = Buf(Bytes(g.Z)); _b[1] = Buf(Bytes(v0)); _b[2] = Buf(Bytes(v0));
        _b[3] = Buf(new byte[(long)n * 16]); _b[4] = Buf(new byte[(long)n * 16]);
        var (idx, cst, nCh) = Sparse(g); _nCh = nCh;
        int tiles = ((g.Nx + 15) / 16) * ((g.Ny + 15) / 16);
        var flags = Packing.TileFlags(g, out int marked); MarkedTiles = marked;
        var (pidx, prec, _, ext) = Packing.ByIndex(g); ExtendedCells = ext;
        bool packed = mode == 3 || mode == 4;
        // S-7 rows: whole table in mode 2; in the packed modes only needed by extended cells (the table stays row-indexed here;
        // the memory count below charges only the extended rows)
        bool needRows = mode == 2 || (packed && ext > 0);
        _b[5] = Buf(mode == 2 || mode == 3 ? Bytes(mode == 2 ? idx : pidx) : new byte[4]);
        _b[6] = Buf(needRows && nCh > 0 ? Bytes(cst) : new byte[4 * CsStride]);
        int dynRows = needRows ? Math.Max(1, nCh) : 1;
        _b[7] = Buf(new byte[dynRows * DynStride * 4]); _b[8] = Buf(new byte[dynRows * DynStride * 4]);
        _b[9] = Buf(new byte[maxSub * 4]); _b[10] = Buf(new byte[4]);
        if (mode == 1)
        {
            var (de, ds, dt) = Dense(g);
            _b[11] = Buf(Bytes(de)); _b[12] = Buf(Bytes(ds)); _b[13] = Buf(Bytes(dt));
            _b[14] = Buf(new byte[(long)n * 8]); _b[15] = Buf(new byte[(long)n * 8]);
            ChannelBytes = (long)n * 4 * 3 + (long)n * 8 * 2;
        }
        else
        {
            for (int k = 11; k <= 15; k++) _b[k] = Buf(new byte[16]);
            long rows = (long)(CsStride + 2 * DynStride) * 4;
            ChannelBytes = mode == 2 ? (long)n * 4 + nCh * rows : 0;
            if (mode == 3) ChannelBytes = (long)n * 4 + (long)nCh * (16 + 2 * 8) + ext * rows;
            if (mode == 4) ChannelBytes = (long)tiles * Packing.TileWords * 4 + (long)nCh * (16 + 2 * 8) + ext * rows;
            if (_flag && mode != 4) ChannelBytes += tiles * 4L;
        }
        uint[] tb = mode == 4 ? Packing.ByTile(g, flags).tiles : flags;
        if (xl) foreach (int t in ExtTiles(g)) if (tb[t * Packing.TileWords + 11] != 0) tb[t * Packing.TileWords + 11] |= 2u; // bit 1: extended in reach
        _recByTile = mode == 4;
        _b[16] = Buf(packed && nCh > 0 ? Bytes(mode == 4 ? Packing.ByTile(g, flags).rec : prec) : new byte[16]);
        _b[17] = Buf(Bytes(tb));
        _b[18] = Buf(new byte[Math.Max(1, packed ? nCh : 1) * 8]); _b[19] = Buf(new byte[Math.Max(1, packed ? nCh : 1) * 8]);
        _set0 = Set(false); _set1 = Set(true);
        foreach (var x in v0) UnitsStart += x;
    }
    private readonly bool _recByTile;

    /// <summary>S-7d XL: tiles with an extended cell (diagonal, conduit, roof…) within 2 cells keep links 2–5 (same dilation as the flag).</summary>
    private static IEnumerable<int> ExtTiles(Geo g)
    {
        int ntx = (g.Nx + 15) / 16; var set = new HashSet<int>();
        for (int i = 0; i < g.N; i++)
        {
            if (!Packing.HasRecord(g, i) || !Packing.IsExtended(g, i)) continue;
            int x = i % g.Nx, y = i / g.Nx;
            for (int oy = -2; oy <= 2; oy += 2) for (int ox = -2; ox <= 2; ox += 2)
                set.Add((Math.Clamp(y + oy, 0, g.Ny - 1) / 16) * ntx + Math.Clamp(x + ox, 0, g.Nx - 1) / 16);
        }
        return set;
    }

    public static Rid Compile(RenderingDevice rd, string src)
    {
        var s = new RDShaderSource { Language = RenderingDevice.ShaderLanguage.Glsl, SourceCompute = src };
        var spirv = rd.ShaderCompileSpirVFromSource(s);
        if (!string.IsNullOrEmpty(spirv.CompileErrorCompute)) throw new InvalidOperationException(spirv.CompileErrorCompute);
        return rd.ShaderCreateFromSpirV(spirv);
    }
    private Rid Buf(byte[] data) => _rd.StorageBufferCreate((uint)data.Length, data);
    public static byte[] Bytes<T>(T[] a) where T : struct => MemoryMarshal.AsBytes<T>(a).ToArray();

    private Rid Set(bool swapped)
    {
        var u = new Godot.Collections.Array<RDUniform>();
        for (int b = 0; b < _b.Length; b++)
        {
            int src = b;
            if (swapped) src = b switch { 1 => 2, 2 => 1, 3 => 4, 4 => 3, 7 => 8, 8 => 7, 14 => 15, 15 => 14, 18 => 19, 19 => 18, _ => b };
            var ru = new RDUniform { UniformType = RenderingDevice.UniformType.StorageBuffer, Binding = b }; ru.AddId(_b[src]); u.Add(ru);
        }
        return _rd.UniformSetCreate(u, _sh, 0);
    }

    /// <summary>Channel table from the twin's geometry: every cell with a trench, an own link, an inlet or a sink.</summary>
    public static (int[] idx, float[] cst, int n) Sparse(Geo g)
    {
        var idx = new int[g.N]; Array.Fill(idx, -1); var rows = new List<float>(); int n = 0;
        for (int i = 0; i < g.N; i++)
        {
            bool own = false; for (int d = 0; d < Geo.NL; d++) own |= g.W[d][i] > 0;
            if (!(own || g.Wc[i] > 0 || g.Inlet[i] || g.Sink[i] || g.Nd[i] > 0)) continue;
            idx[i] = n++;
            rows.AddRange(new[] { g.Wc[i], g.Zc[i], g.Lc[i], float.IsPositiveInfinity(g.Zr[i]) ? Big : g.Zr[i], g.Ws[i], g.Nd[i], g.Inlet[i] ? 1f : 0f, g.Sink[i] ? 1f : 0f });
            for (int d = 0; d < Geo.NL; d++)
                rows.AddRange(new[] { g.W[d][i], g.B[d][i], g.L[d][i] > 0 ? g.L[d][i] : Geo.DefaultLength(g.Dx, d), float.IsPositiveInfinity(g.H[d][i]) ? Big : g.H[d][i], g.K[d][i], g.Gate[d][i] ? 2f : g.Free[d][i] ? 1f : 0f }); // S-7e: 2 = gate
        }
        return (idx, rows.ToArray(), n);
    }

    /// <summary>Dense words (cost bench): E and S as width cm | depth cm below the face (max of the two cells), trench as width | depth.</summary>
    private static (uint[], uint[], uint[]) Dense(Geo g)
    {
        var de = new uint[g.N]; var ds = new uint[g.N]; var dt = new uint[g.N];
        for (int i = 0; i < g.N; i++)
        {
            for (int d = 0; d < 2; d++)
            {
                if (g.W[d][i] <= 0) continue; int j = g.Nb(i, d);
                uint w = (uint)MathF.Round(g.W[d][i] * 100) | ((uint)MathF.Round((MathF.Max(g.Z[i], g.Z[j]) - g.B[d][i]) * 100) << 16);
                if (d == 0) de[i] = w; else ds[i] = w;
            }
            if (g.Wc[i] > 0) dt[i] = (uint)MathF.Round(g.Wc[i] * 100) | ((uint)MathF.Round((g.Z[i] - g.Zc[i]) * 100) << 16);
        }
        return (de, ds, dt);
    }

    /// <summary>ChannelEdits: re-upload the static channel table (same cells, new widths) — used by the gate.</summary>
    public void UploadChannels()
    {
        var (idx, cst, n) = Sparse(_g);
        if (n != _nCh) throw new InvalidOperationException("channel cell set changed");
        if (_mode == 2 || ExtendedCells > 0) _rd.BufferUpdate(_b[6], 0, (uint)(cst.Length * 4), Bytes(cst));
        if (_mode == 3 || _mode == 4)
        {
            var flags = Packing.TileFlags(_g, out _);
            var (pidx, prec, _, ext) = Packing.ByIndex(_g);
            if (ext != ExtendedCells) throw new InvalidOperationException("extended set changed");
            var rec = _recByTile ? Packing.ByTile(_g, flags).rec : prec;
            _rd.BufferUpdate(_b[16], 0, (uint)(rec.Length * 4), Bytes(rec));
        }
    }

    private int _parity;
    private void Push(float dt, int k)
    {
        var s = new Span<byte>(_push);
        float unit = (float)_p.UnitM3, area = _g.Dx * _g.Dx;
        BitConverter.TryWriteBytes(s[0..], _g.Nx); BitConverter.TryWriteBytes(s[4..], _g.Ny); BitConverter.TryWriteBytes(s[8..], k); BitConverter.TryWriteBytes(s[12..], (_g.Nx + 15) / 16);
        BitConverter.TryWriteBytes(s[16..], dt); BitConverter.TryWriteBytes(s[20..], _g.Dx); BitConverter.TryWriteBytes(s[24..], _p.g); BitConverter.TryWriteBytes(s[28..], _p.manning_n * _p.manning_n);
        BitConverter.TryWriteBytes(s[32..], _p.profundidad_min_flujo_m); BitConverter.TryWriteBytes(s[36..], unit); BitConverter.TryWriteBytes(s[40..], unit / area); BitConverter.TryWriteBytes(s[44..], 1f / unit);
    }

    /// <summary>One world step with n substeps; split > 0 submits the substeps in chunks of that size (frame split, ADR-0001 D6).</summary>
    public void Step(int n, int[] units, int split = 0)
    {
        float dt = _p.paso_mundo_s / n;
        _rd.BufferUpdate(_b[9], 0, (uint)(n * 4), Bytes(units));
        foreach (var u in units) UnitsIn += u;
        uint gx = (uint)((_g.Nx + 15) / 16), gy = (uint)((_g.Ny + 15) / 16);
        int chunk = split > 0 ? split : n;
        for (int k0 = 0; k0 < n; k0 += chunk)
        {
            long cl = _rd.ComputeListBegin();
            for (int k = k0; k < Math.Min(n, k0 + chunk); k++)
            {
                Push(dt, k);
                _rd.ComputeListBindComputePipeline(cl, _pipe); _rd.ComputeListBindUniformSet(cl, _parity == 0 ? _set0 : _set1, 0);
                _rd.ComputeListSetPushConstant(cl, _push, (uint)_push.Length); _rd.ComputeListDispatch(cl, gx, gy, 1); _rd.ComputeListAddBarrier(cl);
                _parity ^= 1;
            }
            _rd.ComputeListEnd(); _rd.Submit(); _rd.Sync();
        }
        var sk = _rd.BufferGetData(_b[10]); UnitsOut += BitConverter.ToInt32(sk, 0); _rd.BufferClear(_b[10], 0, 4);
    }

    /// <summary>Cost bench: count substeps of a fixed dt in one compute list; returns ms per substep (submit + sync, amortised).</summary>
    public double Time(float dt, int count)
    {
        uint gx = (uint)((_g.Nx + 15) / 16), gy = (uint)((_g.Ny + 15) / 16);
        var sw = Stopwatch.StartNew();
        long cl = _rd.ComputeListBegin();
        for (int k = 0; k < count; k++)
        {
            Push(dt, 0);
            _rd.ComputeListBindComputePipeline(cl, _pipe); _rd.ComputeListBindUniformSet(cl, _parity == 0 ? _set0 : _set1, 0);
            _rd.ComputeListSetPushConstant(cl, _push, (uint)_push.Length); _rd.ComputeListDispatch(cl, gx, gy, 1); _rd.ComputeListAddBarrier(cl);
            _parity ^= 1;
        }
        _rd.ComputeListEnd(); _rd.Submit(); _rd.Sync();
        return sw.Elapsed.TotalMilliseconds / count;
    }

    public int[] ReadV() { var b = _rd.BufferGetData(_b[_parity == 0 ? 1 : 2]); var v = new int[b.Length / 4]; Buffer.BlockCopy(b, 0, v, 0, b.Length); return v; }
    public long Imbalance() { long s = 0; foreach (var x in ReadV()) s += x; return UnitsStart + UnitsIn - UnitsOut - s; }

    public void Dispose()
    {
        foreach (var r in new[] { _set0, _set1, _pipe, _sh }) if (r.IsValid) _rd.FreeRid(r);
        foreach (var b in _b) if (b.IsValid) _rd.FreeRid(b);
    }

    // ------------------------------------------------------------------ apply_sources (contract B/BT)
    // Parallel variant: pass 1, one thread per cell segment of the canonical list (segments start where the cell changes; the
    // simulation already sorts, so it sends the starts); pass 2, one thread per entry adds inflows and transfers with atomicAdd
    // (integer sums commute: same result as the serial walk and the twin).
    private const string ApplyParHead = @"#version 450
layout(local_size_x = 64, local_size_y = 1, local_size_z = 1) in;
layout(set = 0, binding = 0, std430) restrict buffer VB { int v[]; };
layout(set = 0, binding = 1, std430) restrict readonly buffer EB { uvec4 e[]; };
layout(set = 0, binding = 2, std430) restrict buffer SB { uint served[]; };
layout(set = 0, binding = 3, std430) restrict readonly buffer GB { uint seg[]; }; // segment starts, plus the end of the extractions
layout(push_constant, std430) uniform P { int count; int transfers; int segs; int pad1; } p;
uint mulDiv(uint a, uint b, uint c) {
    uint hi, lo; umulExtended(a, b, hi, lo);
    uint q = 0u; uint r = 0u;
    for (int bit = 63; bit >= 0; bit--) {
        uint top = r >> 31;
        r = (r << 1) | ((bit >= 32 ? (hi >> (bit - 32)) : (lo >> bit)) & 1u);
        if (top != 0u || r >= c) { r -= c; if (bit < 32) q |= (1u << bit); }
    }
    return q;
}
";
    private const string ApplySegSrc = ApplyParHead + @"
void main() {
    int s0 = int(gl_GlobalInvocationID.x);
    if (s0 >= p.segs) return;
    int i = int(seg[s0]), j = int(seg[s0 + 1]); uint cell = e[i].x; uint total = 0u;
    for (int k = i; k < j; k++) total += e[k].y;
    uint s = min(total, uint(max(v[cell], 0))); uint given = 0u;
    for (int k = i; k < j; k++) { uint sv = mulDiv(e[k].y, s, total); served[k] = sv; given += sv; }
    uint left = s - given;
    for (int k = i; k < j && left > 0u; k++) { served[k] += 1u; left--; }
    v[cell] -= int(s);
}";
    private const string ApplyAddSrc = ApplyParHead + @"
void main() {
    int k = int(gl_GlobalInvocationID.x);
    if (k >= p.count) return;
    if (e[k].z == 1u) { atomicAdd(v[e[k].x], int(e[k].y)); served[k] = 0u; }
    else if (e[k].z == 2u && p.transfers != 0) atomicAdd(v[e[k].w], int(served[k]));
}";

    public sealed class Apply : IDisposable
    {
        private readonly RenderingDevice _rd; private readonly Rid _sh, _pipe, _shS, _pS, _shA, _pA; private Rid _v, _e, _s, _g, _set, _setS, _setA; private int _cap;
        public Apply(RenderingDevice rd, int[] v0, int capacity)
        {
            _rd = rd; _sh = Compile(rd, ApplySrc); _pipe = rd.ComputePipelineCreate(_sh); _cap = capacity;
            _shS = Compile(rd, ApplySegSrc); _pS = rd.ComputePipelineCreate(_shS); _shA = Compile(rd, ApplyAddSrc); _pA = rd.ComputePipelineCreate(_shA);
            _v = rd.StorageBufferCreate((uint)(v0.Length * 4), Bytes(v0)); _e = rd.StorageBufferCreate((uint)(capacity * 16), new byte[capacity * 16]); _s = rd.StorageBufferCreate((uint)(capacity * 4), new byte[capacity * 4]);
            _g = rd.StorageBufferCreate((uint)((capacity + 1) * 4), new byte[(capacity + 1) * 4]);
            _set = MakeSet(_sh, false); _setS = MakeSet(_shS, true); _setA = MakeSet(_shA, true);
        }
        private Rid MakeSet(Rid sh, bool withSeg)
        {
            var u = new Godot.Collections.Array<RDUniform>();
            var list = new List<(int, Rid)> { (0, _v), (1, _e), (2, _s) }; if (withSeg) list.Add((3, _g));
            foreach (var (b, rid) in list) { var ru = new RDUniform { UniformType = RenderingDevice.UniformType.StorageBuffer, Binding = b }; ru.AddId(rid); u.Add(ru); }
            return _rd.UniformSetCreate(u, sh, 0);
        }
        /// <summary>Uploads the canonical list, runs the kernel (serial or parallel); returns the wall time (ms) of submit + sync.</summary>
        public double Run(Entry[] list, bool transfers, bool parallel = false)
        {
            if (list.Length > _cap) throw new InvalidOperationException("list over capacity");
            var data = new uint[list.Length * 4];
            for (int k = 0; k < list.Length; k++) { data[4 * k] = (uint)list[k].Cell; data[4 * k + 1] = (uint)list[k].Amount; data[4 * k + 2] = (uint)list[k].Kind; data[4 * k + 3] = (uint)list[k].Dest; }
            if (data.Length > 0) _rd.BufferUpdate(_e, 0, (uint)(data.Length * 4), Bytes(data));
            var starts = new List<uint>(); int ext = 0;
            for (int k = 0; k < list.Length && list[k].Kind != 1; k++) { if (k == 0 || list[k].Cell != list[k - 1].Cell) starts.Add((uint)k); ext = k + 1; }
            int segs = starts.Count; starts.Add((uint)ext);
            _rd.BufferUpdate(_g, 0, (uint)(starts.Count * 4), Bytes(starts.ToArray()));
            var push = new byte[16]; BitConverter.TryWriteBytes(push.AsSpan(0), list.Length); BitConverter.TryWriteBytes(push.AsSpan(4), transfers ? 1 : 0); BitConverter.TryWriteBytes(push.AsSpan(8), segs);
            var sw = Stopwatch.StartNew();
            long cl = _rd.ComputeListBegin();
            if (!parallel) { _rd.ComputeListBindComputePipeline(cl, _pipe); _rd.ComputeListBindUniformSet(cl, _set, 0); _rd.ComputeListSetPushConstant(cl, push, 16); _rd.ComputeListDispatch(cl, 1, 1, 1); }
            else
            {
                _rd.ComputeListBindComputePipeline(cl, _pS); _rd.ComputeListBindUniformSet(cl, _setS, 0); _rd.ComputeListSetPushConstant(cl, push, 16); _rd.ComputeListDispatch(cl, (uint)Math.Max(1, (segs + 63) / 64), 1, 1);
                _rd.ComputeListAddBarrier(cl);
                _rd.ComputeListBindComputePipeline(cl, _pA); _rd.ComputeListBindUniformSet(cl, _setA, 0); _rd.ComputeListSetPushConstant(cl, push, 16); _rd.ComputeListDispatch(cl, (uint)Math.Max(1, (list.Length + 63) / 64), 1, 1);
            }
            _rd.ComputeListEnd(); _rd.Submit(); _rd.Sync();
            return sw.Elapsed.TotalMilliseconds;
        }
        public int[] V() { var b = _rd.BufferGetData(_v); var v = new int[b.Length / 4]; Buffer.BlockCopy(b, 0, v, 0, b.Length); return v; }
        public int[] Served(int count) { if (count == 0) return []; var b = _rd.BufferGetData(_s, 0, (uint)(count * 4)); var v = new int[count]; Buffer.BlockCopy(b, 0, v, 0, b.Length); return v; }
        public void Dispose() { foreach (var r in new[] { _set, _setS, _setA, _pipe, _pS, _pA, _sh, _shS, _shA, _v, _e, _s, _g }) if (r.IsValid) _rd.FreeRid(r); }
    }
}
