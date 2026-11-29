// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿CFL local por caras y trozos menores en G? / Fecha: 2026-11-28
// Kernel sources for spike-agua-cfl-local-acequias (parts 1 and 2). Same buffers and push constants as GpuIntWaterFused.Header.
//  - FusedStep(ts): the fused step of G with a tile (= workgroup) of ts×ts. FusedStep(16) is the original text (checked at start-up).
//  - Rain(ts): the rain kernel of the fifth spike with ts×ts workgroups.
//  - Local CFL (twin: sim/CflWater.cs). Extra bindings 18–22: per-cell fine-face flags, fine-face list, touched-cell list, fine moves
//    (indexed by face = cell·2 + 0 east / 1 south), counters (two sets of {fine faces, touched cells} alternating with the parity of the
//    coarse substep, then the step maxima). Push: pad0 = threshold in units (a face is fine if one of its cells holds more), pad1 = counter
//    set, pad2 = list capacity; firstAfterAct is the activation flag in the coarse step and "last fine substep" in FineCell.
//    * CflStep(ts): coarse substep = the fused step, but fine faces move nothing, keep q and the carry, and are appended to the list;
//      cells with a fine face are appended to the touched list. The order of the lists changes between runs; the result does not.
//    * FineFace: one thread per listed fine face: move from the current V (out buffers, in place), cap 1/4 of the donor.
//    * FineCell(ts): one thread per touched cell: adds its fine moves, outlet sink, tile max by atomicMax (deterministic: max of
//      deterministic values). Its last dispatch records the list maxima and clears the other counter set.
namespace SpikeGodot;

public static class GCfl
{
    public static string FusedStep(int ts)
    {
        string s = GpuIntWaterFused.StepSrc;
        if (ts == 16) return s;
        return s.Replace("local_size_x = 16, local_size_y = 16", $"local_size_x = {ts}, local_size_y = {ts}")
            .Replace("smx[256]", $"smx[{ts * ts}]").Replace("smy[256]", $"smy[{ts * ts}]")
            .Replace("ly * 16 + lx", $"ly * {ts} + lx").Replace("tx * 16 + lx", $"tx * {ts} + lx").Replace("ty * 16 + ly", $"ty * {ts} + ly")
            .Replace("lx + 1 < 16", $"lx + 1 < {ts}").Replace("ly + 1 < 16", $"ly + 1 < {ts}").Replace("smy[li - 16]", $"smy[li - {ts}]");
    }

    // Part 3 in G: the fused step with fully implicit friction (Tanaka and Yoshioka 2017), q + a|q|q = b in closed form. Same formula
    // as CflWater.FullyImplicit (twin): b = q − g·h·dt·S, a = g·dt·n²/h^(7/3), q = sign(b)(√(1 + 4a|b|) − 1)/(2a), b if a|b| < 1e-6.
    private const string SemiFriction = "precise float qn = (q - p.g * hf * p.dt * slope) / (1.0 + p.g * p.dt * p.n2 * abs(q) / (hf * hf * pow(hf, 1.0 / 3.0)));";
    private const string ImplicitFriction = @"precise float fb = q - p.g * hf * p.dt * slope;
    precise float fa = p.g * p.dt * p.n2 / (hf * hf * pow(hf, 1.0 / 3.0));
    precise float fab = fa * abs(fb);
    precise float qn = fab < 1e-6 ? fb : sign(fb) * (sqrt(1.0 + 4.0 * fab) - 1.0) / (2.0 * fa);";
    public static string FusedStepImplicit(int ts) => WithImplicitFriction(FusedStep(ts));

    /// <summary>Any face kernel (fused, CflStep, FineFace) with the fully implicit friction instead of Bates' semi-implicit one.</summary>
    public static string WithImplicitFriction(string src)
    {
        if (!src.Contains(SemiFriction)) throw new InvalidOperationException("friction line not found");
        return src.Replace(SemiFriction, ImplicitFriction);
    }

    /// <summary>Local-CFL factor m of a kernel name cfl&lt;m&gt;[fi][v]; 1 if it is not a local-CFL kernel.</summary>
    public static int CflFactor(string kernel) => kernel.StartsWith("cfl") ? int.Parse(new string(kernel.Skip(3).TakeWhile(char.IsDigit).ToArray())) : 1;

    public static string Rain(int ts) => @"#version 450
layout(local_size_x = " + ts + ", local_size_y = " + ts + @", local_size_z = 1) in;
layout(set = 0, binding = 0, std430) restrict buffer VB { int v[]; };
layout(set = 0, binding = 1, std430) restrict buffer TMB { int tileMax[]; };
layout(set = 0, binding = 2, std430) restrict readonly buffer MB { uint mask[]; };
layout(push_constant, std430) uniform P { int nx; int ny; int tilesX; int u; } p;
shared int smax;
void main() {
    ivec2 c = ivec2(gl_GlobalInvocationID.xy);
    if (gl_LocalInvocationIndex == 0u) smax = 0;
    barrier();
    if (c.x < p.nx && c.y < p.ny) {
        int i = c.y * p.nx + c.x;
        if (((mask[i >> 5] >> uint(i & 31)) & 1u) != 0u) { int nv = v[i] + p.u; v[i] = nv; atomicMax(smax, nv); }
    }
    barrier();
    if (gl_LocalInvocationIndex == 0u && smax > 0) atomicMax(tileMax[gl_WorkGroupID.y * uint(p.tilesX) + gl_WorkGroupID.x], smax);
}";

    // binding 23 (interleaving, added 2026-11-28 with the rule change): the 4 coarse moves (E, S out of the cell; W, N into it) of each
    // touched cell, at its index in the touched list; flags[i] bits 2.. = touched index + 1.
    public const string HeaderCfl = GpuIntWaterFused.Header + @"
layout(set = 0, binding = 18, std430) restrict buffer FLB { uint flags[]; };
layout(set = 0, binding = 19, std430) restrict buffer FFL { uint fineList[]; };
layout(set = 0, binding = 20, std430) restrict buffer TCL { uint touchList[]; };
layout(set = 0, binding = 21, std430) restrict buffer FMB { int fm[]; };
layout(set = 0, binding = 22, std430) restrict buffer CNT { uint cnt[]; };
layout(set = 0, binding = 23, std430) restrict buffer CM4 { ivec4 cm4[]; };
int partOf(int mc, int f, int m) { return mc >= 0 ? mc * (f + 1) / m - mc * f / m : -((-mc) * (f + 1) / m - (-mc) * f / m); }
int doneOf(int mc, int f, int m) { return mc >= 0 ? mc * f / m : -((-mc) * f / m); }
// coarse outflow of a touched cell still to be applied at the start of fine substep f
int pendingOut(ivec4 c, int f, int m) {
    int s = 0;
    if (c.x > 0) s += c.x - doneOf(c.x, f, m);
    if (c.y > 0) s += c.y - doneOf(c.y, f, m);
    if (c.z < 0) s += -c.z + doneOf(c.z, f, m);
    if (c.w < 0) s += -c.w + doneOf(c.w, f, m);
    return s;
}
int coarsePart(ivec4 c, int f, int m) { return -partOf(c.x, f, m) - partOf(c.y, f, m) + partOf(c.z, f, m) + partOf(c.w, f, m); }
";

    /// <summary>Any shader of the fused set rebuilt on the CFL header (so every pipeline sees the same 23 bindings).</summary>
    public static string OnCflHeader(string src) => src.Replace(GpuIntWaterFused.Header, HeaderCfl);

    // vi, vj give the depths (surface); ci, cj the units each donor can give (= vi, vj except in the interleaved fine substeps);
    // capped = the float 1/4-donor cap clipped the flux (the velocity rule of the local CFL)
    private const string FaceFn = @"
int face2(inout float q, inout float rem, float zi, int vi, float zj, int vj, int ci, int cj, out bool capped) {
    capped = false;
    precise float di = float(vi) * p.uToD;
    precise float dj = float(vj) * p.uToD;
    precise float ei = zi + di;
    precise float ej = zj + dj;
    precise float hf = max(ei, ej) - max(zi, zj);
    if (hf <= p.hmin) { q = 0.0; rem = 0.0; return 0; }
    precise float slope = (ej - ei) / p.dx;
    precise float qn = (q - p.g * hf * p.dt * slope) / (1.0 + p.g * p.dt * p.n2 * abs(q) / (hf * hf * pow(hf, 1.0 / 3.0)));
    precise float cap = float(qn > 0.0 ? ci : cj) * p.uToD * p.area / (4.0 * p.dx * p.dt);
    capped = abs(qn) > cap;
    qn = clamp(qn, -cap, cap);
    q = qn;
    precise float tot = rem + qn * p.toUnits;
    int m = int(tot);
    int capU = (qn > 0.0 ? ci : cj) / 4;
    if (m > capU) { m = capU; rem = 0.0; } else if (m < -capU) { m = -capU; rem = 0.0; } else rem = tot - float(m);
    return m;
}
int face(inout float q, inout float rem, float zi, int vi, float zj, int vj) { bool c; return face2(q, rem, zi, vi, zj, vj, vi, vj, c); }
";

    public static string CflStep(int ts) => HeaderCfl + @"
layout(local_size_x = " + ts + ", local_size_y = " + ts + @", local_size_z = 1) in;
const int TS = " + ts + @";
shared int smx[TS * TS];
shared int smy[TS * TS];
shared uint smf[TS * TS];
shared int smax;
shared int ssink;
" + FaceFn + @"
bool freshOf(uint t) { return p.firstAfterAct != 0 && (proc[t] & 2u) == 0u; }
bool cflOn() { return p.pad0 != 2147483647; }
bool fineOf(int a, int b) { return a > p.pad0 || b > p.pad0; }
// coarse evaluation with the local-CFL rules: fine (true) if a cell is deeper than the threshold or if the float cap clips (velocity
// rule); then q and the carry are left as they were and the move is 0
bool coarseFace(inout float q, inout float r, float zi, int vi, float zj, int vj, out int m) {
    m = 0;
    if (fineOf(vi, vj)) return true;
    float q2 = q, r2 = r; bool capped;
    int mm = face2(q2, r2, zi, vi, zj, vj, vi, vj, capped);
    if (capped && cflOn() && (p.pad1 & 2) != 0) return true; // pad1 bit 1 = velocity rule on
    q = q2; r = r2; m = mm; return false;
}
void pushFine(uint f) { uint k = atomicAdd(cnt[(p.pad1 & 1) * 2], 1u); if (k < 2u * uint(p.pad2)) fineList[k] = f; } // capacity 2 per cell: cannot overflow
uint pushTouch(uint c) { uint k = atomicAdd(cnt[(p.pad1 & 1) * 2 + 1], 1u); if (k < uint(p.pad2)) touchList[k] = c; return k; }
void main() {
    if (gl_WorkGroupID.x >= args[0]) return; // uniform per workgroup
    uint t = list[gl_WorkGroupID.x];
    int tx = int(t) % p.tilesX, ty = int(t) / p.tilesX;
    int lx = int(gl_LocalInvocationID.x), ly = int(gl_LocalInvocationID.y), li = ly * TS + lx;
    int x = tx * TS + lx, y = ty * TS + ly;
    bool inside = x < p.nx && y < p.ny;
    int i = y * p.nx + x;
    if (lx == 0 && ly == 0) { smax = 0; ssink = 0; }
    int mE = 0, mS = 0, vi = 0; uint fl = 0u;
    if (inside) {
        bool fr = freshOf(t);
        vi = vin[i]; float zi = z[i];
        bool eastOk = x + 1 < p.nx && (lx + 1 < TS || (proc[t + 1u] & 1u) != 0u);
        bool southOk = y + 1 < p.ny && (ly + 1 < TS || (proc[t + uint(p.tilesX)] & 1u) != 0u);
        if (eastOk) {
            int vj = vin[i + 1]; float q = fr ? 0.0 : qxi[i], r = fr ? 0.0 : rxi[i];
            if (coarseFace(q, r, zi, vi, z[i + 1], vj, mE)) { fl |= 1u; pushFine(uint(i) * 2u); }
            qxo[i] = q; rxo[i] = r;
        } else { qxo[i] = 0.0; rxo[i] = 0.0; }
        if (southOk) {
            int vj = vin[i + p.nx]; float q = fr ? 0.0 : qyi[i], r = fr ? 0.0 : ryi[i];
            if (coarseFace(q, r, zi, vi, z[i + p.nx], vj, mS)) { fl |= 2u; pushFine(uint(i) * 2u + 1u); }
            qyo[i] = q; ryo[i] = r;
        } else { qyo[i] = 0.0; ryo[i] = 0.0; }
        flags[i] = fl;
    }
    smx[li] = mE; smy[li] = mS; smf[li] = fl;
    barrier();
    if (inside) {
        int mW = 0, mN = 0; bool fW = false, fN = false;
        if (x > 0) {
            if (lx > 0) { mW = smx[li - 1]; fW = (smf[li - 1] & 1u) != 0u; }
            else if ((proc[t - 1u] & 1u) != 0u) {
                int vw = vin[i - 1];
                uint o = t - 1u; bool fr = freshOf(o); float q = fr ? 0.0 : qxi[i - 1], r = fr ? 0.0 : rxi[i - 1];
                fW = coarseFace(q, r, z[i - 1], vw, z[i], vi, mW);
            }
        }
        if (y > 0) {
            if (ly > 0) { mN = smy[li - TS]; fN = (smf[li - TS] & 2u) != 0u; }
            else if ((proc[t - uint(p.tilesX)] & 1u) != 0u) {
                int vn = vin[i - p.nx];
                uint o = t - uint(p.tilesX); bool fr = freshOf(o); float q = fr ? 0.0 : qyi[i - p.nx], r = fr ? 0.0 : ryi[i - p.nx];
                fN = coarseFace(q, r, z[i - p.nx], vn, z[i], vi, mN);
            }
        }
        // interleaving: a touched cell keeps its water now and applies its coarse moves in m parts in the fine substeps
        bool touched = cflOn() && (fl != 0u || fW || fN);
        int val = touched ? vi : vi + mW + mN - mE - mS;
        if (!touched && x == p.nx - 1 && val > 0) { atomicAdd(ssink, val); val = 0; }
        if (x == 0 && y >= p.inY0 && y < p.inY1) { int u = stepUnits[p.k]; int cnt0 = p.inY1 - p.inY0; int kk = y - p.inY0; val += u / cnt0 + (kk < u % cnt0 ? 1 : 0); }
        vout[i] = val;
        atomicMax(smax, val);
        if (touched) { uint k = pushTouch(uint(i)); if (k < uint(p.pad2)) { cm4[k] = ivec4(mE, mS, mW, mN); flags[i] = fl | ((k + 1u) << 2); } }
    }
    barrier();
    if (lx == 0 && ly == 0) { tileMax[t] = smax; tileSink[t] += ssink; }
}";

    public const string FineFace = HeaderCfl + @"
layout(local_size_x = 64, local_size_y = 1, local_size_z = 1) in;
" + FaceFn + @"
void main() {
    // grid-stride loop (2026-11-28, after the list overflows of the first storm runs): a fixed launch covers any list length
    uint n = min(cnt[(p.pad1 & 1) * 2], 2u * uint(p.pad2));
    for (uint k = gl_GlobalInvocationID.x; k < n; k += gl_NumWorkGroups.x * 64u) {
    uint f = fineList[k]; int i = int(f >> 1u), j = (f & 1u) == 0u ? i + 1 : i + p.nx;
    // fine substep p.k of p.inY0: the caps use the water not committed to pending coarse outflows (interleaving)
    int ki = int(flags[i] >> 2) - 1, kj = int(flags[j] >> 2) - 1;
    int vi = vout[i], vj = vout[j];
    int ci = ki >= 0 ? vi - pendingOut(cm4[ki], p.k, p.inY0) : vi, cj = kj >= 0 ? vj - pendingOut(cm4[kj], p.k, p.inY0) : vj;
    bool c;
    if ((f & 1u) == 0u) { float q = qxo[i], r = rxo[i]; fm[f] = face2(q, r, z[i], vi, z[j], vj, ci, cj, c); qxo[i] = q; rxo[i] = r; }
    else { float q = qyo[i], r = ryo[i]; fm[f] = face2(q, r, z[i], vi, z[j], vj, ci, cj, c); qyo[i] = q; ryo[i] = r; }
    }
}";

    public static string FineCell(int ts) => HeaderCfl + @"
layout(local_size_x = 64, local_size_y = 1, local_size_z = 1) in;
const int TS = " + ts + @";
void main() {
    uint k = gl_GlobalInvocationID.x;
    uint set = uint(p.pad1 & 1);
    if (k == 0u && p.firstAfterAct != 0) {
        // last fine substep of this coarse substep: step maxima of the list sizes, and the other set is cleared for the next one
        atomicMax(cnt[4], cnt[set * 2u]); atomicMax(cnt[5], cnt[set * 2u + 1u]);
        cnt[(1u - set) * 2u] = 0u; cnt[(1u - set) * 2u + 1u] = 0u;
    }
    uint n = min(cnt[set * 2u + 1u], uint(p.pad2));
    for (k = gl_GlobalInvocationID.x; k < n; k += gl_NumWorkGroups.x * 64u) { // grid-stride loop
    int i = int(touchList[k]); int x = i % p.nx, y = i / p.nx;
    int tile = (y / TS) * p.tilesX + x / TS;
    uint fl = flags[i];
    int val = vout[i];
    if ((fl & 1u) != 0u) val -= fm[i * 2];
    if ((fl & 2u) != 0u) val -= fm[i * 2 + 1];
    if (x > 0) { int tw = (y / TS) * p.tilesX + (x - 1) / TS; if ((proc[tw] & 1u) != 0u && (flags[i - 1] & 1u) != 0u) val += fm[(i - 1) * 2]; }
    if (y > 0) { int tn = ((y - 1) / TS) * p.tilesX + x / TS; if ((proc[tn] & 1u) != 0u && (flags[i - p.nx] & 2u) != 0u) val += fm[(i - p.nx) * 2 + 1]; }
    ivec4 c = cm4[k];
    val += coarsePart(c, p.k, p.inY0);
    if (x == p.nx - 1 && val > 0) { int keep = p.k + 1 < p.inY0 ? min(val, pendingOut(c, p.k + 1, p.inY0)) : 0; atomicAdd(tileSink[tile], val - keep); val = keep; }
    vout[i] = val;
    atomicMax(tileMax[tile], val);
    }
}";
}
