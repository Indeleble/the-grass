// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿cabe G (agua GPU fusionada, despacho directo) con el render del juego, con lectura asíncrona, a 10x? / Fecha: 2026-11-27
// Candidate G (fused kernel of spike-agua-gpu-multirresolucion, same shader text) running either on the MAIN RenderingDevice (shares the
// frame with the game render; compute lists go into the frame graph, no Submit/Sync) or on a LOCAL one (isolated, as in spike 3).
// Read-back without blocking: each world step copies its tile summary (tile max, tile outflow, active count) into one buffer and asks
// for it with BufferGetDataAsync. Determinism does not depend on when the data arrives: step k fixes its substep count (and the number
// of workgroups launched) from the summary of step k − Lag, never from "the latest that arrived". If that summary is not there yet the
// step is not recorded in this frame (real time is lost, the result is the same). The local device runs the same rule with a sync read.
using System.Collections.Concurrent;
using System.Diagnostics;
using Base;
using Godot;

namespace SpikeGodot;

public sealed class GpuWaterRender : IDisposable
{
    private const string PaintSrc = @"#version 450
layout(local_size_x = 8, local_size_y = 8, local_size_z = 1) in;
layout(set = 0, binding = 0, std430) restrict readonly buffer ZB { float z[]; };
layout(set = 0, binding = 1, std430) restrict readonly buffer VB { int v[]; };
layout(set = 0, binding = 2, rgba32f) uniform restrict writeonly image2D outImg;
layout(push_constant, std430) uniform P { int nx; int ny; int f; float uToD; } p;
void main() {
    ivec2 o = ivec2(gl_GlobalInvocationID.xy);
    ivec2 sz = imageSize(outImg);
    if (o.x >= sz.x || o.y >= sz.y) return;
    float zs = 0.0, ds = 0.0, dmax = 0.0; int c = 0;
    for (int j = 0; j < p.f; j++) for (int i = 0; i < p.f; i++) {
        int x = o.x * p.f + i, y = o.y * p.f + j;
        if (x >= p.nx || y >= p.ny) continue;
        int k = y * p.nx + x; float d = float(v[k]) * p.uToD;
        zs += z[k]; ds += d; dmax = max(dmax, d); c++;
    }
    float zm = zs / float(max(c, 1)), dm = ds / float(max(c, 1));
    imageStore(outImg, o, vec4(zm + dm, dmax, zm, 0.0));
}";

    // spike-agua-optimizacion-tormenta (S9): rain of one world step, added at its start to the cells of the runoff mask (1 bit per
    // cell) in buffer A, with the tile max updated. Same as IntWater.Rain on the twin.
    private const string RainSrc = @"#version 450
layout(local_size_x = 16, local_size_y = 16, local_size_z = 1) in;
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

    public sealed record Summary(int MaxU, long Sink, int Active, int MaxFine = 0, int MaxTouched = 0);

    /// <summary>Kernel variant for the next instances: fused (G of the fourth spike), noreset, empty (profile), tb2, tb4;
    /// spike-agua-cfl-local-acequias: cfl&lt;m&gt; (local CFL by faces, factor m). The tile (8 or 16) comes from tamano_trozo.</summary>
    public static string Kernel = "fused";
    /// <summary>spike-agua-fotogramas-optimizacion: exact optimisations of the fused step (GOpt): any of shm, pack, const.</summary>
    public static string Opts = "";
    private readonly bool _pack;
    private readonly string _variant; private readonly bool _fusedLike; private readonly int _tbK; private long _win;

    // spike-agua-cfl-local-acequias: the tile (= workgroup) is a parameter (8 or 16); local CFL factor m (1 = off)
    private readonly int TS;
    private readonly int _cflM; private readonly bool _cflVel, _cflImplicit;
    // list capacity = cells (touched list, cm4) and 2·cells (fine faces): no overflow possible. The fine kernels loop over their list
    // (grid stride) with a fixed launch of FineGroups × 64 threads (2026-11-28, after the overflows of the lagged-size launch).
    private int FineCap;
    public static int FineGroups = 1024;
    public static int CflFromSubsteps = 0; // option D: 0 = always local CFL
    private Rid _shFa, _shFb, _pFa, _pFb, _sFa0, _sFa1, _sFb0, _sFb1, _shS2, _pS2, _sS20, _sS21;
    public int FineOverflows { get; private set; }
    public int LastCoarse { get; private set; }
    public int LastThrU { get; private set; } = -1;
    private readonly ConcurrentDictionary<long, int> _fineLog = new();
    private readonly RenderingDevice _rd;
    private readonly bool _local;
    private readonly Rid[] _buf;
    private readonly Rid _sum, _shR, _shA, _shS, _pR, _pA, _pS, _sR, _sA, _sS0, _sS1;
    private Rid _shP, _pP, _sP, _tex;
    public readonly int Nx, Ny, TilesX, TilesY, A, InY0, InY1, MaxSub, Lag;
    private readonly float Dx; private readonly AguaP P; private readonly double _unit, _area; private readonly int _activeU, _maxU0, _nt;
    private readonly byte[] _push = new byte[80];
    private double _inCarry; private int _groups, _paintF, _texW, _texH;
    private readonly ConcurrentDictionary<long, Summary> _ready = new();
    public string Device { get; }
    public long UnitsIn, UnitsStart, StepIndex;
    private long _unitsOut, _received;
    public long UnitsOut => Interlocked.Read(ref _unitsOut);
    public long Received => Interlocked.Read(ref _received);
    public int LastN { get; private set; }
    public int LastActive { get; private set; }
    public int Overflows { get; private set; }
    public double LastRecordMs { get; private set; }
    public double LastGpuWaitMs { get; private set; }
    public Rid PaintTexture => _tex;

    /// <param name="rd">null = local device (isolated); otherwise the main RenderingDevice.</param>
    public GpuWaterRender(RenderingDevice? rd, Grid g, AguaP p, int[] v0, int lag)
    {
        P = p; Nx = g.Nx; Ny = g.Ny; Dx = g.Cell; A = p.activacion_cada_subpasos; Lag = Math.Max(1, lag);
        TS = p.tamano_trozo;
        if ((TS != 16 && TS != 8) || A % 2 != 0 || A > TS) throw new ArgumentException("GPU tile is 8 or 16, A even and <= tile");
        // cfl<m> = local CFL, interleaved, depth rule only; cfl<m>v = plus the velocity rule (twin: cfl<m>-i-k0 / cfl<m>-i)
        // cfl<m>fi = local CFL with the fully implicit friction (parts 1 + 3)
        _cflM = GCfl.CflFactor(Kernel); _cflImplicit = _cflM > 1 && Kernel.Contains("fi"); _cflVel = Kernel.StartsWith("cfl") && Kernel.EndsWith("v");
        _buf = new Rid[_cflM > 1 ? 24 : 18];
        if (TS != 16 && Kernel is not ("fused" or "fi") && _cflM == 1) throw new ArgumentException("tile 8 only with fused or cfl kernels");
        TilesX = (Nx + TS - 1) / TS; TilesY = (Ny + TS - 1) / TS; _nt = TilesX * TilesY;
        _unit = p.UnitM3; _area = (double)Dx * Dx; _activeU = (int)Math.Ceiling(p.profundidad_activa_m * _area / _unit);
        var inlet = Water2.InletCells(g); InY0 = inlet.Min() / Nx; InY1 = inlet.Max() / Nx + 1;
        MaxSub = (int)Math.Ceiling(p.paso_mundo_s / p.dt_min_s) + 2;
        _local = rd == null;
        _rd = rd ?? RenderingServer.CreateLocalRenderingDevice(); Device = _rd.GetDeviceName();
        // spike-agua-optimizacion-tormenta (P2): kernel variant (GVariants). fused = the fourth spike's G.
        _variant = Kernel; _fusedLike = _variant is "fused" or "fi"; // fi = fused with fully implicit friction (part 3 in G)
        _tbK = _variant.StartsWith("tb") ? int.Parse(_variant[2..]) : 1;
        if (_tbK > 1 && (A % 2 != 0 || _tbK > TS)) throw new ArgumentException("TB needs K <= 16");
        string stepNoReset = GpuIntWaterFused.StepSrc.Replace("if (gl_WorkGroupID.x >= args[0]) return;", "if (gl_WorkGroupID.x >= args[p.pad1 == 0 ? 0 : 3]) return;");
        if (_cflM > 1)
        {
            _shR = Compile(GCfl.OnCflHeader(GpuIntWaterFused.ResetSrc)); _shA = Compile(GCfl.OnCflHeader(GpuIntWaterFused.ActivateSrc)); _shS = Compile(_cflImplicit ? GCfl.WithImplicitFriction(GCfl.CflStep(TS)) : GCfl.CflStep(TS));
            _shFa = Compile(_cflImplicit ? GCfl.WithImplicitFriction(GCfl.FineFace) : GCfl.FineFace); _shFb = Compile(GCfl.FineCell(TS));
            _pFa = _rd.ComputePipelineCreate(_shFa); _pFb = _rd.ComputePipelineCreate(_shFb);
            // option D: the plain fused step on the same bindings, for the steps below CflFromSubsteps. Safe to alternate: CflStep
            // rewrites flags of every active cell before the fine kernels read them, and the counters are cleared every step.
            string fusedOnCfl = GCfl.OnCflHeader(GCfl.FusedStep(TS));
            _shS2 = Compile(_cflImplicit ? GCfl.WithImplicitFriction(fusedOnCfl) : fusedOnCfl); _pS2 = _rd.ComputePipelineCreate(_shS2);
        }
        else
        {
            if (GCfl.FusedStep(16) != GpuIntWaterFused.StepSrc) throw new InvalidOperationException("FusedStep(16) must be the original text");
            _shR = Compile(GpuIntWaterFused.ResetSrc);
            _shA = Compile(_fusedLike ? GpuIntWaterFused.ActivateSrc : GVariants.ActivateNoResetSrc);
            if (Opts.Length > 0)
            {
                if (_variant != "fused" || TS != 16) throw new ArgumentException("opt= only with kernel=fused and tile 16");
                _pack = GOpt.Has(Opts, "pack");
                // literals taken from the very bytes that Push writes: the same float bits as the push constants
                Push(1f, 0, false);
                string I(int off) => BitConverter.ToInt32(_push, off).ToString(System.Globalization.CultureInfo.InvariantCulture);
                string Fl(int off) => GOpt.Lit(BitConverter.ToSingle(_push, off));
                var consts = new Dictionary<string, string>
                {
                    ["nx"] = I(0), ["ny"] = I(4), ["tilesX"] = I(8), ["tilesY"] = I(12), ["dx"] = Fl(20), ["g"] = Fl(24), ["n2"] = Fl(28),
                    ["hmin"] = Fl(32), ["uToD"] = Fl(40), ["area"] = Fl(44), ["activeU"] = I(48), ["inY0"] = I(56), ["inY1"] = I(60)
                };
                _shS = Compile(GOpt.Step(Opts, consts));
            }
            else
            _shS = Compile(_variant switch { "fused" => GCfl.FusedStep(TS), "fi" => GCfl.FusedStepImplicit(TS), "noreset" => stepNoReset, "empty" => GVariants.StepEmptySrc, _ => GVariants.StepTbSrc(_tbK) });
        }
        _pR = _rd.ComputePipelineCreate(_shR); _pA = _rd.ComputePipelineCreate(_shA); _pS = _rd.ComputePipelineCreate(_shS);
        long n = (long)Nx * Ny;
        var tileMax = new int[_nt]; var forced = new uint[_nt];
        for (long i = 0; i < n; i++) { int t = (int)((i / Nx / TS) * TilesX + (i % Nx) / TS); if (v0[i] > tileMax[t]) tileMax[t] = v0[i]; }
        foreach (int c in inlet) forced[(c / Nx / TS) * TilesX + (c % Nx) / TS] = 1;
        _buf[0] = Buf(Bytes(g.Z)); _buf[1] = Buf(Bytes(v0)); _buf[2] = Buf(Bytes(v0));
        // pack: q and carries of both faces in one vec4 per cell (3 = in, 4 = out); 5–10 are unused placeholders
        for (int b = 3; b <= 10; b++) _buf[b] = Buf(new byte[_pack ? (b <= 4 ? n * 16 : 16) : n * 4]);
        _buf[11] = Buf(Bytes(tileMax)); _buf[12] = Buf(new byte[_nt * 4]); _buf[13] = Buf(new byte[_nt * 4]);
        _buf[14] = Buf(Bytes(new uint[] { 0, 1, 1, 0 })); _buf[15] = Buf(new byte[_nt * 4]); _buf[16] = Buf(new byte[MaxSub * 4]); _buf[17] = Buf(Bytes(forced));
        if (_cflM > 1)
        {
            FineCap = (int)n;
            _buf[18] = Buf(new byte[n * 4]); _buf[19] = Buf(new byte[n * 8]); _buf[20] = Buf(new byte[n * 4]); _buf[21] = Buf(new byte[n * 8]); _buf[22] = Buf(new byte[32]); _buf[23] = Buf(new byte[n * 16]);
        }
        _sum = Buf(new byte[_nt * 8 + 16]);
        _sR = Set(_shR, false); _sA = Set(_shA, false); _sS0 = Set(_shS, false); _sS1 = Set(_shS, true);
        if (_cflM > 1) { _sFa0 = Set(_shFa, false); _sFa1 = Set(_shFa, true); _sFb0 = Set(_shFb, false); _sFb1 = Set(_shFb, true); _sS20 = Set(_shS2, false); _sS21 = Set(_shS2, true); }
        foreach (var u in v0) UnitsStart += u;
        _maxU0 = tileMax.Max();
    }

    /// <summary>Creates the render texture (RGBA32F, one texel per f×f cells: surface, max depth, bed) and its paint kernel.</summary>
    public Rid CreatePaintTarget(int f)
    {
        _paintF = f; _texW = (Nx + f - 1) / f; _texH = (Ny + f - 1) / f;
        var fmt = new RDTextureFormat
        {
            Format = RenderingDevice.DataFormat.R32G32B32A32Sfloat, Width = (uint)_texW, Height = (uint)_texH, Depth = 1, ArrayLayers = 1, Mipmaps = 1,
            TextureType = RenderingDevice.TextureType.Type2D,
            UsageBits = RenderingDevice.TextureUsageBits.StorageBit | RenderingDevice.TextureUsageBits.SamplingBit | RenderingDevice.TextureUsageBits.CanUpdateBit
        };
        _tex = _rd.TextureCreate(fmt, new RDTextureView());
        _shP = Compile(PaintSrc); _pP = _rd.ComputePipelineCreate(_shP);
        var u = new Godot.Collections.Array<RDUniform>();
        var u0 = new RDUniform { UniformType = RenderingDevice.UniformType.StorageBuffer, Binding = 0 }; u0.AddId(_buf[0]); u.Add(u0);
        var u1 = new RDUniform { UniformType = RenderingDevice.UniformType.StorageBuffer, Binding = 1 }; u1.AddId(_buf[1]); u.Add(u1);
        var u2 = new RDUniform { UniformType = RenderingDevice.UniformType.Image, Binding = 2 }; u2.AddId(_tex); u.Add(u2);
        _sP = _rd.UniformSetCreate(u, _shP, 0);
        return _tex;
    }

    private Rid _shRain, _pRain, _sRain, _maskBuf; private long _rainCells; private long _forceAllUntil = -1;
    public long UnitsRain;

    /// <summary>Runoff mask (cells that receive rain). Must be set before the first rainy step.</summary>
    public void SetRainMask(Func<int, int, bool> mask)
    {
        var bits = new uint[((long)Nx * Ny + 31) / 32]; _rainCells = 0;
        for (int y = 0; y < Ny; y++) for (int x = 0; x < Nx; x++) if (mask(x, y)) { long i = (long)y * Nx + x; bits[i >> 5] |= 1u << (int)(i & 31); _rainCells++; }
        _maskBuf = Buf(Bytes(bits));
        _shRain = Compile(TS == 16 ? RainSrc : GCfl.Rain(TS)); _pRain = _rd.ComputePipelineCreate(_shRain);
        var u = new Godot.Collections.Array<RDUniform>();
        foreach (var (b, rid) in new[] { (0, _buf[1]), (1, _buf[11]), (2, _maskBuf) }) { var ru = new RDUniform { UniformType = RenderingDevice.UniformType.StorageBuffer, Binding = b }; ru.AddId(rid); u.Add(ru); }
        _sRain = _rd.UniformSetCreate(u, _shRain, 0);
    }
    public long RainCells => _rainCells;

    // spike-agua-optimizacion-tormenta (P3): buildings as obstacles = raised surface height of their footprint cells (construccion/
    // edificios, regla 10, «cota elevada»). An edit is a list of (cell, new z) scattered into the bed buffer at the start of the next
    // world step, before its substeps. The water already in a cell stays there (its depth does not change, so neither does the CFL)
    // and leaves over the new top by the same face rule: the balance is exact by construction. Removing = writing the old z back.
    private const string EditZSrc = @"#version 450
layout(local_size_x = 64, local_size_y = 1, local_size_z = 1) in;
layout(set = 0, binding = 0, std430) restrict buffer ZB { float z[]; };
layout(set = 0, binding = 1, std430) restrict readonly buffer EB { uvec2 e[]; };
layout(push_constant, std430) uniform P { int n; int pad0; int pad1; int pad2; } p;
void main() { int k = int(gl_GlobalInvocationID.x); if (k >= p.n) return; z[e[k].x] = uintBitsToFloat(e[k].y); }";
    private Rid _shEdit, _pEdit, _sEdit, _editBuf; private int _pendingEdits; private const int MaxEdits = 1 << 16;

    /// <summary>Queues new bed heights for the next recorded step (call outside a compute list, before RecordStep).</summary>
    public void EditZ(int[] cells, float[] zNew)
    {
        if (!_editBuf.IsValid)
        {
            _editBuf = Buf(new byte[MaxEdits * 8]); _shEdit = Compile(EditZSrc); _pEdit = _rd.ComputePipelineCreate(_shEdit);
            var u = new Godot.Collections.Array<RDUniform>();
            foreach (var (b, rid) in new[] { (0, _buf[0]), (1, _editBuf) }) { var ru = new RDUniform { UniformType = RenderingDevice.UniformType.StorageBuffer, Binding = b }; ru.AddId(rid); u.Add(ru); }
            _sEdit = _rd.UniformSetCreate(u, _shEdit, 0);
        }
        if (cells.Length > MaxEdits) throw new ArgumentException("too many edits in one step");
        var e = new uint[cells.Length * 2];
        for (int k = 0; k < cells.Length; k++) { e[2 * k] = (uint)cells[k]; e[2 * k + 1] = BitConverter.SingleToUInt32Bits(zNew[k]); }
        _rd.BufferUpdate(_editBuf, 0, (uint)(e.Length * 4), Bytes(e));
        _pendingEdits = cells.Length;
    }

    private void RecordEdits(long cl)
    {
        var pc = new byte[16]; BitConverter.TryWriteBytes(pc.AsSpan(0), _pendingEdits);
        _rd.ComputeListBindComputePipeline(cl, _pEdit); _rd.ComputeListBindUniformSet(cl, _sEdit, 0); _rd.ComputeListSetPushConstant(cl, pc, (uint)pc.Length);
        _rd.ComputeListDispatch(cl, (uint)((_pendingEdits + 63) / 64), 1, 1); _rd.ComputeListAddBarrier(cl);
        _pendingEdits = 0;
    }

    /// <summary>Launch every tile for the next Lag steps: rain (or an edit) can activate tiles the lagged summary does not know about.
    /// Launching more groups never changes the result (early exit); launching fewer than the active list would.</summary>
    public void ForceAllTiles() => _forceAllUntil = StepIndex + Lag;

    private void RecordRain(long cl, int u)
    {
        var pc = new byte[16];
        BitConverter.TryWriteBytes(pc.AsSpan(0), Nx); BitConverter.TryWriteBytes(pc.AsSpan(4), Ny); BitConverter.TryWriteBytes(pc.AsSpan(8), TilesX); BitConverter.TryWriteBytes(pc.AsSpan(12), u);
        _rd.ComputeListBindComputePipeline(cl, _pRain); _rd.ComputeListBindUniformSet(cl, _sRain, 0); _rd.ComputeListSetPushConstant(cl, pc, (uint)pc.Length);
        _rd.ComputeListDispatch(cl, (uint)TilesX, (uint)TilesY, 1); _rd.ComputeListAddBarrier(cl);
        UnitsRain += (long)u * _rainCells;
    }

    /// <summary>Writes the latest water state into the render texture (buffer A holds it after every even world step).</summary>
    public void Paint()
    {
        var pc = new byte[16];
        BitConverter.TryWriteBytes(pc.AsSpan(0), Nx); BitConverter.TryWriteBytes(pc.AsSpan(4), Ny); BitConverter.TryWriteBytes(pc.AsSpan(8), _paintF); BitConverter.TryWriteBytes(pc.AsSpan(12), (float)(_unit / _area));
        long cl = _rd.ComputeListBegin();
        _rd.ComputeListBindComputePipeline(cl, _pP); _rd.ComputeListBindUniformSet(cl, _sP, 0); _rd.ComputeListSetPushConstant(cl, pc, (uint)pc.Length);
        _rd.ComputeListDispatch(cl, (uint)((_texW + 7) / 8), (uint)((_texH + 7) / 8), 1);
        _rd.ComputeListEnd();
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

    private void Push(float dt, int k, bool first, int kSub = 1, int counter = 0)
    {
        BitConverter.TryWriteBytes(_push.AsSpan(68), kSub); BitConverter.TryWriteBytes(_push.AsSpan(72), counter);
        var s = new Span<byte>(_push);
        BitConverter.TryWriteBytes(s[0..], Nx); BitConverter.TryWriteBytes(s[4..], Ny); BitConverter.TryWriteBytes(s[8..], TilesX); BitConverter.TryWriteBytes(s[12..], TilesY);
        BitConverter.TryWriteBytes(s[16..], dt); BitConverter.TryWriteBytes(s[20..], Dx); BitConverter.TryWriteBytes(s[24..], P.g); BitConverter.TryWriteBytes(s[28..], P.manning_n * P.manning_n);
        BitConverter.TryWriteBytes(s[32..], P.profundidad_min_flujo_m); BitConverter.TryWriteBytes(s[36..], (float)(Dx * dt / _unit)); BitConverter.TryWriteBytes(s[40..], (float)(_unit / _area)); BitConverter.TryWriteBytes(s[44..], (float)_area);
        BitConverter.TryWriteBytes(s[48..], _activeU); BitConverter.TryWriteBytes(s[52..], k); BitConverter.TryWriteBytes(s[56..], InY0); BitConverter.TryWriteBytes(s[60..], InY1);
        BitConverter.TryWriteBytes(s[64..], first ? 1 : 0);
    }

    public int MaxFineSeen { get; private set; }

    /// <summary>Push constants of the local-CFL kernels: pad0 = threshold (units), pad1 = counter set, pad2 = list capacity.</summary>
    private void PushCfl(float dt, int k, bool flag, int thrU, int set)
    {
        Push(dt, k, flag);
        BitConverter.TryWriteBytes(_push.AsSpan(68), thrU); BitConverter.TryWriteBytes(_push.AsSpan(72), set | (_cflVel ? 2 : 0)); BitConverter.TryWriteBytes(_push.AsSpan(76), FineCap);
    }

    private void Dispatch(long cl, Rid pipe, Rid set, uint gx)
    {
        _rd.ComputeListBindComputePipeline(cl, pipe); _rd.ComputeListBindUniformSet(cl, set, 0);
        _rd.ComputeListSetPushConstant(cl, _push, (uint)_push.Length); _rd.ComputeListDispatch(cl, gx, 1, 1); _rd.ComputeListAddBarrier(cl);
    }

    /// <summary>The summary that fixes step StepIndex has arrived (or is not needed yet).</summary>
    public bool CanRecord => StepIndex < Lag || _ready.ContainsKey(StepIndex - Lag);

    /// <summary>Records one world step. Main device: into the current frame, summary requested asynchronously. Local: submit, sync, read.</summary>
    public void RecordStep(float worldDt, float q, int rainUnits = 0)
    {
        var sw = Stopwatch.StartNew();
        int maxU = _maxU0, active = 0, maxFine = 0;
        if (StepIndex >= Lag) { var s = _ready[StepIndex - Lag]; maxU = s.MaxU; active = s.Active; maxFine = Math.Max(s.MaxFine, s.MaxTouched); _ready.TryRemove(StepIndex - Lag - 1, out _); }
        int n = P.Substeps(worldDt, Dx, (float)(maxU * _unit / _area)); n += n & 1;
        // spike-agua-cfl-local-acequias: local CFL. Same rule as CflWater: n_c = ceil(n_g / m) (even), threshold from dt_c
        int ng = n, mEff = 1, thrU = int.MaxValue;
        // option D (switch): the local CFL only when the global substep count (from the lagged summary: deterministic) reaches
        // CflFromSubsteps; below it the step runs the coarse kernel alone with no fine face (threshold = MaxValue)
        if (_cflM > 1 && ng >= CflFromSubsteps)
        {
            int nc = (ng + _cflM - 1) / _cflM; nc += nc & 1;
            if (nc < ng) { n = nc; mEff = _cflM; thrU = CflWater.ThresholdUnits(P, P.alfa_cfl, Dx, worldDt / nc, _unit); }
        }
        LastCoarse = n; LastThrU = thrU == int.MaxValue ? -1 : thrU;
        float dt = worldDt / n;
        uint fineGroups = (uint)FineGroups;
        if (mEff > 1) _fineLog[StepIndex] = FineCap;
        var units = new int[n];
        for (int k = 0; k < n; k++) if (q > 0) { _inCarry += (double)q * dt / _unit; long u = (long)Math.Floor(_inCarry); _inCarry -= u; units[k] = (int)u; UnitsIn += u; }
        _rd.BufferUpdate(_buf[16], 0, (uint)(n * 4), Bytes(units));
        if (rainUnits > 0) ForceAllTiles();
        _groups = GpuIntWater.GroupsFactor <= 0 || active == 0 || StepIndex < _forceAllUntil ? _nt : Math.Min(_nt, (int)(GpuIntWater.GroupsFactor * active) + GpuIntWater.GroupsMargin);
        _groupsLog[StepIndex] = _groups;
        if (!_local) _rd.CaptureTimestamp($"agua_ini:{StepIndex}");
        long cl = _rd.ComputeListBegin();
        if (_pendingEdits > 0) RecordEdits(cl);
        if (rainUnits > 0) RecordRain(cl, rainUnits);
        int cur = 0;
        if (_cflM > 1 && mEff == 1 && CflFromSubsteps > 0)
            for (int k = 0; k < n; k++)
            {
                bool first = k % A == 0; Push(dt, k, first);
                if (first) { Dispatch(cl, _pR, _sR, 1); Dispatch(cl, _pA, _sA, (uint)((_nt + 63) / 64)); }
                Dispatch(cl, _pS2, (k & 1) == 0 ? _sS20 : _sS21, (uint)_groups);
            }
        else if (_cflM > 1)
            for (int k = 0; k < n; k++)
            {
                bool first = k % A == 0; PushCfl(dt, k, first, thrU, k & 1);
                if (first) { Dispatch(cl, _pR, _sR, 1); Dispatch(cl, _pA, _sA, (uint)((_nt + 63) / 64)); PushCfl(dt, k, true, thrU, k & 1); }
                Dispatch(cl, _pS, (k & 1) == 0 ? _sS0 : _sS1, (uint)_groups);
                for (int f = 0; f < mEff; f++)
                {
                    // fine substeps: p.k = fine index f, p.inY0 = m (interleaving parts); firstAfterAct = last fine substep
                    PushCfl(dt / mEff, f, f == mEff - 1, thrU, k & 1); BitConverter.TryWriteBytes(_push.AsSpan(56), mEff);
                    Dispatch(cl, _pFa, (k & 1) == 0 ? _sFa0 : _sFa1, fineGroups);
                    Dispatch(cl, _pFb, (k & 1) == 0 ? _sFb0 : _sFb1, fineGroups);
                }
            }
        else if (_fusedLike)
            for (int k = 0; k < n; k++)
            {
                bool first = k % A == 0; Push(dt, k, first);
                if (first) { Dispatch(cl, _pR, _sR, 1); Dispatch(cl, _pA, _sA, (uint)((_nt + 63) / 64)); }
                Dispatch(cl, _pS, (k & 1) == 0 ? _sS0 : _sS1, (uint)_groups);
            }
        else
            for (int k = 0; k < n;)
            {
                // one activation window: no reset dispatch (alternating counters), then an EVEN number of dispatches of ≤ _tbK substeps
                // each, so the window ends in buffer A as in the fused kernel
                int len = Math.Min(A, n - k); cur = (int)(_win++ & 1);
                Push(dt, k, true, 0, cur); Dispatch(cl, _pA, _sA, (uint)((_nt + 63) / 64));
                int c = (len + _tbK - 1) / _tbK; if (c % 2 == 1) c++;
                int kk = k;
                for (int j = 0; j < c; j++)
                {
                    int sz = len / c + (j < len % c ? 1 : 0);
                    Push(dt, kk, j == 0, sz, cur); Dispatch(cl, _pS, j % 2 == 0 ? _sS0 : _sS1, (uint)_groups); kk += sz;
                }
                k += len;
            }
        _rd.ComputeListEnd();
        _rd.BufferCopy(_buf[11], _sum, 0, 0, (uint)(_nt * 4));
        _rd.BufferCopy(_buf[15], _sum, 0, (uint)(_nt * 4), (uint)(_nt * 4));
        _rd.BufferCopy(_buf[14], _sum, (uint)(cur * 12), (uint)(_nt * 8), 4);
        _rd.BufferClear(_buf[15], 0, (uint)(_nt * 4));
        if (_cflM > 1) { _rd.BufferCopy(_buf[22], _sum, 16, (uint)(_nt * 8 + 4), 8); _rd.BufferClear(_buf[22], 0, 32); }
        long step = StepIndex;
        LastRecordMs = sw.Elapsed.TotalMilliseconds;
        if (_local)
        {
            sw.Restart(); _rd.Submit(); _rd.Sync(); LastGpuWaitMs = sw.Elapsed.TotalMilliseconds;
            OnSummary(step, _rd.BufferGetData(_sum));
        }
        else
        {
            _rd.BufferGetDataAsync(_sum, Callable.From((byte[] d) => OnSummary(step, d)));
            _rd.CaptureTimestamp("agua_fin");
        }
        LastN = n; LastActive = active; StepIndex++;
    }

    private void OnSummary(long step, byte[] d)
    {
        var ints = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, int>(d);
        int mx = 0; for (int t = 0; t < _nt; t++) if (ints[t] > mx) mx = ints[t];
        long sink = 0; for (int t = _nt; t < 2 * _nt; t++) sink += ints[t];
        int active = ints[2 * _nt];
        if (_groupsLog.TryRemove(step, out int launched) && active > launched) Overflows++;
        int mf = 0, mt = 0;
        if (_cflM > 1)
        {
            mf = ints[2 * _nt + 1]; mt = ints[2 * _nt + 2];
            if (_fineLog.TryRemove(step, out int ft) && (mt > ft || mf > 2 * ft)) FineOverflows++; // capacity check only (cannot happen)
            MaxFineSeen = Math.Max(MaxFineSeen, Math.Max(mf, mt));
        }
        _ready[step] = new Summary(mx, sink, active, mf, mt);
        Interlocked.Add(ref _unitsOut, sink); Interlocked.Increment(ref _received);
    }

    // workgroups launched per step, to detect a launch smaller than the active list (tiles would be skipped)
    private readonly ConcurrentDictionary<long, int> _groupsLog = new();

    /// <summary>Asks for the full water sheet (V, 4 bytes per cell) without blocking; the callback gets the bytes some frames later.</summary>
    public void RequestFullAsync(Action<byte[]> done) => _rd.BufferGetDataAsync(_buf[1], Callable.From((byte[] d) => done(d)));

    public int[] ReadV() { var b = _rd.BufferGetData(_buf[1]); var v = new int[b.Length / 4]; Buffer.BlockCopy(b, 0, v, 0, b.Length); return v; }
    /// <summary>Face discharges of the current state (m²/s): x faces (cell i → i+1) and y faces (i → i+Nx).</summary>
    public float[] ReadQx() => _pack ? ReadPacked(0) : ReadF(3);
    public float[] ReadQy() => _pack ? ReadPacked(1) : ReadF(5);
    private float[] ReadF(int buf) { var b = _rd.BufferGetData(_buf[buf]); var v = new float[b.Length / 4]; Buffer.BlockCopy(b, 0, v, 0, b.Length); return v; }
    private float[] ReadPacked(int comp) { var all = ReadF(3); var v = new float[all.Length / 4]; for (int i = 0; i < v.Length; i++) v[i] = all[4 * i + comp]; return v; }
    public ulong Hash() => Water2.Fnv(Water2.Fnv(Water2.Fnv(Water2.FnvSeed, ReadV()), ReadQx()), ReadQy());

    // spike-agua-fotogramas-optimizacion (W4): one world step recorded over several frames. BeginStep fixes the substep count from the
    // lagged summary exactly as RecordStep; RecordChunk records the next substeps (a multiple of the activation window, so every chunk
    // starts with an activation and ends with the state in buffer A) and, after the last one, the summary copies and the async request.
    // The dispatch sequence is the one of RecordStep cut into compute lists: where it is cut cannot change the result.
    private bool _open; private int _sN, _sK, _sRainU; private float _sDt;
    public bool StepOpen => _open;
    public int OpenGroups => _groups;
    public bool OpenRain => _sRainU > 0;

    public void BeginStep(float worldDt, float q, int rainUnits = 0)
    {
        if (!_fusedLike || _cflM > 1 || _local || _open) throw new InvalidOperationException("split: fused kernel on the main device, one step at a time");
        int maxU = _maxU0, active = 0;
        if (StepIndex >= Lag) { var s = _ready[StepIndex - Lag]; maxU = s.MaxU; active = s.Active; _ready.TryRemove(StepIndex - Lag - 1, out _); }
        int n = P.Substeps(worldDt, Dx, (float)(maxU * _unit / _area)); n += n & 1;
        LastCoarse = n; LastThrU = -1;
        float dt = worldDt / n;
        var units = new int[n];
        for (int k = 0; k < n; k++) if (q > 0) { _inCarry += (double)q * dt / _unit; long u = (long)Math.Floor(_inCarry); _inCarry -= u; units[k] = (int)u; UnitsIn += u; }
        _rd.BufferUpdate(_buf[16], 0, (uint)(n * 4), Bytes(units));
        if (rainUnits > 0) ForceAllTiles();
        _groups = GpuIntWater.GroupsFactor <= 0 || active == 0 || StepIndex < _forceAllUntil ? _nt : Math.Min(_nt, (int)(GpuIntWater.GroupsFactor * active) + GpuIntWater.GroupsMargin);
        _groupsLog[StepIndex] = _groups;
        _sN = n; _sK = 0; _sDt = dt; _sRainU = rainUnits; _open = true; LastN = n; LastActive = active;
    }

    /// <summary>Records up to maxSub substeps of the open step into this frame; returns how many.</summary>
    public int RecordChunk(int maxSub)
    {
        // even chunks (state back in buffer A); a chunk may start in the middle of an activation window: `first` depends on k alone
        int len = Math.Min(Math.Max(2, maxSub / 2 * 2), _sN - _sK);
        _rd.CaptureTimestamp($"agua_ini:{StepIndex}:{len}:{_groups}:{(_sRainU > 0 ? 1 : 0)}");
        long cl = _rd.ComputeListBegin();
        if (_sK == 0)
        {
            if (_pendingEdits > 0) RecordEdits(cl);
            if (_sRainU > 0) RecordRain(cl, _sRainU);
        }
        for (int k = _sK; k < _sK + len; k++)
        {
            bool first = k % A == 0; Push(_sDt, k, first);
            if (first) { Dispatch(cl, _pR, _sR, 1); Dispatch(cl, _pA, _sA, (uint)((_nt + 63) / 64)); }
            Dispatch(cl, _pS, (k & 1) == 0 ? _sS0 : _sS1, (uint)_groups);
        }
        _rd.ComputeListEnd();
        _sK += len;
        if (_sK == _sN)
        {
            _rd.BufferCopy(_buf[11], _sum, 0, 0, (uint)(_nt * 4));
            _rd.BufferCopy(_buf[15], _sum, 0, (uint)(_nt * 4), (uint)(_nt * 4));
            _rd.BufferCopy(_buf[14], _sum, 0, (uint)(_nt * 8), 4);
            _rd.BufferClear(_buf[15], 0, (uint)(_nt * 4));
            long step = StepIndex;
            _rd.BufferGetDataAsync(_sum, Callable.From((byte[] d) => OnSummary(step, d)));
            _open = false; StepIndex++;
        }
        _rd.CaptureTimestamp("agua_fin");
        return len;
    }
    public long Imbalance() { var v = ReadV(); long s = 0; foreach (var x in v) s += x; return UnitsStart + UnitsIn + UnitsRain - UnitsOut - s; }

    public void Dispose()
    {
        foreach (var r in new[] { _sR, _sA, _sS0, _sS1, _pR, _pA, _pS, _shR, _shA, _shS }) _rd.FreeRid(r);
        if (_cflM > 1) foreach (var r in new[] { _sFa0, _sFa1, _sFb0, _sFb1, _pFa, _pFb, _shFa, _shFb, _sS20, _sS21, _pS2, _shS2 }) _rd.FreeRid(r);
        if (_tex.IsValid) foreach (var r in new[] { _sP, _pP, _shP, _tex }) _rd.FreeRid(r);
        if (_sRain.IsValid) foreach (var r in new[] { _sRain, _pRain, _shRain, _maskBuf }) _rd.FreeRid(r);
        if (_sEdit.IsValid) foreach (var r in new[] { _sEdit, _pEdit, _shEdit, _editBuf }) _rd.FreeRid(r);
        foreach (var b in _buf) _rd.FreeRid(b);
        _rd.FreeRid(_sum);
        if (_local) _rd.Dispose();
    }
}
