// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿caben terreno, instancias y luz en la tabla D11 de ADR-0017? (SP-8) / Fecha: 2026-12-06
using Godot;
using RS = Godot.RenderingServer;

namespace SpikeGodot;

public static partial class FullFrame
{
    /// <summary>Lists the timestamps the RenderingDevice captures per frame and compares their span with the viewport GPU time (unit check).</summary>
    public static async Task Probe(Rig rig)
    {
        var v = Views.MakeValley(); var t = new T3dTerrain(rig.Vp, v, rig.Cam);
        Views.Set(rig, v, "media");
        var rain = new RainFx(rig, 40000); rig.Ticks.Add(_ => rain.Tick());
        await rig.Frames(120);
        U.Log("probe timestamps: " + Rig.RdNames());
        U.Log($"probe viewport_gpu_ms={U.F(RS.ViewportGetMeasuredRenderTimeGpu(rig.VpRid))} rd_span_raw_times_unit={U.F(Rig.RdSpanMs())} unit_assumed={Rig.TimestampUnitMs}");
    }
}
