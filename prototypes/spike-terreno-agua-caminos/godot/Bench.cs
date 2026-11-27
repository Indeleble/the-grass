// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿pueden terreno, agua y caminos funcionar juntos? / Fecha: 2026-11-27
using System.Diagnostics;
using System.Globalization;
using Godot;
using Spike;

namespace SpikeGodot;

public partial class Bench : Node3D
{
    public static Dictionary<string, string> Args = new();
    private static StreamWriter? _out;

    public static void Log(string s)
    {
        GD.Print(s);
        _out?.WriteLine(s); _out?.Flush();
    }

    public static string Arg(string k, string d) => Args.TryGetValue(k, out var v) ? v : d;
    public static double ArgD(string k, double d) => Args.TryGetValue(k, out var v) ? double.Parse(v, CultureInfo.InvariantCulture) : d;
    public static string F(double v, string fmt = "0.###") => v.ToString(fmt, CultureInfo.InvariantCulture);

    public override async void _Ready()
    {
        foreach (var a in OS.GetCmdlineUserArgs()) { int i = a.IndexOf('='); if (i > 0) Args[a[..i]] = a[(i + 1)..]; }
        string outPath = Arg("out", "");
        if (outPath.Length > 0) _out = new StreamWriter(outPath, false);
        string mode = Arg("mode", "info");
        Log($"# SpikeGodot mode={mode} args={string.Join(' ', Args.Select(kv => kv.Key + '=' + kv.Value))}");
        Log($"# godot={Engine.GetVersionInfo()["string"]} adapter={RenderingServer.GetRenderingDevice()?.GetDeviceName()} driver={RenderingServer.GetCurrentRenderingDriverName()} dotnet={System.Environment.Version}");
        try
        {
            switch (mode)
            {
                case "gpu": GpuBench(); break;
                case "edit": await EditBench.Run(this); break;
                case "canal": await CanalBench.Run(this); break;
                default: Log("modes: gpu edit canal"); break;
            }
        }
        catch (Exception e) { Log("ERROR " + e); }
        _out?.Dispose();
        GetTree().Quit();
    }

    private static Params LoadParams() => Params.Load(Arg("config", ProjectSettings.GlobalizePath("res://") + "../config/params.json"));

    private static void GpuBench()
    {
        var p = LoadParams();
        float size = (float)ArgD("size-km", 4) * 1000f, cell = (float)ArgD("cell", 1.5);
        int steps = (int)ArgD("steps", 1500); float dt = (float)ArgD("dt", 0.4);
        float q = (float)ArgD("q", 1.825);
        var t = new Terrain(size, cell, 1, p.valle, 0);
        var cpu = new Water(t, p.agua, 0) { Sparse = false };
        Log($"gpu setup cells={(long)t.Nx * t.Ny:N0} steps={steps} dt={dt} q={q}");
        var gpu = new GpuWater(t, cpu);
        Log($"gpu adapter={gpu.Gpu} inlet_rows=[{gpu.InY0},{gpu.InY1}) outlet_rows=[{gpu.OutY0},{gpu.OutY1})");
        gpu.Run(5, cell, dt, q, p.agua); // warm-up (compiles pipelines, touches memory); then reset by re-creating below
        gpu.Dispose();
        var gpu2 = new GpuWater(t, cpu);
        double msGpu = gpu2.Run(steps, cell, dt, q, p.agua);
        var dGpu = gpu2.ReadDepth(out double msRead);
        var sw = Stopwatch.StartNew();
        for (int k = 0; k < steps; k++) cpu.Step(dt, q);
        double msCpu = sw.Elapsed.TotalMilliseconds;
        double vCpu = cpu.TotalVolume(), vGpu = 0; double a2 = (double)cell * cell;
        double maxDiff = 0, l2 = 0, l2ref = 0; long over = 0;
        for (long i = 0; i < dGpu.LongLength; i++)
        {
            vGpu += dGpu[i]; double d = Math.Abs(dGpu[i] - cpu.D[i]); if (d > maxDiff) maxDiff = d; if (d > 1e-4) over++;
            l2 += d * d; l2ref += (double)cpu.D[i] * cpu.D[i];
        }
        vGpu *= a2;
        double ledger = cpu.VolumeIn - cpu.VolumeOut();
        Log($"gpu result steps={steps} gpu_ms_total={F(msGpu, "0.0")} gpu_ms_per_substep={F(msGpu / steps, "0.0000")} cpu_dense_ms_total={F(msCpu, "0.0")} cpu_dense_ms_per_substep={F(msCpu / steps, "0.000")} speedup={F(msCpu / msGpu, "0.0")}x");
        Log($"gpu readback_full_ms={F(msRead, "0.0")} (28 MB x {(long)t.Nx * t.Ny * 4 / 1048576} MB)");
        foreach (uint kb in new uint[] { 64, 1024, 16384 }) Log($"gpu readback_partial_{kb}KB_ms={F(gpu2.ReadPartial(0, kb * 1024), "0.000")}");
        Log($"gpu compare volume_cpu={F(vCpu, "0.000")} volume_gpu={F(vGpu, "0.000")} rel_vol_diff={F(Math.Abs(vCpu - vGpu) / Math.Max(1, vCpu), "0.0e+0")} cpu_ledger={F(ledger, "0.000")} max_abs_depth_diff_m={F(maxDiff, "0.0e+0")} cells_over_0.1mm={over:N0} rel_l2={F(Math.Sqrt(l2 / Math.Max(1e-30, l2ref)), "0.0e+0")}");
        gpu2.Dispose();
    }
}
