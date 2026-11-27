// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿pueden terreno, agua y caminos funcionar juntos? / Fecha: 2026-11-27
using System.Diagnostics;
using Godot;
using Spike;

namespace SpikeGodot;

/// <summary>Option A3: the same local-inertial kernels as Spike.Water, as compute shaders on a local RenderingDevice.</summary>
public sealed class GpuWater : IDisposable
{
    private const string Common = @"#version 450
layout(local_size_x = 16, local_size_y = 16, local_size_z = 1) in;
layout(set = 0, binding = 0, std430) restrict buffer ZB { float z[]; };
layout(set = 0, binding = 1, std430) restrict buffer DB { float d[]; };
layout(set = 0, binding = 2, std430) restrict buffer QXB { float qx[]; };
layout(set = 0, binding = 3, std430) restrict buffer QYB { float qy[]; };
layout(push_constant, std430) uniform P {
    int nx; int ny; float dx; float dt;
    float g; float n2; float hmin; float inAdd;
    int inY0; int inY1; int outY0; int outY1;
    float k; float pad0; float pad1; float pad2;
} p;
";

    private const string FluxSrc = Common + @"
float face(float q, float zi, float di, float zj, float dj) {
    float ei = zi + di, ej = zj + dj;
    float hf = max(ei, ej) - max(zi, zj);
    if (hf <= p.hmin) return 0.0;
    float slope = (ej - ei) / p.dx;
    float fr = 1.0 + p.g * p.dt * p.n2 * abs(q) / (hf * hf * pow(hf, 1.0 / 3.0));
    float qn = (q - p.g * hf * p.dt * slope) / fr;
    float donor = qn > 0.0 ? di : dj;
    float cap = donor * p.dx / (4.0 * p.dt);
    return clamp(qn, -cap, cap);
}
void main() {
    int x = int(gl_GlobalInvocationID.x), y = int(gl_GlobalInvocationID.y);
    if (x >= p.nx || y >= p.ny) return;
    int i = y * p.nx + x;
    float zi = z[i], di = d[i];
    qx[i] = (x + 1 < p.nx) ? face(qx[i], zi, di, z[i + 1], d[i + 1]) : 0.0;
    qy[i] = (y + 1 < p.ny) ? face(qy[i], zi, di, z[i + p.nx], d[i + p.nx]) : 0.0;
}";

    private const string DepthSrc = Common + @"
void main() {
    int x = int(gl_GlobalInvocationID.x), y = int(gl_GlobalInvocationID.y);
    if (x >= p.nx || y >= p.ny) return;
    int i = y * p.nx + x;
    float inflow = (x > 0 ? qx[i - 1] : 0.0) + (y > 0 ? qy[i - p.nx] : 0.0);
    float outflow = qx[i] + qy[i];
    float v = d[i] + p.k * (inflow - outflow);
    if (v < 0.0) v = 0.0;
    if (x == 0 && y >= p.inY0 && y < p.inY1) v += p.inAdd;
    if (x == p.nx - 1 && y >= p.outY0 && y < p.outY1) v = 0.0;
    d[i] = v;
}";

    private readonly RenderingDevice _rd;
    private readonly Rid _shaderF, _shaderD, _pipeF, _pipeD, _setF, _setD, _bZ, _bD, _bQx, _bQy;
    private readonly int _nx, _ny;
    private readonly byte[] _push = new byte[64];
    public readonly string Gpu;

    public GpuWater(Terrain t, Water refWater)
    {
        _nx = t.Nx; _ny = t.Ny;
        _rd = RenderingServer.CreateLocalRenderingDevice();
        Gpu = _rd.GetDeviceName();
        _shaderF = Compile(FluxSrc); _shaderD = Compile(DepthSrc);
        _pipeF = _rd.ComputePipelineCreate(_shaderF); _pipeD = _rd.ComputePipelineCreate(_shaderD);
        long n = (long)_nx * _ny;
        _bZ = Buf(ToBytes(t.Z)); _bD = Buf(new byte[n * 4]); _bQx = Buf(new byte[n * 4]); _bQy = Buf(new byte[n * 4]);
        _setF = Set(_shaderF); _setD = Set(_shaderD);
        InY0 = refWater.InletCells.Min() / _nx; InY1 = refWater.InletCells.Max() / _nx + 1;
        OutY0 = refWater.OutletCells.Min() / _nx; OutY1 = refWater.OutletCells.Max() / _nx + 1;
        InletCount = refWater.InletCount;
    }

    public int InY0, InY1, OutY0, OutY1, InletCount;

    private Rid Compile(string src)
    {
        var s = new RDShaderSource { Language = RenderingDevice.ShaderLanguage.Glsl, SourceCompute = src };
        var spirv = _rd.ShaderCompileSpirVFromSource(s);
        if (!string.IsNullOrEmpty(spirv.CompileErrorCompute)) throw new InvalidOperationException(spirv.CompileErrorCompute);
        return _rd.ShaderCreateFromSpirV(spirv);
    }

    private Rid Buf(byte[] data) => _rd.StorageBufferCreate((uint)data.Length, data);

    private Rid Set(Rid shader)
    {
        var u = new Godot.Collections.Array<RDUniform>();
        Rid[] bufs = { _bZ, _bD, _bQx, _bQy };
        for (int b = 0; b < 4; b++) { var ru = new RDUniform { UniformType = RenderingDevice.UniformType.StorageBuffer, Binding = b }; ru.AddId(bufs[b]); u.Add(ru); }
        return _rd.UniformSetCreate(u, shader, 0);
    }

    private static byte[] ToBytes(float[] f) { var b = new byte[f.Length * 4]; Buffer.BlockCopy(f, 0, b, 0, b.Length); return b; }

    private void Push(float dx, float dt, AguaParams a, float inAdd)
    {
        var s = new Span<byte>(_push);
        BitConverter.TryWriteBytes(s[0..], _nx); BitConverter.TryWriteBytes(s[4..], _ny);
        BitConverter.TryWriteBytes(s[8..], dx); BitConverter.TryWriteBytes(s[12..], dt);
        BitConverter.TryWriteBytes(s[16..], a.g); BitConverter.TryWriteBytes(s[20..], a.manning_n * a.manning_n);
        BitConverter.TryWriteBytes(s[24..], a.profundidad_min_flujo_m); BitConverter.TryWriteBytes(s[28..], inAdd);
        BitConverter.TryWriteBytes(s[32..], InY0); BitConverter.TryWriteBytes(s[36..], InY1);
        BitConverter.TryWriteBytes(s[40..], OutY0); BitConverter.TryWriteBytes(s[44..], OutY1);
        BitConverter.TryWriteBytes(s[48..], dt / dx);
    }

    /// <summary>Records and submits `steps` substeps with a constant dt, then waits. Returns wall ms.</summary>
    public double Run(int steps, float dx, float dt, float qIn, AguaParams a)
    {
        float inAdd = qIn * dt / (InletCount * dx * dx);
        Push(dx, dt, a, inAdd);
        uint gx = (uint)((_nx + 15) / 16), gy = (uint)((_ny + 15) / 16);
        var sw = Stopwatch.StartNew();
        int batch = 64; int done = 0;
        while (done < steps)
        {
            int n = Math.Min(batch, steps - done);
            long cl = _rd.ComputeListBegin();
            for (int k = 0; k < n; k++)
            {
                _rd.ComputeListBindComputePipeline(cl, _pipeF); _rd.ComputeListBindUniformSet(cl, _setF, 0);
                _rd.ComputeListSetPushConstant(cl, _push, (uint)_push.Length); _rd.ComputeListDispatch(cl, gx, gy, 1);
                _rd.ComputeListAddBarrier(cl);
                _rd.ComputeListBindComputePipeline(cl, _pipeD); _rd.ComputeListBindUniformSet(cl, _setD, 0);
                _rd.ComputeListSetPushConstant(cl, _push, (uint)_push.Length); _rd.ComputeListDispatch(cl, gx, gy, 1);
                _rd.ComputeListAddBarrier(cl);
            }
            _rd.ComputeListEnd();
            _rd.Submit(); _rd.Sync();
            done += n;
        }
        return sw.Elapsed.TotalMilliseconds;
    }

    public float[] ReadDepth(out double ms)
    {
        var sw = Stopwatch.StartNew();
        var bytes = _rd.BufferGetData(_bD);
        var f = new float[bytes.Length / 4]; Buffer.BlockCopy(bytes, 0, f, 0, bytes.Length);
        ms = sw.Elapsed.TotalMilliseconds; return f;
    }

    public double ReadPartial(uint offsetBytes, uint sizeBytes)
    {
        var sw = Stopwatch.StartNew(); _ = _rd.BufferGetData(_bD, offsetBytes, sizeBytes); return sw.Elapsed.TotalMilliseconds;
    }

    public void Dispose() { _rd.Free(); }
}
