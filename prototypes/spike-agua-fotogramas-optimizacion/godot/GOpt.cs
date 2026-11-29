// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿hay optimizaciones exactas (mismo hash) que bajen el pico de G? / Fecha: 2026-11-29
// The fused step of G (GpuIntWaterFused.StepSrc, 16×16 tile) with up to three optimisations that keep the arithmetic of every face
// and cell (same face() text, same inputs), combined freely with opt=shm,pack,const:
//  - shm:   every thread loads its V and z into shared memory; the east / south faces read the neighbour from there (global read only
//           on the tile border). One more barrier.
//  - pack:  q and the carry of both faces in one vec4 per cell (x = qx, y = qy, z = rx, w = ry): bindings 3 (in) and 4 (out) only.
//  - const: the map constants (grid, tiles, dx, g, n², thresholds, inlet rows) as literals instead of push constants.
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace SpikeGodot;

public static class GOpt
{
    public static bool Has(string opts, string o) => opts.Split(',', '+').Contains(o);

    private static string PackHeader()
    {
        string h = GpuIntWaterFused.Header;
        int a = h.IndexOf("layout(set = 0, binding = 3,", StringComparison.Ordinal), b = h.IndexOf("layout(set = 0, binding = 11,", StringComparison.Ordinal);
        return h[..a] + "layout(set = 0, binding = 3, std430) restrict buffer QI { vec4 qi[]; };\nlayout(set = 0, binding = 4, std430) restrict buffer QO { vec4 qo[]; };\n" + h[b..];
    }

    /// <summary>face() and freshOf() exactly as in the original step.</summary>
    private static string Functions()
    {
        string s = GpuIntWaterFused.StepSrc;
        int a = s.IndexOf("int face(", StringComparison.Ordinal), b = s.IndexOf("void main()", StringComparison.Ordinal);
        return s[a..b];
    }

    public static string Lit(float v)
    {
        string s = v.ToString("R", CultureInfo.InvariantCulture);
        if (!s.Contains('.') && !s.Contains('E')) s += ".0";
        return "(" + s + ")";
    }

    /// <param name="consts">name of the push constant (without "p.") → literal; used only with const.</param>
    public static string Step(string opts, IReadOnlyDictionary<string, string> consts)
    {
        bool shm = Has(opts, "shm"), pack = Has(opts, "pack"), cst = Has(opts, "const");
        var sb = new StringBuilder();
        sb.Append(pack ? PackHeader() : GpuIntWaterFused.Header);
        sb.Append(@"
layout(local_size_x = 16, local_size_y = 16, local_size_z = 1) in;
shared int smx[256];
shared int smy[256];
shared int smax;
shared int ssink;
");
        if (shm) sb.Append("shared int sv[256];\nshared float sz[256];\n");
        sb.Append(Functions());
        sb.Append(@"void main() {
    if (gl_WorkGroupID.x >= args[0]) return; // uniform per workgroup
    uint t = list[gl_WorkGroupID.x];
    int tx = int(t) % p.tilesX, ty = int(t) / p.tilesX;
    int lx = int(gl_LocalInvocationID.x), ly = int(gl_LocalInvocationID.y), li = ly * 16 + lx;
    int x = tx * 16 + lx, y = ty * 16 + ly;
    bool inside = x < p.nx && y < p.ny;
    int i = y * p.nx + x;
    if (lx == 0 && ly == 0) { smax = 0; ssink = 0; }
    int mE = 0, mS = 0, vi = 0; float zi = 0.0;
    if (inside) { vi = vin[i]; zi = z[i]; }
");
        if (shm) sb.Append("    sv[li] = vi; sz[li] = zi;\n    barrier();\n");
        sb.Append(@"    if (inside) {
        bool fr = freshOf(t);
        bool eastOk = x + 1 < p.nx && (lx + 1 < 16 || (proc[t + 1u] & 1u) != 0u);
        bool southOk = y + 1 < p.ny && (ly + 1 < 16 || (proc[t + uint(p.tilesX)] & 1u) != 0u);
        int vE = 0, vS = 0; float zE = 0.0, zS = 0.0;
");
        sb.Append(shm
            ? @"        if (eastOk) { if (lx + 1 < 16) { vE = sv[li + 1]; zE = sz[li + 1]; } else { vE = vin[i + 1]; zE = z[i + 1]; } }
        if (southOk) { if (ly + 1 < 16) { vS = sv[li + 16]; zS = sz[li + 16]; } else { vS = vin[i + p.nx]; zS = z[i + p.nx]; } }
"
            : @"        if (eastOk) { vE = vin[i + 1]; zE = z[i + 1]; }
        if (southOk) { vS = vin[i + p.nx]; zS = z[i + p.nx]; }
");
        sb.Append(pack
            ? @"        vec4 w = fr ? vec4(0.0) : qi[i];
        float qx = w.x, qy = w.y, rx = w.z, ry = w.w;
        if (eastOk) mE = face(qx, rx, zi, vi, zE, vE); else { qx = 0.0; rx = 0.0; }
        if (southOk) mS = face(qy, ry, zi, vi, zS, vS); else { qy = 0.0; ry = 0.0; }
        qo[i] = vec4(qx, qy, rx, ry);
"
            : @"        if (eastOk) { float q = fr ? 0.0 : qxi[i], r = fr ? 0.0 : rxi[i]; mE = face(q, r, zi, vi, zE, vE); qxo[i] = q; rxo[i] = r; }
        else { qxo[i] = 0.0; rxo[i] = 0.0; }
        if (southOk) { float q = fr ? 0.0 : qyi[i], r = fr ? 0.0 : ryi[i]; mS = face(q, r, zi, vi, zS, vS); qyo[i] = q; ryo[i] = r; }
        else { qyo[i] = 0.0; ryo[i] = 0.0; }
");
        sb.Append(@"    }
    smx[li] = mE; smy[li] = mS;
    barrier();
    if (inside) {
        int mW = 0, mN = 0;
        if (x > 0) {
            if (lx > 0) mW = smx[li - 1];
            else if ((proc[t - 1u] & 1u) != 0u) { uint o = t - 1u; bool fr = freshOf(o); ");
        sb.Append(pack ? "vec4 w = qi[i - 1]; float q = fr ? 0.0 : w.x, r = fr ? 0.0 : w.z;" : "float q = fr ? 0.0 : qxi[i - 1], r = fr ? 0.0 : rxi[i - 1];");
        sb.Append(@" mW = face(q, r, z[i - 1], vin[i - 1], zi, vi); }
        }
        if (y > 0) {
            if (ly > 0) mN = smy[li - 16];
            else if ((proc[t - uint(p.tilesX)] & 1u) != 0u) { uint o = t - uint(p.tilesX); bool fr = freshOf(o); ");
        sb.Append(pack ? "vec4 w = qi[i - p.nx]; float q = fr ? 0.0 : w.y, r = fr ? 0.0 : w.w;" : "float q = fr ? 0.0 : qyi[i - p.nx], r = fr ? 0.0 : ryi[i - p.nx];");
        sb.Append(@" mN = face(q, r, z[i - p.nx], vin[i - p.nx], zi, vi); }
        }
        int val = vi + mW + mN - mE - mS;
        if (x == p.nx - 1 && val > 0) { atomicAdd(ssink, val); val = 0; }
        if (x == 0 && y >= p.inY0 && y < p.inY1) { int u = stepUnits[p.k]; int cnt = p.inY1 - p.inY0; int kk = y - p.inY0; val += u / cnt + (kk < u % cnt ? 1 : 0); }
        vout[i] = val;
        atomicMax(smax, val);
    }
    barrier();
    if (lx == 0 && ly == 0) { tileMax[t] = smax; tileSink[t] += ssink; }
}");
        string src = sb.ToString();
        if (cst) src = Regex.Replace(src, @"\bp\.(\w+)\b", m => consts.TryGetValue(m.Groups[1].Value, out var lit) ? lit : m.Value);
        return src;
    }
}
