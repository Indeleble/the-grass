// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿agua en todo el mapa, mismo resultado a cualquier velocidad, hasta 10x (GPU o multirresolución)? / Fecha: 2026-11-27
// Candidate G, fused variant: one dispatch per substep does faces and volume. Each workgroup (a 16×16 tile) computes the east and
// south faces of its cells (it owns them and writes q and the carry), shares the moves in shared memory and recomputes the west /
// north faces of its border cells from the owner's inputs (same function, same inputs: same integer move, checked by the balance).
// V, q and the carry are double-buffered; the substep count of a world step is rounded up to even and the activation interval A is
// even, so at every activation the latest state is in buffer A for every tile (a tile is processed for whole windows). Same
// algorithm as the CPU twin with IntWater.EvenSubsteps = true.
using System.Diagnostics;
using Base;
using Godot;

namespace SpikeGodot;

public interface IGpuWater : IDisposable
{
    string Device { get; }
    int LastN { get; }
    int LastActive { get; }
    double LastRecordMs { get; }
    double LastGpuWaitMs { get; }
    double LastReadMs { get; }
    int Overflows { get; }
    void Advance(float worldDt, float q);
    int[] ReadV(out double ms);
    ulong Hash();
    long Imbalance();
}

public sealed class GpuIntWaterFused : IGpuWater
{
    internal const string Header = @"#version 450
layout(set = 0, binding = 0, std430) restrict readonly buffer ZB { float z[]; };
layout(set = 0, binding = 1, std430) restrict buffer VI { int vin[]; };
layout(set = 0, binding = 2, std430) restrict buffer VO { int vout[]; };
layout(set = 0, binding = 3, std430) restrict buffer QXI { float qxi[]; };
layout(set = 0, binding = 4, std430) restrict buffer QXO { float qxo[]; };
layout(set = 0, binding = 5, std430) restrict buffer QYI { float qyi[]; };
layout(set = 0, binding = 6, std430) restrict buffer QYO { float qyo[]; };
layout(set = 0, binding = 7, std430) restrict buffer RXI { float rxi[]; };
layout(set = 0, binding = 8, std430) restrict buffer RXO { float rxo[]; };
layout(set = 0, binding = 9, std430) restrict buffer RYI { float ryi[]; };
layout(set = 0, binding = 10, std430) restrict buffer RYO { float ryo[]; };
layout(set = 0, binding = 11, std430) restrict buffer TMB { int tileMax[]; };
layout(set = 0, binding = 12, std430) restrict buffer PRB { uint proc[]; };
layout(set = 0, binding = 13, std430) restrict buffer LB { uint list[]; };
layout(set = 0, binding = 14, std430) restrict buffer AB { uint args[]; };
layout(set = 0, binding = 15, std430) restrict buffer SKB { int tileSink[]; };
layout(set = 0, binding = 16, std430) restrict readonly buffer SUB { int stepUnits[]; };
layout(set = 0, binding = 17, std430) restrict readonly buffer FB { uint forced[]; };
layout(push_constant, std430) uniform P {
    int nx; int ny; int tilesX; int tilesY;
    float dt; float dx; float g; float n2;
    float hmin; float toUnits; float uToD; float area;
    int activeU; int k; int inY0; int inY1;
    int firstAfterAct; int pad0; int pad1; int pad2;
} p;
";

    internal const string ResetSrc = Header + @"
layout(local_size_x = 1, local_size_y = 1, local_size_z = 1) in;
void main() { args[0] = 0u; args[1] = 1u; args[2] = 1u; }";

    internal const string ActivateSrc = Header + @"
layout(local_size_x = 64, local_size_y = 1, local_size_z = 1) in;
bool act(int t) { return tileMax[t] > p.activeU || forced[t] != 0u; }
void main() {
    int t = int(gl_GlobalInvocationID.x);
    if (t >= p.tilesX * p.tilesY) return;
    int tx = t % p.tilesX, ty = t / p.tilesX;
    bool a = act(t) || (tx > 0 && act(t - 1)) || (tx + 1 < p.tilesX && act(t + 1)) || (ty > 0 && act(t - p.tilesX)) || (ty + 1 < p.tilesY && act(t + p.tilesX));
    uint old = proc[t] & 1u;
    proc[t] = (a ? 1u : 0u) | (old << 1);
    if (a) { uint idx = atomicAdd(args[0], 1u); list[idx] = uint(t); }
}";

    internal const string StepSrc = Header + @"
layout(local_size_x = 16, local_size_y = 16, local_size_z = 1) in;
shared int smx[256];
shared int smy[256];
shared int smax;
shared int ssink;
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
}
bool freshOf(uint t) { return p.firstAfterAct != 0 && (proc[t] & 2u) == 0u; }
void main() {
    if (gl_WorkGroupID.x >= args[0]) return; // uniform per workgroup
    uint t = list[gl_WorkGroupID.x];
    int tx = int(t) % p.tilesX, ty = int(t) / p.tilesX;
    int lx = int(gl_LocalInvocationID.x), ly = int(gl_LocalInvocationID.y), li = ly * 16 + lx;
    int x = tx * 16 + lx, y = ty * 16 + ly;
    bool inside = x < p.nx && y < p.ny;
    int i = y * p.nx + x;
    if (lx == 0 && ly == 0) { smax = 0; ssink = 0; }
    int mE = 0, mS = 0, vi = 0;
    if (inside) {
        bool fr = freshOf(t);
        vi = vin[i]; float zi = z[i];
        bool eastOk = x + 1 < p.nx && (lx + 1 < 16 || (proc[t + 1u] & 1u) != 0u);
        bool southOk = y + 1 < p.ny && (ly + 1 < 16 || (proc[t + uint(p.tilesX)] & 1u) != 0u);
        if (eastOk) { float q = fr ? 0.0 : qxi[i], r = fr ? 0.0 : rxi[i]; mE = face(q, r, zi, vi, z[i + 1], vin[i + 1]); qxo[i] = q; rxo[i] = r; }
        else { qxo[i] = 0.0; rxo[i] = 0.0; }
        if (southOk) { float q = fr ? 0.0 : qyi[i], r = fr ? 0.0 : ryi[i]; mS = face(q, r, zi, vi, z[i + p.nx], vin[i + p.nx]); qyo[i] = q; ryo[i] = r; }
        else { qyo[i] = 0.0; ryo[i] = 0.0; }
    }
    smx[li] = mE; smy[li] = mS;
    barrier();
    if (inside) {
        int mW = 0, mN = 0;
        if (x > 0) {
            if (lx > 0) mW = smx[li - 1];
            else if ((proc[t - 1u] & 1u) != 0u) { uint o = t - 1u; bool fr = freshOf(o); float q = fr ? 0.0 : qxi[i - 1], r = fr ? 0.0 : rxi[i - 1]; mW = face(q, r, z[i - 1], vin[i - 1], z[i], vi); }
        }
        if (y > 0) {
            if (ly > 0) mN = smy[li - 16];
            else if ((proc[t - uint(p.tilesX)] & 1u) != 0u) { uint o = t - uint(p.tilesX); bool fr = freshOf(o); float q = fr ? 0.0 : qyi[i - p.nx], r = fr ? 0.0 : ryi[i - p.nx]; mN = face(q, r, z[i - p.nx], vin[i - p.nx], z[i], vi); }
        }
        int val = vi + mW + mN - mE - mS;
        if (x == p.nx - 1 && val > 0) { atomicAdd(ssink, val); val = 0; }
        if (x == 0 && y >= p.inY0 && y < p.inY1) { int u = stepUnits[p.k]; int cnt = p.inY1 - p.inY0; int kk = y - p.inY0; val += u / cnt + (kk < u % cnt ? 1 : 0); }
        vout[i] = val;
        atomicMax(smax, val);
    }
    barrier();
    if (lx == 0 && ly == 0) { tileMax[t] = smax; tileSink[t] += ssink; }
}";

    private const int TS = 16;
    private readonly RenderingDevice _rd;
    private readonly Rid[] _buf = new Rid[18];
    private readonly Rid _shR, _shA, _shS, _pR, _pA, _pS, _sR, _sA, _sS0, _sS1;
    public readonly int Nx, Ny, TilesX, TilesY, A, InY0, InY1, MaxSub;
    private readonly float Dx; private readonly AguaP P; private readonly double _unit, _area; private readonly int _activeU;
    private readonly byte[] _push = new byte[80];
    private double _inCarry; private int _groups;
    public string Device { get; }
    public long UnitsIn, UnitsOut, UnitsStart;
    public int LastN { get; private set; }
    public int LastActive { get; private set; }
    public int MaxU, Overflows2;
    public int Overflows => Overflows2;
    public double LastRecordMs { get; private set; }
    public double LastGpuWaitMs { get; private set; }
    public double LastReadMs { get; private set; }

    public GpuIntWaterFused(Grid g, AguaP p, int[] v0)
    {
        P = p; Nx = g.Nx; Ny = g.Ny; Dx = g.Cell; A = p.activacion_cada_subpasos;
        if (p.tamano_trozo != TS || A % 2 != 0) throw new ArgumentException("GPU tile is 16 and A must be even");
        TilesX = (Nx + TS - 1) / TS; TilesY = (Ny + TS - 1) / TS;
        _unit = p.UnitM3; _area = (double)Dx * Dx; _activeU = (int)Math.Ceiling(p.profundidad_activa_m * _area / _unit);
        var inlet = Water2.InletCells(g); InY0 = inlet.Min() / Nx; InY1 = inlet.Max() / Nx + 1;
        MaxSub = (int)Math.Ceiling(p.paso_mundo_s / p.dt_min_s) + 2;
        _rd = RenderingServer.CreateLocalRenderingDevice(); Device = _rd.GetDeviceName();
        _shR = Compile(ResetSrc); _shA = Compile(ActivateSrc); _shS = Compile(StepSrc);
        _pR = _rd.ComputePipelineCreate(_shR); _pA = _rd.ComputePipelineCreate(_shA); _pS = _rd.ComputePipelineCreate(_shS);
        long n = (long)Nx * Ny; int nt = TilesX * TilesY;
        var tileMax = new int[nt]; var forced = new uint[nt];
        for (long i = 0; i < n; i++) { int t = (int)((i / Nx / TS) * TilesX + (i % Nx) / TS); if (v0[i] > tileMax[t]) tileMax[t] = v0[i]; }
        foreach (int c in inlet) forced[(c / Nx / TS) * TilesX + (c % Nx) / TS] = 1;
        _buf[0] = Buf(Bytes(g.Z)); _buf[1] = Buf(Bytes(v0)); _buf[2] = Buf(Bytes(v0));
        for (int b = 3; b <= 10; b++) _buf[b] = Buf(new byte[n * 4]);
        _buf[11] = Buf(Bytes(tileMax)); _buf[12] = Buf(new byte[nt * 4]); _buf[13] = Buf(new byte[nt * 4]);
        _buf[14] = Buf(Bytes(new uint[] { 0, 1, 1, 0 })); _buf[15] = Buf(new byte[nt * 4]); _buf[16] = Buf(new byte[MaxSub * 4]); _buf[17] = Buf(Bytes(forced));
        _sR = Set(_shR, false); _sA = Set(_shA, false); _sS0 = Set(_shS, false); _sS1 = Set(_shS, true);
        foreach (var u in v0) UnitsStart += u;
        MaxU = tileMax.Max();
    }

    private Rid Compile(string src)
    {
        var s = new RDShaderSource { Language = RenderingDevice.ShaderLanguage.Glsl, SourceCompute = src };
        var spirv = _rd.ShaderCompileSpirVFromSource(s);
        if (!string.IsNullOrEmpty(spirv.CompileErrorCompute)) throw new InvalidOperationException(spirv.CompileErrorCompute);
        return _rd.ShaderCreateFromSpirV(spirv);
    }
    private Rid Buf(byte[] data) => _rd.StorageBufferCreate((uint)data.Length, data);
    private static byte[] Bytes<T>(T[] a) where T : struct => System.Runtime.InteropServices.MemoryMarshal.AsBytes<T>(a).ToArray();

    /// <summary>Uniform set; swapped = true exchanges every in/out pair (odd substeps).</summary>
    private Rid Set(Rid shader, bool swapped)
    {
        var u = new Godot.Collections.Array<RDUniform>();
        for (int b = 0; b < _buf.Length; b++)
        {
            int src = b;
            if (swapped && b >= 1 && b <= 10) src = (b % 2 == 1) ? b + 1 : b - 1;
            var ru = new RDUniform { UniformType = RenderingDevice.UniformType.StorageBuffer, Binding = b }; ru.AddId(_buf[src]); u.Add(ru);
        }
        return _rd.UniformSetCreate(u, shader, 0);
    }

    private void Push(float dt, int k, bool first)
    {
        var s = new Span<byte>(_push);
        BitConverter.TryWriteBytes(s[0..], Nx); BitConverter.TryWriteBytes(s[4..], Ny); BitConverter.TryWriteBytes(s[8..], TilesX); BitConverter.TryWriteBytes(s[12..], TilesY);
        BitConverter.TryWriteBytes(s[16..], dt); BitConverter.TryWriteBytes(s[20..], Dx); BitConverter.TryWriteBytes(s[24..], P.g); BitConverter.TryWriteBytes(s[28..], P.manning_n * P.manning_n);
        BitConverter.TryWriteBytes(s[32..], P.profundidad_min_flujo_m); BitConverter.TryWriteBytes(s[36..], (float)(Dx * dt / _unit)); BitConverter.TryWriteBytes(s[40..], (float)(_unit / _area)); BitConverter.TryWriteBytes(s[44..], (float)_area);
        BitConverter.TryWriteBytes(s[48..], _activeU); BitConverter.TryWriteBytes(s[52..], k); BitConverter.TryWriteBytes(s[56..], InY0); BitConverter.TryWriteBytes(s[60..], InY1);
        BitConverter.TryWriteBytes(s[64..], first ? 1 : 0);
    }

    private void Dispatch(long cl, Rid pipe, Rid set, uint gx)
    {
        _rd.ComputeListBindComputePipeline(cl, pipe); _rd.ComputeListBindUniformSet(cl, set, 0);
        _rd.ComputeListSetPushConstant(cl, _push, (uint)_push.Length); _rd.ComputeListDispatch(cl, gx, 1, 1); _rd.ComputeListAddBarrier(cl);
    }

    public void Advance(float worldDt, float q)
    {
        var sw = Stopwatch.StartNew();
        int n = P.Substeps(worldDt, Dx, (float)(MaxU * _unit / _area)); n += n & 1; float dt = worldDt / n;
        var units = new int[n];
        for (int k = 0; k < n; k++) if (q > 0) { _inCarry += (double)q * dt / _unit; long u = (long)Math.Floor(_inCarry); _inCarry -= u; units[k] = (int)u; UnitsIn += u; }
        _rd.BufferUpdate(_buf[16], 0, (uint)(n * 4), Bytes(units));
        int nt = TilesX * TilesY;
        _groups = GpuIntWater.GroupsFactor <= 0 || LastActive == 0 ? nt : Math.Min(nt, (int)(GpuIntWater.GroupsFactor * LastActive) + GpuIntWater.GroupsMargin);
        long cl = _rd.ComputeListBegin();
        for (int k = 0; k < n; k++)
        {
            bool first = k % A == 0; Push(dt, k, first);
            if (first) { Dispatch(cl, _pR, _sR, 1); Dispatch(cl, _pA, _sA, (uint)((nt + 63) / 64)); }
            Dispatch(cl, _pS, (k & 1) == 0 ? _sS0 : _sS1, (uint)_groups);
        }
        _rd.ComputeListEnd();
        LastRecordMs = sw.Elapsed.TotalMilliseconds; sw.Restart();
        _rd.Submit(); _rd.Sync();
        LastGpuWaitMs = sw.Elapsed.TotalMilliseconds; sw.Restart();
        var tm = _rd.BufferGetData(_buf[11]); var sk = _rd.BufferGetData(_buf[15]); var ar = _rd.BufferGetData(_buf[14], 0, 4);
        _rd.BufferClear(_buf[15], 0, (uint)(nt * 4));
        LastReadMs = sw.Elapsed.TotalMilliseconds;
        int mx = 0; foreach (var x in System.Runtime.InteropServices.MemoryMarshal.Cast<byte, int>(tm)) if (x > mx) mx = x; MaxU = mx;
        foreach (var x in System.Runtime.InteropServices.MemoryMarshal.Cast<byte, int>(sk)) UnitsOut += x;
        LastActive = (int)BitConverter.ToUInt32(ar, 0); LastN = n;
        if (LastActive > _groups) Overflows2++;
    }

    public int[] ReadV(out double ms) { var sw = Stopwatch.StartNew(); var b = _rd.BufferGetData(_buf[1]); var v = new int[b.Length / 4]; Buffer.BlockCopy(b, 0, v, 0, b.Length); ms = sw.Elapsed.TotalMilliseconds; return v; }
    private float[] ReadF(int buf) { var b = _rd.BufferGetData(_buf[buf]); var v = new float[b.Length / 4]; Buffer.BlockCopy(b, 0, v, 0, b.Length); return v; }
    public ulong Hash() { var v = ReadV(out _); return Water2.Fnv(Water2.Fnv(Water2.Fnv(Water2.FnvSeed, v), ReadF(3)), ReadF(5)); }
    public long Imbalance() { var v = ReadV(out _); long s = 0; foreach (var x in v) s += x; return UnitsStart + UnitsIn - UnitsOut - s; }

    public void Dispose()
    {
        foreach (var r in new[] { _sR, _sA, _sS0, _sS1, _pR, _pA, _pS, _shR, _shA, _shS }) _rd.FreeRid(r);
        foreach (var b in _buf) _rd.FreeRid(b);
        _rd.Dispose();
    }
}
