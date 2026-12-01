// SPIKE — NO PARA PRODUCCIÓN
// Pregunta: SP-7, ¿humedad y acuífero en la GPU junto al agua? (M3 coste, M4 lectura de vuelta, M5 equivalencia). Fecha: 2026-12-01
// Local RenderingDevice (isolated, without the game's render), like spike-agua-gpu-multirresolucion. Wall time of
// Submit + Sync for a whole game day (upper bound of the GPU time: includes submit and wait).
using System.Diagnostics;
using Base;
using Godot;

namespace SpikeGodot;

public sealed class HumedadBench : IDisposable
{
    private readonly RenderingDevice _rd;
    private readonly Rid[] _sh = new Rid[3], _pipe = new Rid[3], _set = new Rid[3];
    private readonly Rid[] _buf = new Rid[20];
    private readonly int _w, _h;
    public string Device => _rd.GetDeviceName();

    public HumedadBench(Celdas c)
    {
        _w = c.W; _h = c.H;
        _rd = RenderingServer.CreateLocalRenderingDevice() ?? throw new InvalidOperationException("no local RenderingDevice (headless?)");
        string src = File.ReadAllText(ProjectSettings.GlobalizePath("res://humedad.glsl"));
        for (int k = 0; k < 3; k++)
        {
            var s = new RDShaderSource { Language = RenderingDevice.ShaderLanguage.Glsl, SourceCompute = $"#version 450\n#define KERNEL {k}\n" + src };
            var spirv = _rd.ShaderCompileSpirVFromSource(s);
            if (!string.IsNullOrEmpty(spirv.CompileErrorCompute)) throw new InvalidOperationException(spirv.CompileErrorCompute);
            _sh[k] = _rd.ShaderCreateFromSpirV(spirv);
            _pipe[k] = _rd.ComputePipelineCreate(_sh[k]);
        }
        uint[][] u = { c.Wmax, c.Wc, c.Wsec, c.Kinf, c.Kperc, c.Klat, c.Cob, c.CobOr, c.Tpl, c.Fcam, c.Ws, c.RestoLib };
        for (int b = 0; b < u.Length; b++) _buf[b] = Buf(Bytes(u[b]));
        _buf[12] = Buf(Bytes(c.Lam));
        for (int b = 13; b <= 18; b++) _buf[b] = Buf(new byte[c.N * 4]);
        _buf[19] = Buf(new byte[Chunks * 4]);
        for (int k = 0; k < 3; k++)
        {
            var arr = new Godot.Collections.Array<RDUniform>();
            for (int b = 0; b < 20; b++) { var ru = new RDUniform { UniformType = RenderingDevice.UniformType.StorageBuffer, Binding = b }; ru.AddId(_buf[b]); arr.Add(ru); }
            _set[k] = _rd.UniformSetCreate(arr, _sh[k], 0);
        }
    }

    private int Chunks => ((_w + 15) / 16) * ((_h + 15) / 16);
    private Rid Buf(byte[] d) => _rd.StorageBufferCreate((uint)d.Length, d);
    private static byte[] Bytes(Array a) { var b = new byte[Buffer.ByteLength(a)]; Buffer.BlockCopy(a, 0, b, 0, b.Length); return b; }

    private static byte[] Push(int w, int h, uint dtQ, bool primero, Globales g)
    {
        var p = new uint[] { (uint)w, (uint)h, dtQ, primero ? 1u : 0u, (uint)g.Et0, (uint)g.SombraQ, (uint)g.FtrQ, (uint)g.MejoraQ };
        return Bytes(p);
    }

    /// <summary>Records and runs one game day: N x (vertical, lateral) + per-chunk sum. Returns wall ms of Submit + Sync.</summary>
    public double Dia(Globales g, long kn, long kd, int substeps)
    {
        uint dtQ = (uint)Nucleo.DtQ(kn, kd, substeps);
        uint gx = (uint)((_w + 15) / 16), gy = (uint)((_h + 15) / 16);
        _rd.BufferClear(_buf[17], 0, (uint)(_w * _h * 4));
        var sw = Stopwatch.StartNew();
        long cl = _rd.ComputeListBegin();
        for (int s = 0; s < substeps; s++)
        {
            Despacho(cl, 0, Push(_w, _h, dtQ, s == 0, g), gx, gy);
            Despacho(cl, 1, Push(_w, _h, dtQ, false, g), gx, gy);
        }
        Despacho(cl, 2, Push(_w, _h, dtQ, false, g), gx, gy);
        _rd.ComputeListEnd();
        _rd.Submit(); _rd.Sync();
        return sw.Elapsed.TotalMilliseconds;
    }

    private void Despacho(long cl, int k, byte[] push, uint gx, uint gy)
    {
        _rd.ComputeListBindComputePipeline(cl, _pipe[k]);
        _rd.ComputeListBindUniformSet(cl, _set[k], 0);
        _rd.ComputeListSetPushConstant(cl, push, (uint)push.Length);
        _rd.ComputeListDispatch(cl, gx, gy, 1);
        _rd.ComputeListAddBarrier(cl);
    }

    public uint[] LeerU(int b, out double ms) { var sw = Stopwatch.StartNew(); var d = _rd.BufferGetData(_buf[b]); ms = sw.Elapsed.TotalMilliseconds; var v = new uint[d.Length / 4]; Buffer.BlockCopy(d, 0, v, 0, d.Length); return v; }
    public int[] LeerI(int b) { var d = _rd.BufferGetData(_buf[b]); var v = new int[d.Length / 4]; Buffer.BlockCopy(d, 0, v, 0, d.Length); return v; }

    /// <summary>M4: blocking readback of size bytes from buffer b (H as uint16 = half of a 32-bit layer).</summary>
    public double Lectura(int b, uint bytes) { var sw = Stopwatch.StartNew(); _rd.BufferGetData(_buf[b], 0, bytes); return sw.Elapsed.TotalMilliseconds; }

    /// <summary>M4 (option B): upload of per-cell CellDeltas.</summary>
    public double Subida(byte[] data)
    {
        var tmp = _rd.StorageBufferCreate((uint)data.Length);
        var sw = Stopwatch.StartNew();
        _rd.BufferUpdate(tmp, 0, (uint)data.Length, data);
        _rd.Submit(); _rd.Sync();
        double ms = sw.Elapsed.TotalMilliseconds;
        _rd.FreeRid(tmp);
        return ms;
    }

    public void Dispose()
    {
        foreach (var r in _buf) if (r.IsValid) _rd.FreeRid(r);
        for (int k = 0; k < 3; k++) { _rd.FreeRid(_pipe[k]); _rd.FreeRid(_sh[k]); }
        _rd.Free();
    }

    public static void Run(Action<string> log)
    {
        int size = (int)Main.ArgD("size", 2000);
        uint seed = (uint)Main.ArgD("seed", 7);
        int dias = (int)Main.ArgD("dias", 15);
        int reps = (int)Main.ArgD("reps", 3);
        long kn = 1461, kd = 16L * dias;
        var subs = Main.Arg("subpasos", "7,25,37").Split(',').Select(int.Parse).ToArray();
        var g = Sustratos.Globales(1);

        // M5: equivalence, one storm day of 10 mm on the whole map, for each N
        foreach (int N in subs)
        {
            var cpu = Campo.Crear(size, size, seed, 10);
            var gpuIni = Campo.Crear(size, size, seed, 10);
            using var gb = new HumedadBench(gpuIni);
            if (N == subs[0]) log($"device={gb.Device} size={size} cells={size * size}");
            Nucleo.Dia(cpu, g, kn, kd, N, 16);
            gb.Dia(g, kn, kd, N);
            var ws = gb.LeerU(10, out _); var lam = gb.LeerI(12); var pd = gb.LeerU(17, out _); var pch = gb.LeerU(19, out _);
            Array.Copy(ws, gpuIni.Ws, ws.Length); Array.Copy(lam, gpuIni.Lam, lam.Length); Array.Copy(pd, gpuIni.Pday, pd.Length);
            string hc = Campo.HashEstado(cpu), hg = Campo.HashEstado(gpuIni);
            var sc = Campo.SumasPorTrozo(cpu);
            bool chunksEq = sc.Select((v, j) => v == pch[j]).All(b => b);
            int diff = 0; long maxd = 0;
            for (int j = 0; j < cpu.N; j++) { long d = Math.Abs((long)cpu.Ws[j] - ws[j]) + Math.Abs((long)cpu.Lam[j] - lam[j]); if (d != 0) { diff++; maxd = Math.Max(maxd, d); } }
            log($"EQUIV N={N} cpu={hc} gpu={hg} {(hc == hg ? "IDENTICAL" : "DIFFERENT")} cells_diff={diff} max_abs_diff={maxd} chunk_sums_equal={chunksEq}");
        }

        // M3: cost of a game day, warm-up 1 + reps
        var c0 = Campo.Crear(size, size, seed, 10);
        using (var gb = new HumedadBench(c0))
        {
            foreach (int N in subs)
            {
                gb.Dia(g, kn, kd, N);
                var ms = new List<double>();
                for (int r = 0; r < reps; r++) ms.Add(gb.Dia(g, kn, kd, N));
                log($"COST N={N} day_ms_median={Banco.Mediana(ms):0.00} max={ms.Max():0.00} min={ms.Min():0.00} ms_per_substep={Banco.Mediana(ms) / N:0.000}");
            }
            // M4: readback and upload
            uint n4 = (uint)(size * size * 4);
            foreach (var (name, b, bytes) in new[] { ("H_uint16_8MB", 14, n4 / 2), ("W_int32_16MB", 10, n4), ("chunk_sums", 19, (uint)(((size + 15) / 16) * ((size + 15) / 16) * 4)) })
            {
                gb.Lectura(b, bytes);
                var ms = new List<double>();
                for (int r = 0; r < reps; r++) ms.Add(gb.Lectura(b, bytes));
                log($"READ {name} bytes={bytes} ms_median={Banco.Mediana(ms):0.000} max={ms.Max():0.000}");
            }
            foreach (var mb in new[] { 16, 32 })
            {
                var data = new byte[mb << 20];
                gb.Subida(data);
                var ms = new List<double>();
                for (int r = 0; r < reps; r++) ms.Add(gb.Subida(data));
                log($"UPLOAD celldeltas_{mb}MB ms_median={Banco.Mediana(ms):0.000} max={ms.Max():0.000}");
            }
        }
    }
}
