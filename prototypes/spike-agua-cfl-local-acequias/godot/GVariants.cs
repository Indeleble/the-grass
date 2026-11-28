// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿se puede bajar G a ≤ 3 ms en el pico con el mismo hash? / Fecha: 2026-11-27
// Kernel variants of G (spike-agua-optimizacion-tormenta, P2). Same buffers and push constants as GpuIntWaterFused.Header; pad0 = number
// of substeps of this dispatch (TB), pad1 = which list counter this activation window uses (0 → args[0], 1 → args[3]).
//  - ActivateNoResetSrc: activation that clears the OTHER counter itself, so the 1-thread reset dispatch disappears (exact).
//  - StepTbSrc(KMAX): temporal blocking. A workgroup loads its 16×16 tile plus a halo of KMAX cells (from the 3×3 neighbouring tiles)
//    into shared memory and advances pad0 ≤ KMAX substeps there; the valid region shrinks one cell per substep, so after them its own
//    tile is exact. A face is active iff both cells are on the map and both tiles are processed in this window (as in the fused
//    kernel); q and the carry of a freshly activated tile read as 0 on the first substep of the window. The halo faces are recomputed
//    with the same function and the same inputs as their owner: same integers (checked with the hash).
//  - StepEmptySrc: profile only (every workgroup exits at once): cost of launches, barriers and activation.
namespace SpikeGodot;

public static class GVariants
{
    public const string ActivateNoResetSrc = GpuIntWaterFused.Header + @"
layout(local_size_x = 64, local_size_y = 1, local_size_z = 1) in;
bool act(int t) { return tileMax[t] > p.activeU || forced[t] != 0u; }
void main() {
    int t = int(gl_GlobalInvocationID.x);
    uint cur = p.pad1 == 0 ? 0u : 3u, other = p.pad1 == 0 ? 3u : 0u;
    if (t == 0) args[other] = 0u; // the other counter was used by the previous window, whose dispatches are finished
    if (t >= p.tilesX * p.tilesY) return;
    int tx = t % p.tilesX, ty = t / p.tilesX;
    bool a = act(t) || (tx > 0 && act(t - 1)) || (tx + 1 < p.tilesX && act(t + 1)) || (ty > 0 && act(t - p.tilesX)) || (ty + 1 < p.tilesY && act(t + p.tilesX));
    uint old = proc[t] & 1u;
    proc[t] = (a ? 1u : 0u) | (old << 1);
    if (a) { uint idx = atomicAdd(args[cur], 1u); list[idx] = uint(t); }
}";

    public const string StepEmptySrc = GpuIntWaterFused.Header + @"
layout(local_size_x = 16, local_size_y = 16, local_size_z = 1) in;
void main() { if (gl_WorkGroupID.x >= args[p.pad1 == 0 ? 0 : 3]) return; }";

    private const string FaceFn = @"
int face(inout float q, inout float rem, float zi, int vi, float zj, int vj) {
    precise float di = float(vi) * p.uToD;
    precise float dj = float(vj) * p.uToD;
    precise float ei = zi + di;
    precise float ej = zj + dj;
    precise float hf = max(ei, ej) - max(zi, zj);
    if (hf <= p.hmin) { q = 0.0; rem = 0.0; return 0; }
    precise float slope = (ej - ei) / p.dx;
    precise float qn = (q - p.g * hf * p.dt * slope) / (1.0 + p.g * p.dt * p.n2 * abs(q) / (hf * hf * pow(hf, 1.0 / 3.0)));
    precise float cap = (qn > 0.0 ? di : dj) * p.area / (4.0 * p.dx * p.dt);
    qn = clamp(qn, -cap, cap);
    q = qn;
    precise float tot = rem + qn * p.toUnits;
    int m = int(tot);
    int capU = (qn > 0.0 ? vi : vj) / 4;
    if (m > capU) { m = capU; rem = 0.0; } else if (m < -capU) { m = -capU; rem = 0.0; } else rem = tot - float(m);
    return m;
}";

    public static string StepTbSrc(int kmax) => GpuIntWaterFused.Header + $@"
#define KMAX {kmax}
#define R (16 + 2 * KMAX)
#define RR (R * R)
layout(local_size_x = 256, local_size_y = 1, local_size_z = 1) in;
shared float sz[RR]; shared int sv[RR]; shared float sqx[RR]; shared float sqy[RR]; shared float srx[RR]; shared float sry[RR];
shared int smx[RR]; shared int smy[RR];
shared uint sproc[9]; shared uint sfresh[9];
shared int smax; shared int ssink;
" + FaceFn + @"
int slotOf(int lx, int ly) { int gx = lx - KMAX, gy = ly - KMAX; return (gy < 0 ? 0 : gy < 16 ? 1 : 2) * 3 + (gx < 0 ? 0 : gx < 16 ? 1 : 2); }
void main() {
    if (gl_WorkGroupID.x >= args[p.pad1 == 0 ? 0 : 3]) return; // uniform per workgroup
    uint t = list[gl_WorkGroupID.x];
    int tx = int(t) % p.tilesX, ty = int(t) / p.tilesX;
    int li = int(gl_LocalInvocationIndex);
    if (li < 9) {
        int ntx = tx + li % 3 - 1, nty = ty + li / 3 - 1; uint pr = 0u, fr = 0u;
        if (ntx >= 0 && ntx < p.tilesX && nty >= 0 && nty < p.tilesY) { uint b = proc[nty * p.tilesX + ntx]; pr = b & 1u; fr = (p.firstAfterAct != 0 && (b & 2u) == 0u) ? 1u : 0u; }
        sproc[li] = pr; sfresh[li] = fr;
    }
    if (li == 0) { smax = 0; ssink = 0; }
    barrier();
    int x0 = tx * 16 - KMAX, y0 = ty * 16 - KMAX;
    for (int c = li; c < RR; c += 256) {
        int lx = c % R, ly = c / R, x = x0 + lx, y = y0 + ly;
        bool live = x >= 0 && y >= 0 && x < p.nx && y < p.ny && sproc[slotOf(lx, ly)] != 0u;
        if (live) {
            int i = y * p.nx + x; bool fr = sfresh[slotOf(lx, ly)] != 0u;
            sz[c] = z[i]; sv[c] = vin[i];
            sqx[c] = fr ? 0.0 : qxi[i]; srx[c] = fr ? 0.0 : rxi[i]; sqy[c] = fr ? 0.0 : qyi[i]; sry[c] = fr ? 0.0 : ryi[i];
        } else { sz[c] = 0.0; sv[c] = 0; sqx[c] = 0.0; srx[c] = 0.0; sqy[c] = 0.0; sry[c] = 0.0; }
        smx[c] = 0; smy[c] = 0;
    }
    barrier();
    int K = p.pad0;
    for (int s = 0; s < K; s++) {
        // faces: valid v region is [s, R - s) on both axes
        for (int c = li; c < RR; c += 256) {
            int lx = c % R, ly = c / R, x = x0 + lx, y = y0 + ly;
            if (lx < s || ly < s || lx >= R - s || ly >= R - s) continue;
            bool me = x >= 0 && y >= 0 && x < p.nx && y < p.ny && sproc[slotOf(lx, ly)] != 0u;
            if (lx < R - s - 1) {
                bool ok = me && x + 1 < p.nx && sproc[slotOf(lx + 1, ly)] != 0u;
                if (ok) { float q = sqx[c], r = srx[c]; smx[c] = face(q, r, sz[c], sv[c], sz[c + 1], sv[c + 1]); sqx[c] = q; srx[c] = r; }
                else { sqx[c] = 0.0; srx[c] = 0.0; smx[c] = 0; }
            }
            if (ly < R - s - 1) {
                bool ok = me && y + 1 < p.ny && sproc[slotOf(lx, ly + 1)] != 0u;
                if (ok) { float q = sqy[c], r = sry[c]; smy[c] = face(q, r, sz[c], sv[c], sz[c + R], sv[c + R]); sqy[c] = q; sry[c] = r; }
                else { sqy[c] = 0.0; sry[c] = 0.0; smy[c] = 0; }
            }
        }
        barrier();
        // volumes: new valid region [s + 1, R - s - 1)
        for (int c = li; c < RR; c += 256) {
            int lx = c % R, ly = c / R, x = x0 + lx, y = y0 + ly;
            if (lx < s + 1 || ly < s + 1 || lx >= R - s - 1 || ly >= R - s - 1) continue;
            if (x < 0 || y < 0 || x >= p.nx || y >= p.ny || sproc[slotOf(lx, ly)] == 0u) continue;
            bool own = lx >= KMAX && lx < KMAX + 16 && ly >= KMAX && ly < KMAX + 16;
            int val = sv[c] + (x > 0 ? smx[c - 1] : 0) + (y > 0 ? smy[c - R] : 0) - smx[c] - smy[c];
            if (x == p.nx - 1 && val > 0) { if (own) atomicAdd(ssink, val); val = 0; }
            if (x == 0 && y >= p.inY0 && y < p.inY1) { int u = stepUnits[p.k + s]; int cnt = p.inY1 - p.inY0; int kk = y - p.inY0; val += u / cnt + (kk < u % cnt ? 1 : 0); }
            sv[c] = val;
            if (own && s == K - 1) atomicMax(smax, val);
        }
        barrier();
    }
    for (int c = li; c < 256; c += 256) {
        int lx = KMAX + c % 16, ly = KMAX + c / 16, x = x0 + lx, y = y0 + ly;
        if (x >= p.nx || y >= p.ny) continue;
        int sc = ly * R + lx, i = y * p.nx + x;
        vout[i] = sv[sc]; qxo[i] = sqx[sc]; rxo[i] = srx[sc]; qyo[i] = sqy[sc]; ryo[i] = sry[sc];
    }
    barrier();
    if (li == 0) { tileMax[t] = smax; tileSink[t] += ssink; }
}";
}
