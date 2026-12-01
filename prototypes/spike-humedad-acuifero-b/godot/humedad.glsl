// SPIKE — NO PARA PRODUCCIÓN
// Pregunta: SP-7b (docs/30-investigacion/spike-humedad-acuifero-b.md), sobre el núcleo de SP-7. Fecha: 2026-12-01
// Same integer arithmetic as sim/humedad/Nucleo.cs (the CPU twin). KERNEL: 0 = vertical (F2 or D4 rate infiltration + F3/F4,
// explicit or E-exp), 1 = lateral (F7), 2 = per-chunk percolation sum, 3 = storm pass (D4), 4 = pour pending rain (hyetograph),
// 5 = uniform rain on the lamina (the rain kernel of G, for the cost comparison), 6 = photo of H (uint16 pairs).
// The C# side prepends "#version 450" and "#define KERNEL n".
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
layout(set = 0, binding = 20, std430) restrict readonly buffer B20 { uint tab[]; };   // phi[NT] then psi[NT]
layout(set = 0, binding = 21, std430) restrict buffer B21 { uint restoInf[]; };
layout(set = 0, binding = 22, std430) restrict buffer B22 { uint pend[]; };
layout(set = 0, binding = 23, std430) restrict buffer B23 { uint pend0[]; };
layout(set = 0, binding = 24, std430) restrict buffer B24 { uint photo[]; };

layout(push_constant, std430) uniform Push {
    uint w; uint h; uint dtQ; uint primero;
    uint et0; uint sombraQ; uint ftrQ; uint mejoraQ;
    uint flags; uint a0; uint a1; uint a2;   // flags: 1 = Exp, 2 = InfTasa; a0..a2: rain units / step k / steps
} pc;

const uint Q = 65536u;
const uint NT = 4098u;          // entries per table (Tablas.Entradas)
const uint XMAX = 16u << 16;

uint mulQ(uint a, uint q) { uint hi, lo; umulExtended(a, q, hi, lo); return (hi << 16) | (lo >> 16); }

uint capacidad(uint i) { uint cap = mulQ(kinf[i], fcam[i]); return cap + mulQ(mulQ(cap, pc.mejoraQ), cob[i]); }

uint look(uint base, uint x, bool psi) {
    if (x >= XMAX) { uint y = 0xFFFFFFFFu / x; return psi ? y - ((y * y) >> 16) : y; }
    uint i = x >> 8u, fr = x & 255u;
    uint a = tab[base + i], b = tab[base + i + 1u];
    return a >= b ? a - (((a - b) * fr) >> 8u) : a + (((b - a) * fr) >> 8u);
}

#if KERNEL == 0
void main() {
    uint x = gl_GlobalInvocationID.x, y = gl_GlobalInvocationID.y;
    if (x >= pc.w || y >= pc.h) return;
    uint i = y * pc.w + x;
    bool expo = (pc.flags & 1u) != 0u, infTasa = (pc.flags & 2u) != 0u;
    uint w = ws[i], wmU = wmaxU[i], wmax = wmU << 16;
    uint la = uint(lam[i]);
    if (pc.primero != 0u && !infTasa) {
        uint inf = min(la, min(capacidad(i), wmax - w) >> 16);
        la -= inf; w += inf << 16;
    }
    if (infTasa && la > 0u) {
        uint dem = mulQ(capacidad(i), pc.dtQ) + restoInf[i];
        uint inf = min(la, min(dem >> 16, (wmax - w) >> 16));
        restoInf[i] = inf == (dem >> 16) ? (dem & 0xFFFFu) : 0u;
        la -= inf; w += inf << 16;
    }
    uint cb = la > 0u ? 0u : cob[i];
    uint et0 = pc.et0 << 16;
    uint wc = wcU[i] << 16;
    uint hq, wref = w;
    bool tauRama = false;
    if (expo) {
        uint alfa = la > 0u ? 0u : mulQ(et0, Q - mulQ(pc.sombraQ, cb)) / wmU;
        uint gamma = mulQ(pc.ftrQ, mulQ(et0, mulQ(pc.sombraQ, cb)) / wmU);
        uint tau = 0u;
        if (tpl[i] <= mulQ(w, gamma)) { tau = tpl[i]; gamma = 0u; tauRama = true; }
        uint beta = w > wc ? kperc[i] / (wmU - wcU[i]) : 0u;
        uint xx = mulQ(alfa + gamma + beta, pc.dtQ);
        uint phi = look(0u, xx, false), psi = look(NT, xx, true);
        uint bw = mulQ(wc, beta);
        uint wbar = mulQ(w, phi);
        if (bw >= tau) wbar += mulQ(mulQ(bw - tau, pc.dtQ), psi);
        else { uint d = mulQ(mulQ(tau - bw, pc.dtQ), psi); wbar = wbar > d ? wbar - d : 0u; }
        if (wbar > wmax) wbar = wmax;
        hq = wbar / wmU; wref = wbar;
    } else hq = w / wmU;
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
    uint t = expo ? min(tauRama ? mulQ(tpl[i], pc.dtQ) : mulQ(pc.ftrQ, ahorro), w - e)
                  : min(mulQ(tpl[i], pc.dtQ), min(mulQ(pc.ftrQ, ahorro), w - e));
    uint p = 0u;
    if (w > wc && w - e - t > wc) {
        if (wref > wc) {
            uint frac = (wref - wc) / (wmU - wcU[i]);
            uint tasa = mulQ(mulQ(kperc[i], frac), pc.dtQ);
            p = min(w - e - t - wc, tasa) & ~4095u;
        }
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
#elif KERNEL == 2
shared uint part[256];
void main() {
    uint x = gl_GlobalInvocationID.x, y = gl_GlobalInvocationID.y;
    uint l = gl_LocalInvocationIndex;
    part[l] = (x < pc.w && y < pc.h) ? pday[y * pc.w + x] : 0u;
    barrier();
    for (uint s = 128u; s > 0u; s >>= 1) { if (l < s) part[l] += part[l + s]; barrier(); }
    if (l == 0u) pchunk[gl_WorkGroupID.y * gl_NumWorkGroups.x + gl_WorkGroupID.x] = part[0];
}
#elif KERNEL == 3
void main() {   // storm pass: I = min(rain, capacity, room) into W, excess pending (Nucleo.Tormenta)
    uint x = gl_GlobalInvocationID.x, y = gl_GlobalInvocationID.y;
    if (x >= pc.w || y >= pc.h) return;
    uint i = y * pc.w + x;
    uint w = ws[i], wmax = wmaxU[i] << 16;
    uint inf = min(pc.a0, min(capacidad(i), wmax - w) >> 16);
    ws[i] = w + (inf << 16);
    uint pe = pend[i] + pc.a0 - inf;
    pend[i] = pe; pend0[i] = pe;
}
#elif KERNEL == 4
void main() {   // pour step a1 of a2 (block hyetograph) of the pending rain into the lamina (Nucleo.Verter)
    uint x = gl_GlobalInvocationID.x, y = gl_GlobalInvocationID.y;
    if (x >= pc.w || y >= pc.h) return;
    uint i = y * pc.w + x;
    uint p0 = pend0[i];
    uint u = p0 * (pc.a1 + 1u) / pc.a2 - p0 * pc.a1 / pc.a2;
    pend[i] -= u; lam[i] += int(u);
}
#elif KERNEL == 5
shared int smax;
void main() {   // G's uniform rain (mask bit + tile max), for the cost comparison only
    uint x = gl_GlobalInvocationID.x, y = gl_GlobalInvocationID.y;
    if (gl_LocalInvocationIndex == 0u) smax = 0;
    barrier();
    if (x < pc.w && y < pc.h) {
        uint i = y * pc.w + x;
        if (wsecU[i >> 5] != 0xDEADBEEFu) { int nv = lam[i] + int(pc.a0); lam[i] = nv; atomicMax(smax, nv); }
    }
    barrier();
    if (gl_LocalInvocationIndex == 0u && smax > 0) atomicMax(pchunk[gl_WorkGroupID.y * gl_NumWorkGroups.x + gl_WorkGroupID.x], uint(smax));
}
#else
void main() {   // photo of H: two cells per uint (uint16 each), H = min(W / Wmax_u, 65535) in Q16
    uint x = gl_GlobalInvocationID.x, y = gl_GlobalInvocationID.y;
    uint pairs = (pc.w * pc.h + 1u) / 2u;
    uint k = y * (gl_NumWorkGroups.x * 16u) + x;
    if (k >= pairs) return;
    uint i0 = 2u * k, i1 = i0 + 1u;
    uint h0 = min(ws[i0] / wmaxU[i0], 65535u);
    uint h1 = i1 < pc.w * pc.h ? min(ws[i1] / wmaxU[i1], 65535u) : 0u;
    photo[k] = h0 | (h1 << 16);
}
#endif
