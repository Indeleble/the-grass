// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿agua en todo el mapa, mismo resultado a cualquier velocidad, hasta 10x (GPU o multirresolución)? / Fecha: 2026-11-27
// Candidate G: sparse explicit integer water on the GPU (compute shaders on a local RenderingDevice). Same algorithm as the CPU twin
// sim/IntWater.cs: 0.1 L units, per-face carry, donor cap of a quarter, gather update, 16×16 tiles, process list (active + halo)
// rebuilt every A substeps ON THE GPU (atomic append + indirect dispatch), substep count fixed per world step from the max depth read
// back at the end of the previous step. Starting point: prototypes/spike-terreno-agua-caminos/godot/GpuWater.cs (catalogue: «Agua en
// GPU», dense float32; known defects: dense, slower than sparse CPU, costly read-back).
using System.Diagnostics;
using Base;
using Godot;

namespace SpikeGodot;

public sealed class GpuIntWater : IGpuWater
{
    private const int TS = 16; // tile side = workgroup side

    private const string Header = @"#version 450
layout(set = 0, binding = 0, std430) restrict readonly buffer ZB { float z[]; };
layout(set = 0, binding = 1, std430) restrict buffer VB { int v[]; };
layout(set = 0, binding = 2, std430) restrict buffer QXB { float qx[]; };
layout(set = 0, binding = 3, std430) restrict buffer QYB { float qy[]; };
layout(set = 0, binding = 4, std430) restrict buffer RXB { float rx[]; };
layout(set = 0, binding = 5, std430) restrict buffer RYB { float ry[]; };
layout(set = 0, binding = 6, std430) restrict buffer MXB { int mx[]; };
layout(set = 0, binding = 7, std430) restrict buffer MYB { int my[]; };
layout(set = 0, binding = 8, std430) restrict buffer TMB { int tileMax[]; };
layout(set = 0, binding = 9, std430) restrict buffer PRB { uint proc[]; };
layout(set = 0, binding = 10, std430) restrict buffer LB { uint list[]; };
layout(set = 0, binding = 11, std430) restrict buffer AB { uint args[]; };
layout(set = 0, binding = 12, std430) restrict buffer SKB { int tileSink[]; };
layout(set = 0, binding = 13, std430) restrict readonly buffer SUB { int stepUnits[]; };
layout(set = 0, binding = 14, std430) restrict readonly buffer FB { uint forced[]; };
layout(push_constant, std430) uniform P {
    int nx; int ny; int tilesX; int tilesY;
    float dt; float dx; float g; float n2;
    float hmin; float toUnits; float uToD; float area;
    int activeU; int k; int inY0; int inY1;
    int firstAfterAct; int pad0; int pad1; int pad2;
} p;
";

    private const string ResetSrc = Header + @"
layout(local_size_x = 1, local_size_y = 1, local_size_z = 1) in;
void main() { args[0] = 0u; args[1] = 1u; args[2] = 1u; }";

    private const string ActivateSrc = Header + @"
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

    private const string FluxSrc = Header + @"
layout(local_size_x = 16, local_size_y = 16, local_size_z = 1) in;
void face(inout float q, inout float rem, out int mv, float zi, float di, int vi, float zj, int vj) {
    float dj = float(vj) * p.uToD, ei = zi + di, ej = zj + dj;
    float hf = max(ei, ej) - max(zi, zj);
    if (hf <= p.hmin) { q = 0.0; rem = 0.0; mv = 0; return; }
    float slope = (ej - ei) / p.dx;
    float qn = (q - p.g * hf * p.dt * slope) / (1.0 + p.g * p.dt * p.n2 * abs(q) / (hf * hf * pow(hf, 1.0 / 3.0)));
    float cap = (qn > 0.0 ? di : dj) * p.area / (4.0 * p.dx * p.dt);
    qn = clamp(qn, -cap, cap);
    q = qn;
    float tot = rem + qn * p.toUnits;
    int m = int(tot);
    int capU = (qn > 0.0 ? vi : vj) / 4;
    if (m > capU) { m = capU; rem = 0.0; } else if (m < -capU) { m = -capU; rem = 0.0; } else rem = tot - float(m);
    mv = m;
}
void main() {
    if (gl_WorkGroupID.x >= args[0]) return;
    uint t = list[gl_WorkGroupID.x];
    int tx = int(t) % p.tilesX, ty = int(t) / p.tilesX;
    int lx = int(gl_LocalInvocationID.x), ly = int(gl_LocalInvocationID.y);
    int x = tx * 16 + lx, y = ty * 16 + ly;
    if (x >= p.nx || y >= p.ny) return;
    int i = y * p.nx + x;
    bool fresh = p.firstAfterAct != 0 && (proc[t] & 2u) == 0u;
    int vi = v[i]; float zi = z[i], di = float(vi) * p.uToD;
    bool eastOk = x + 1 < p.nx && (lx + 1 < 16 || (proc[t + 1u] & 1u) != 0u);
    bool southOk = y + 1 < p.ny && (ly + 1 < 16 || (proc[t + uint(p.tilesX)] & 1u) != 0u);
    if (eastOk) { float q = fresh ? 0.0 : qx[i], r = fresh ? 0.0 : rx[i]; int m; face(q, r, m, zi, di, vi, z[i + 1], v[i + 1]); qx[i] = q; rx[i] = r; mx[i] = m; }
    else { qx[i] = 0.0; rx[i] = 0.0; mx[i] = 0; }
    if (southOk) { float q = fresh ? 0.0 : qy[i], r = fresh ? 0.0 : ry[i]; int m; face(q, r, m, zi, di, vi, z[i + p.nx], v[i + p.nx]); qy[i] = q; ry[i] = r; my[i] = m; }
    else { qy[i] = 0.0; ry[i] = 0.0; my[i] = 0; }
}";

    private const string VolumeSrc = Header + @"
layout(local_size_x = 16, local_size_y = 16, local_size_z = 1) in;
shared int smax;
shared int ssink;
void main() {
    if (gl_WorkGroupID.x >= args[0]) return; // uniform for the whole workgroup, before any barrier
    uint t = list[gl_WorkGroupID.x];
    int tx = int(t) % p.tilesX, ty = int(t) / p.tilesX;
    int lx = int(gl_LocalInvocationID.x), ly = int(gl_LocalInvocationID.y);
    int x = tx * 16 + lx, y = ty * 16 + ly;
    if (lx == 0 && ly == 0) { smax = 0; ssink = 0; }
    barrier();
    if (x < p.nx && y < p.ny) {
        int i = y * p.nx + x;
        bool westOk = x > 0 && (lx > 0 || (proc[t - 1u] & 1u) != 0u);
        bool northOk = y > 0 && (ly > 0 || (proc[t - uint(p.tilesX)] & 1u) != 0u);
        int val = v[i] + (westOk ? mx[i - 1] : 0) + (northOk ? my[i - p.nx] : 0) - mx[i] - my[i];
        if (x == p.nx - 1 && val > 0) { atomicAdd(ssink, val); val = 0; }
        if (x == 0 && y >= p.inY0 && y < p.inY1) { int u = stepUnits[p.k]; int cnt = p.inY1 - p.inY0; int kk = y - p.inY0; val += u / cnt + (kk < u % cnt ? 1 : 0); }
        v[i] = val;
        atomicMax(smax, val);
    }
    barrier();
    if (lx == 0 && ly == 0) { tileMax[t] = smax; tileSink[t] += ssink; }
}";

    private readonly RenderingDevice _rd;
    private readonly Rid[] _buf = new Rid[15];
    private readonly Rid _shR, _shA, _shF, _shV, _pR, _pA, _pF, _pV, _sR, _sA, _sF, _sV;
    public readonly int Nx, Ny, TilesX, TilesY, A, InY0, InY1, MaxSub;
    private readonly float Dx; private readonly AguaP P; private readonly double _unit, _area;
    private readonly int _activeU;
    private readonly byte[] _push = new byte[80];
    private double _inCarry;
    public string Device { get; }
    public long UnitsIn, UnitsOut, UnitsStart;
    public int MaxU;
    public int LastN { get; private set; }
    public int LastActive { get; private set; }
    public double LastRecordMs { get; private set; }
    public double LastGpuWaitMs { get; private set; }
    public double LastReadMs { get; private set; }

    public GpuIntWater(Grid g, AguaP p, int[] v0)
    {
        P = p; Nx = g.Nx; Ny = g.Ny; Dx = g.Cell; A = p.activacion_cada_subpasos;
        if (p.tamano_trozo != TS) throw new ArgumentException("GPU tile is 16");
        TilesX = (Nx + TS - 1) / TS; TilesY = (Ny + TS - 1) / TS;
        _unit = p.UnitM3; _area = (double)Dx * Dx; _activeU = (int)Math.Ceiling(p.profundidad_activa_m * _area / _unit);
        var inlet = Water2.InletCells(g); InY0 = inlet.Min() / Nx; InY1 = inlet.Max() / Nx + 1;
        if (InY1 - InY0 != inlet.Count) throw new InvalidOperationException("inlet not contiguous");
        MaxSub = (int)Math.Ceiling(p.paso_mundo_s / p.dt_min_s) + 1;
        _rd = RenderingServer.CreateLocalRenderingDevice();
        Device = _rd.GetDeviceName();
        _shR = Compile(ResetSrc); _shA = Compile(ActivateSrc); _shF = Compile(FluxSrc); _shV = Compile(VolumeSrc);
        _pR = _rd.ComputePipelineCreate(_shR); _pA = _rd.ComputePipelineCreate(_shA); _pF = _rd.ComputePipelineCreate(_shF); _pV = _rd.ComputePipelineCreate(_shV);
        long n = (long)Nx * Ny; int nt = TilesX * TilesY;
        var tileMax = new int[nt]; var forced = new uint[nt];
        for (long i = 0; i < n; i++) { int t = (int)((i / Nx / TS) * TilesX + (i % Nx) / TS); if (v0[i] > tileMax[t]) tileMax[t] = v0[i]; }
        foreach (int c in inlet) forced[(c / Nx / TS) * TilesX + (c % Nx) / TS] = 1;
        _buf[0] = Buf(Bytes(g.Z)); _buf[1] = Buf(Bytes(v0));
        for (int b = 2; b <= 7; b++) _buf[b] = Buf(new byte[n * 4]);
        _buf[8] = Buf(Bytes(tileMax)); _buf[9] = Buf(new byte[nt * 4]); _buf[10] = Buf(new byte[nt * 4]);
        _buf[11] = _rd.StorageBufferCreate(16, Bytes(new uint[] { 0, 1, 1, 0 }), RenderingDevice.StorageBufferUsage.Indirect);
        _buf[12] = Buf(new byte[nt * 4]); _buf[13] = Buf(new byte[MaxSub * 4]); _buf[14] = Buf(Bytes(forced));
        _sR = Set(_shR); _sA = Set(_shA); _sF = Set(_shF); _sV = Set(_shV);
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

    private Rid Set(Rid shader)
    {
        var u = new Godot.Collections.Array<RDUniform>();
        for (int b = 0; b < _buf.Length; b++) { var ru = new RDUniform { UniformType = RenderingDevice.UniformType.StorageBuffer, Binding = b }; ru.AddId(_buf[b]); u.Add(ru); }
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

    private void DispatchIndirect(long cl, Rid pipe, Rid set)
    {
        _rd.ComputeListBindComputePipeline(cl, pipe); _rd.ComputeListBindUniformSet(cl, set, 0);
        _rd.ComputeListSetPushConstant(cl, _push, (uint)_push.Length);
        if (UseIndirect) _rd.ComputeListDispatchIndirect(cl, _buf[11], 0); else _rd.ComputeListDispatch(cl, (uint)_groups, 1, 1);
        _rd.ComputeListAddBarrier(cl);
    }

    /// <summary>Indirect dispatch (count written by the activation) or a fixed number of workgroups that exit past the count.</summary>
    public static bool UseIndirect = true;
    /// <summary>Fixed launch: groups = min(tiles, factor·active of the previous step + margin); an overflow is detected and reported.</summary>
    public static double GroupsFactor = 0; public static int GroupsMargin = 256;
    private int _groups; public int Overflows { get; private set; }

    /// <summary>One world step: record, submit, wait, read back the per-tile summary (max units and outflow) and the active count.</summary>
    public void Advance(float worldDt, float q)
    {
        var sw = Stopwatch.StartNew();
        float hmax = (float)(MaxU * _unit / _area);
        int n = P.Substeps(worldDt, Dx, hmax); float dt = worldDt / n;
        var units = new int[n];
        for (int k = 0; k < n; k++) { if (q > 0) { _inCarry += (double)q * dt / _unit; long u = (long)Math.Floor(_inCarry); _inCarry -= u; units[k] = (int)u; UnitsIn += u; } }
        _rd.BufferUpdate(_buf[13], 0, (uint)(n * 4), Bytes(units));
        int nt = TilesX * TilesY;
        _groups = GroupsFactor <= 0 || LastActive == 0 ? nt : Math.Min(nt, (int)(GroupsFactor * LastActive) + GroupsMargin);
        // The activation writes the indirect arguments: it goes in its own compute list so that the render graph places the
        // storage-write -> indirect-read dependency between lists (inside one list the barrier only covers shader read/write).
        long cl = -1;
        for (int k = 0; k < n; k++)
        {
            bool first = k % A == 0;
            Push(dt, k, first);
            if (SeparateLists)
            {
                if (first)
                {
                    cl = _rd.ComputeListBegin(); Dispatch(cl, _pR, _sR, 1); _rd.ComputeListEnd();
                    cl = _rd.ComputeListBegin(); Dispatch(cl, _pA, _sA, (uint)((nt + 63) / 64)); _rd.ComputeListEnd();
                }
                cl = _rd.ComputeListBegin(); DispatchIndirect(cl, _pF, _sF); _rd.ComputeListEnd();
                cl = _rd.ComputeListBegin(); DispatchIndirect(cl, _pV, _sV); _rd.ComputeListEnd();
                continue;
            }
            if (first)
            {
                if (cl >= 0) _rd.ComputeListEnd();
                cl = _rd.ComputeListBegin(); Dispatch(cl, _pR, _sR, 1); Dispatch(cl, _pA, _sA, (uint)((nt + 63) / 64)); _rd.ComputeListEnd();
                cl = _rd.ComputeListBegin();
            }
            DispatchIndirect(cl, _pF, _sF);
            DispatchIndirect(cl, _pV, _sV);
        }
        if (!SeparateLists) _rd.ComputeListEnd();
        LastRecordMs = sw.Elapsed.TotalMilliseconds; sw.Restart();
        _rd.Submit(); _rd.Sync();
        LastGpuWaitMs = sw.Elapsed.TotalMilliseconds; sw.Restart();
        var tm = _rd.BufferGetData(_buf[8]); var sk = _rd.BufferGetData(_buf[12]); var ar = _rd.BufferGetData(_buf[11], 0, 4);
        _rd.BufferClear(_buf[12], 0, (uint)(nt * 4));
        LastReadMs = sw.Elapsed.TotalMilliseconds;
        var tmi = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, int>(tm); int mx = 0; foreach (var x in tmi) if (x > mx) mx = x; MaxU = mx;
        foreach (var x in System.Runtime.InteropServices.MemoryMarshal.Cast<byte, int>(sk)) UnitsOut += x;
        LastActive = (int)BitConverter.ToUInt32(ar, 0); LastN = n;
        if (!UseIndirect && LastActive > _groups) Overflows++;
    }

    public int[] ReadV(out double ms) { var sw = Stopwatch.StartNew(); var b = _rd.BufferGetData(_buf[1]); var v = new int[b.Length / 4]; Buffer.BlockCopy(b, 0, v, 0, b.Length); ms = sw.Elapsed.TotalMilliseconds; return v; }
    public float[] ReadF(int buf) { var b = _rd.BufferGetData(_buf[buf]); var v = new float[b.Length / 4]; Buffer.BlockCopy(b, 0, v, 0, b.Length); return v; }
    public ulong Hash() { var v = ReadV(out _); return Water2.Fnv(Water2.Fnv(Water2.Fnv(Water2.FnvSeed, v), ReadF(2)), ReadF(3)); }
    public long Imbalance() { var v = ReadV(out _); long s = 0; foreach (var x in v) s += x; return UnitsStart + UnitsIn - UnitsOut - s; }

    public static bool SeparateLists;

    public void Dispose()
    {
        foreach (var r in new[] { _sR, _sA, _sF, _sV, _pR, _pA, _pF, _pV, _shR, _shA, _shF, _shV }) _rd.FreeRid(r);
        foreach (var b in _buf) _rd.FreeRid(b);
        _rd.Dispose();
    }
}
