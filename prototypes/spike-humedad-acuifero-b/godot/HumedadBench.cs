// SPIKE — NO PARA PRODUCCIÓN
// Pregunta: SP-7b (N3 hash GPU = gemela, N4 coste por subpaso, T3 coste de la tormenta). Fecha: 2026-12-01
// HumedadGpu: the moisture kernels of humedad.glsl on a local RenderingDevice (isolated, Submit + Sync) or on the MAIN one
// (recorded into the frame next to G; used by RenderBench for the A1/A2 calendar). Bench: local device only.
using System.Diagnostics;
using Base;
using Godot;

namespace SpikeGodot;

public sealed class HumedadGpu : IDisposable
{
    public const int Kernels = 7;
    private readonly RenderingDevice _rd;
    private readonly bool _local;
    private readonly Rid[] _sh = new Rid[Kernels], _pipe = new Rid[Kernels], _set = new Rid[Kernels];
    private readonly Rid[] _buf = new Rid[25];
    public readonly int W, H;
    public string Device => _rd.GetDeviceName();
    public int Chunks => ((W + 15) / 16) * ((H + 15) / 16);
    public uint PhotoBytes => (uint)((W * H + 1) / 2 * 4);

    public HumedadGpu(RenderingDevice? rd, Celdas c)
    {
        W = c.W; H = c.H; _local = rd == null;
        _rd = rd ?? RenderingServer.CreateLocalRenderingDevice() ?? throw new InvalidOperationException("no local RenderingDevice (headless?)");
        string src = System.IO.File.ReadAllText(ProjectSettings.GlobalizePath("res://humedad.glsl"));
        for (int k = 0; k < Kernels; k++)
        {
            var s = new RDShaderSource { Language = RenderingDevice.ShaderLanguage.Glsl, SourceCompute = $"#version 450\n#define KERNEL {k}\n" + src };
            var spirv = _rd.ShaderCompileSpirVFromSource(s);
            if (!string.IsNullOrEmpty(spirv.CompileErrorCompute)) throw new InvalidOperationException($"kernel {k}: " + spirv.CompileErrorCompute);
            _sh[k] = _rd.ShaderCreateFromSpirV(spirv);
            _pipe[k] = _rd.ComputePipelineCreate(_sh[k]);
        }
        uint[][] u = { c.Wmax, c.Wc, c.Wsec, c.Kinf, c.Kperc, c.Klat, c.Cob, c.CobOr, c.Tpl, c.Fcam, c.Ws, c.RestoLib };
        for (int b = 0; b < u.Length; b++) _buf[b] = Buf(Bytes(u[b]));
        _buf[12] = Buf(Bytes(c.Lam));
        for (int b = 13; b <= 18; b++) _buf[b] = b == 17 ? Buf(Bytes(c.Pday)) : Buf(new byte[c.N * 4]);
        _buf[19] = Buf(new byte[Chunks * 4]);
        _buf[20] = Buf(Bytes(Tablas.ParaGpu()));
        _buf[21] = Buf(Bytes(c.RestoInf)); _buf[22] = Buf(Bytes(c.Pend)); _buf[23] = Buf(Bytes(c.Pend0));
        _buf[24] = Buf(new byte[PhotoBytes]);
        for (int k = 0; k < Kernels; k++)
        {
            var arr = new Godot.Collections.Array<RDUniform>();
            for (int b = 0; b < _buf.Length; b++) { var ru = new RDUniform { UniformType = RenderingDevice.UniformType.StorageBuffer, Binding = b }; ru.AddId(_buf[b]); arr.Add(ru); }
            _set[k] = _rd.UniformSetCreate(arr, _sh[k], 0);
        }
    }

    private Rid Buf(byte[] d) => _rd.StorageBufferCreate((uint)d.Length, d);
    private static byte[] Bytes(Array a) { var b = new byte[Buffer.ByteLength(a)]; Buffer.BlockCopy(a, 0, b, 0, b.Length); return b; }

    private byte[] Push(Globales g, uint dtQ, bool primero, uint a0 = 0, uint a1 = 0, uint a2 = 1)
    {
        var p = new uint[] { (uint)W, (uint)H, dtQ, primero ? 1u : 0u, (uint)g.Et0, (uint)g.SombraQ, (uint)g.FtrQ, (uint)g.MejoraQ, g.Flags, a0, a1, a2 };
        return Bytes(p);
    }

    private void Dispatch(long cl, int k, byte[] push, uint gx, uint gy)
    {
        _rd.ComputeListBindComputePipeline(cl, _pipe[k]);
        _rd.ComputeListBindUniformSet(cl, _set[k], 0);
        _rd.ComputeListSetPushConstant(cl, push, (uint)push.Length);
        _rd.ComputeListDispatch(cl, gx, gy, 1);
        _rd.ComputeListAddBarrier(cl);
    }
    private uint Gx => (uint)((W + 15) / 16);
    private uint Gy => (uint)((H + 15) / 16);

    // ---- recording (inside a compute list the caller opened)
    public void Substep(long cl, Globales g, uint dtQ, bool primero) { Dispatch(cl, 0, Push(g, dtQ, primero), Gx, Gy); Dispatch(cl, 1, Push(g, dtQ, false), Gx, Gy); }
    public void Storm(long cl, Globales g, uint rainU) => Dispatch(cl, 3, Push(g, 0, false, rainU), Gx, Gy);
    public void Pour(long cl, Globales g, uint k, uint steps) => Dispatch(cl, 4, Push(g, 0, false, 0, k, steps), Gx, Gy);
    public void Rain(long cl, Globales g, uint u) => Dispatch(cl, 5, Push(g, 0, false, u), Gx, Gy);
    public void Photo(long cl, Globales g)
    {
        uint pairs = (uint)((W * H + 1) / 2);
        uint gx = Gx, gy = (pairs + gx * 16 * 16 - 1) / (gx * 16 * 16);
        Dispatch(cl, 6, Push(g, 0, false), gx, gy);
        Dispatch(cl, 2, Push(g, 0, false), Gx, Gy);
    }
    /// <summary>Clears the day's percolation (outside a compute list).</summary>
    public void ClearPday() => _rd.BufferClear(_buf[17], 0, (uint)(W * H * 4));

    // ---- local device helpers
    public double RunLocal(Action<long> rec)
    {
        if (!_local) throw new InvalidOperationException("local only");
        var sw = Stopwatch.StartNew();
        long cl = _rd.ComputeListBegin(); rec(cl); _rd.ComputeListEnd();
        _rd.Submit(); _rd.Sync();
        return sw.Elapsed.TotalMilliseconds;
    }

    public void RequestPhotoAsync(Action<byte[], byte[]> done)
    {
        byte[]? photo = null;
        _rd.BufferGetDataAsync(_buf[24], Callable.From((byte[] d) => { photo = d; }));
        _rd.BufferGetDataAsync(_buf[19], Callable.From((byte[] d) => done(photo ?? Array.Empty<byte>(), d)));
    }

    public uint[] ReadU(int b) { var d = _rd.BufferGetData(_buf[b]); var v = new uint[d.Length / 4]; Buffer.BlockCopy(d, 0, v, 0, d.Length); return v; }
    public int[] ReadI(int b) { var d = _rd.BufferGetData(_buf[b]); var v = new int[d.Length / 4]; Buffer.BlockCopy(d, 0, v, 0, d.Length); return v; }

    /// <summary>Copies the GPU state back into c (Ws, Lam, Pday, RestoLib, RestoInf, Pend).</summary>
    public void CopyTo(Celdas c)
    {
        Array.Copy(ReadU(10), c.Ws, c.N); Array.Copy(ReadI(12), c.Lam, c.N); Array.Copy(ReadU(17), c.Pday, c.N);
        Array.Copy(ReadU(11), c.RestoLib, c.N); Array.Copy(ReadU(21), c.RestoInf, c.N); Array.Copy(ReadU(22), c.Pend, c.N);
    }
    public uint[] ChunkSums() => ReadU(19);

    public static string HashB(Celdas c) => Hash.Combine(Hash.Combine(Hash.Of(c.Ws), Hash.Of(c.Lam), Hash.Of(c.Pday)), Hash.Combine(Hash.Of(c.RestoLib), Hash.Of(c.RestoInf), Hash.Of(c.Pend)));

    public void Dispose()
    {
        foreach (var r in _buf) if (r.IsValid) _rd.FreeRid(r);
        for (int k = 0; k < Kernels; k++) { _rd.FreeRid(_pipe[k]); _rd.FreeRid(_sh[k]); }
        if (_local) _rd.Free();
    }
}

public static class HumedadBench
{
    private static Globales G(uint flags) { var g = Sustratos.Globales(1); g.Exp = (flags & 1) != 0; g.InfTasa = (flags & 2) != 0; return g; }

    public static void Run(Action<string> log)
    {
        int size = (int)Main.ArgD("size", 2000);
        uint seed = (uint)Main.ArgD("seed", 7);
        int reps = (int)Main.ArgD("reps", 3);
        uint storm = (uint)(Main.ArgD("storm-mm", 10) * Sustratos.Mm);

        // N3: equivalence after a storm pass of 10 mm, its pour, and one game day of N substeps (E-exp + D4)
        var g3 = G(3);
        foreach (var (dias, N) in new[] { (90, 5), (15, 25), (10, 37) })
        {
            long kn = 1461, kd = 16L * dias; uint dtQ = (uint)Nucleo.DtQ(kn, kd, N);
            var cpu = Campo.Crear(size, size, seed, 0);
            var ini = Campo.Crear(size, size, seed, 0);
            using var gb = new HumedadGpu(null, ini);
            if (N == 5) log($"device={gb.Device} size={size} cells={size * size}");
            long t0 = cpu.Total() + ((long)storm * cpu.N << 16);
            cpu.Acumular();
            Nucleo.Tormenta(cpu, g3, storm);
            for (int i = 0; i < cpu.N; i++) Nucleo.Verter(cpu, i, 0, 1);
            Nucleo.Dia(cpu, g3, kn, kd, N, 16);
            gb.RunLocal(cl => { gb.Storm(cl, g3, storm); gb.Pour(cl, g3, 0, 1); });
            gb.ClearPday();
            gb.RunLocal(cl => { for (int s = 0; s < N; s++) gb.Substep(cl, g3, dtQ, s == 0); gb.Photo(cl, g3); });
            gb.CopyTo(ini);
            string hc = HumedadGpu.HashB(cpu), hg = HumedadGpu.HashB(ini);
            var sc = Campo.SumasPorTrozo(cpu); var pch = gb.ChunkSums();
            bool chunksEq = sc.Select((v, j) => v == pch[j]).All(b => b);
            int diff = 0; for (int j = 0; j < cpu.N; j++) if (cpu.Ws[j] != ini.Ws[j] || cpu.Lam[j] != ini.Lam[j]) diff++;
            long sal = 0; for (int i = 0; i < cpu.N; i++) sal += cpu.AccE![i] + cpu.AccT![i] + cpu.AccP![i] + (cpu.AccLib![i] << 16);
            log($"N3 EQUIV dias={dias} N={N} flags=exp+d4 cpu={hc} gpu={hg} {(hc == hg ? "IDENTICAL" : "DIFFERENT")} cells_diff={diff} chunk_sums_equal={chunksEq} twin_balance_f={t0 - sal - cpu.Total()}");
        }

        // N4: cost of a game day of N = 25 substeps (15 days per season), flags 0 (SP-7 kernel) and 3 (E-exp + D4)
        foreach (uint flags in new uint[] { 0, 1, 3 })
        {
            var g = G(flags);
            var c0 = Campo.Crear(size, size, seed, 10);
            using var gb = new HumedadGpu(null, c0);
            uint dtQ = (uint)Nucleo.DtQ(1461, 16L * 15, 25);
            gb.RunLocal(cl => { for (int s = 0; s < 25; s++) gb.Substep(cl, g, dtQ, s == 0); });
            var ms = new List<double>();
            for (int r = 0; r < reps; r++) ms.Add(gb.RunLocal(cl => { for (int s = 0; s < 25; s++) gb.Substep(cl, g, dtQ, s == 0); }));
            log($"N4 COST flags={flags} ({(flags == 0 ? "SP-7 explicit" : flags == 1 ? "E-exp" : "E-exp + D4")}) N=25 day_ms_median={Banco.Mediana(ms):0.00} max={ms.Max():0.00} ms_per_substep={Banco.Mediana(ms) / 25:0.000} max_per_substep={ms.Max() / 25:0.000}");
        }

        // T3: storm pass, pour of the pending rain, G-like uniform rain and the photo (+ chunk sums), 20 dispatches per list
        {
            var g = G(3);
            var c0 = Campo.Crear(size, size, seed, 0);
            using var gb = new HumedadGpu(null, c0);
            var kinds = new (string name, Action<long> rec)[]
            {
                ("storm_pass", cl => { for (int r = 0; r < 20; r++) gb.Storm(cl, g, 0); }),
                ("pour_pending", cl => { for (int r = 0; r < 20; r++) gb.Pour(cl, g, (uint)r, 60); }),
                ("rain_uniform_G_like", cl => { for (int r = 0; r < 20; r++) gb.Rain(cl, g, 0); }),
                ("photo_H_uint16+chunk_sums", cl => { for (int r = 0; r < 20; r++) gb.Photo(cl, g); }),
                ("substep_e-exp_d4", cl => { uint dtQ = (uint)Nucleo.DtQ(1461, 240, 25); for (int r = 0; r < 20; r++) gb.Substep(cl, g, dtQ, false); }),
            };
            foreach (var (name, rec) in kinds)
            {
                gb.RunLocal(rec);
                var ms = new List<double>();
                for (int r = 0; r < reps; r++) ms.Add(gb.RunLocal(rec) / 20);
                log($"T3 COST {name} ms_per_dispatch_median={Banco.Mediana(ms):0.000} max={ms.Max():0.000}");
            }
            gb.RunLocal(cl => gb.Photo(cl, g));
            var sw = Stopwatch.StartNew(); var d = gb.ReadU(24); double rd = sw.Elapsed.TotalMilliseconds;
            log($"N4 READ photo bytes={d.Length * 4} blocking_ms={rd:0.000}");
        }
    }
}
