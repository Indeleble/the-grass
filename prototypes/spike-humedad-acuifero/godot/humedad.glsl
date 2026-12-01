// SPIKE — NO PARA PRODUCCIÓN
// Pregunta: SP-7 humedad y acuífero en la GPU junto al agua. Fecha: 2026-12-01
// Same integer arithmetic as sim/Nucleo.cs (the CPU twin). KERNEL is 0 = vertical (F2 + F3/F4), 1 = lateral (F7),
// 2 = per-chunk percolation sum. The C# side prepends "#version 450" and "#define KERNEL n".
layout(local_size_x = 16, local_size_y = 16, local_size_z = 1) in;

layout(set = 0, binding = 0, std430) restrict readonly buffer B0 { uint wmaxU[]; };
layout(set = 0, binding = 1, std430) restrict readonly buffer B1 { uint wcU[]; };
layout(set = 0, binding = 2, std430) restrict readonly buffer B2 { uint wsecU[]; };
layout(set = 0, binding = 3, std430) restrict readonly buffer B3 { uint kinf[]; };
layout(set = 0, binding = 4, std430) restrict readonly buffer B4 { uint kperc[]; };
layout(set = 0, binding = 5, std430) restrict readonly buffer B5 { uint klat[]; };
layout(set = 0, binding = 6, std430) restrict readonly buffer B6 { uint cob[]; };
layout(set = 0, binding = 7, std430) restrict readonly buffer B7 { uint cobOr[]; };
layout(set = 0, binding = 8, std430) restrict readonly buffer B8 { uint tpl[]; };
layout(set = 0, binding = 9, std430) restrict readonly buffer B9 { uint fcam[]; };
layout(set = 0, binding = 10, std430) restrict buffer B10 { uint ws[]; };
layout(set = 0, binding = 11, std430) restrict buffer B11 { uint restoLib[]; };
layout(set = 0, binding = 12, std430) restrict buffer B12 { int lam[]; };
layout(set = 0, binding = 13, std430) restrict buffer B13 { uint w1s[]; };
layout(set = 0, binding = 14, std430) restrict buffer B14 { uint hs1[]; };
layout(set = 0, binding = 15, std430) restrict buffer B15 { uint av[]; };
layout(set = 0, binding = 16, std430) restrict buffer B16 { uint hu[]; };
layout(set = 0, binding = 17, std430) restrict buffer B17 { uint pday[]; };
layout(set = 0, binding = 18, std430) restrict buffer B18 { int l1[]; };
layout(set = 0, binding = 19, std430) restrict buffer B19 { uint pchunk[]; };

layout(push_constant, std430) uniform Push {
    uint w; uint h; uint dtQ; uint primero;
    uint et0; uint sombraQ; uint ftrQ; uint mejoraQ;
} pc;

const uint Q = 65536u;

uint mulQ(uint a, uint q) { uint hi, lo; umulExtended(a, q, hi, lo); return (hi << 16) | (lo >> 16); }

#if KERNEL == 0
void main() {
    uint x = gl_GlobalInvocationID.x, y = gl_GlobalInvocationID.y;
    if (x >= pc.w || y >= pc.h) return;
    uint i = y * pc.w + x;
    uint w = ws[i], wmU = wmaxU[i], wmax = wmU << 16;
    uint la = uint(lam[i]);
    if (pc.primero != 0u) {
        uint cap = mulQ(kinf[i], fcam[i]);
        cap += mulQ(mulQ(cap, pc.mejoraQ), cob[i]);
        uint inf = min(la, min(cap, wmax - w) >> 16);
        la -= inf; w += inf << 16;
    }
    uint cb = la > 0u ? 0u : cob[i];
    uint et0 = pc.et0 << 16;
    uint hq = w / wmU;
    uint e = 0u;
    if (la > 0u) {
        uint dem = mulQ(mulQ(et0, Q - mulQ(pc.sombraQ, cobOr[i])), pc.dtQ) + restoLib[i];
        uint lib = min(la, dem >> 16);
        restoLib[i] = lib == (dem >> 16) ? (dem & 0xFFFFu) : 0u;
        la -= lib;
    } else {
        uint es = mulQ(mulQ(mulQ(et0, Q - mulQ(pc.sombraQ, cb)), hq), pc.dtQ);
        e = min(es, w);
    }
    uint ahorro = mulQ(mulQ(mulQ(et0, mulQ(pc.sombraQ, cb)), hq), pc.dtQ);
    uint t = min(mulQ(tpl[i], pc.dtQ), min(mulQ(pc.ftrQ, ahorro), w - e));
    uint wc = wcU[i] << 16;
    uint p = 0u;
    if (w > wc && w - e - t > wc) {
        uint frac = (w - wc) / (wmU - wcU[i]);
        uint tasa = mulQ(mulQ(kperc[i], frac), pc.dtQ);
        p = min(w - e - t - wc, tasa) & ~4095u;
    }
    uint w1 = w - e - t - p;
    w1s[i] = w1;
    l1[i] = int(la);
    pday[i] += p / 4096u;
    uint wsec = wsecU[i] << 16;
    hs1[i] = la > 0u ? Q : w1 / wmU;
    av[i] = (la > 0u ? (min(la, 32767u) << 16) : (w1 > wsec ? w1 - wsec : 0u)) / 4u;
    hu[i] = la > 0u ? 0u : (wmax - w1) / 4u;
}
#elif KERNEL == 1
uint flujo(uint a, uint b, uint dh) {
    uint q = min(mulQ(mulQ(klat[b], dh), pc.dtQ), min(av[a], hu[b]));
    return l1[a] > 0 ? (q & 0xFFFF0000u) : q;
}
void cara(uint nb, uint i, inout uint inf, inout uint outf) {
    uint hn = hs1[nb], hi = hs1[i];
    if (hn > hi) inf += flujo(nb, i, hn - hi);
    else if (hi > hn) outf += flujo(i, nb, hi - hn);
}
void main() {
    uint x = gl_GlobalInvocationID.x, y = gl_GlobalInvocationID.y;
    if (x >= pc.w || y >= pc.h) return;
    uint i = y * pc.w + x;
    uint inf = 0u, outf = 0u;
    if (x > 0u) cara(i - 1u, i, inf, outf);
    if (x < pc.w - 1u) cara(i + 1u, i, inf, outf);
    if (y > 0u) cara(i - pc.w, i, inf, outf);
    if (y < pc.h - 1u) cara(i + pc.w, i, inf, outf);
    if (l1[i] > 0) { lam[i] = l1[i] - int(outf >> 16); ws[i] = w1s[i]; }
    else { ws[i] = w1s[i] + inf - outf; lam[i] = 0; }
}
#else
shared uint part[256];
void main() {
    uint x = gl_GlobalInvocationID.x, y = gl_GlobalInvocationID.y;
    uint l = gl_LocalInvocationIndex;
    part[l] = (x < pc.w && y < pc.h) ? pday[y * pc.w + x] : 0u;
    barrier();
    for (uint s = 128u; s > 0u; s >>= 1) { if (l < s) part[l] += part[l + s]; barrier(); }
    if (l == 0u) pchunk[gl_WorkGroupID.y * gl_NumWorkGroups.x + gl_WorkGroupID.x] = part[0];
}
#endif
