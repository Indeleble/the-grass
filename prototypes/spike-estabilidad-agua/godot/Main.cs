// SPIKE — NO PARA PRODUCCIÓN / Pregunta: S-7 (ADR-0020) / Fecha: 2026-12-03
// Scene root. User args after "--" are key=value: bench=canales mode=coste|equiv|fuentes out=<file>. Runs the bench and quits.
using Godot;

namespace SpikeGodot;

public partial class Main : Node3D
{
    public override void _Ready()
    {
        var args = new Dictionary<string, string>();
        foreach (var a in OS.GetCmdlineUserArgs()) { int i = a.IndexOf('='); if (i > 0) args[a[..i]] = a[(i + 1)..]; }
        string Arg(string k, string d) => args.TryGetValue(k, out var v) ? v : d;
        using var log = new Canales.Log(Arg("out", ""), s => GD.Print(s));
        log.Line($"# godot={Engine.GetVersionInfo()["string"]} driver={RenderingServer.GetCurrentRenderingDriverName()} video_adapter='{RenderingServer.GetVideoAdapterName()}' dotnet={System.Environment.Version} args={string.Join(' ', args.Select(kv => kv.Key + '=' + kv.Value))}");
        try
        {
            var c = Canales.Cfg.Load(ProjectSettings.GlobalizePath("res://../sim/canales.params.json"));
            Canales.CanalWater.Rem = Canales.Remedies.Parse(Arg("rem", "none")); Canales.Gates.BoostR = c.agua.retardo_r; // S-7f
            if (Arg("bench", "") == "canales") Bench.Run(Arg("mode", "equiv"), c, log.Line);
        }
        catch (Exception e) { log.Line("ERROR " + e); }
        GetTree().Quit();
    }
}
