// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿caben terreno, instancias y luz en la tabla D11 de ADR-0017? (SP-8) / Fecha: 2026-12-06
using Godot;
using RS = Godot.RenderingServer;

namespace SpikeGodot;

/// <summary>Scene root. User args after "--" are key=value: mode=t1|t2|...|l9 size-km=4 out=resultados/x.txt capdir=...</summary>
public partial class Main : Node3D
{
    private Rig? _rig;

    public override async void _Ready()
    {
        U.Init();
        U.Log($"# godot={Engine.GetVersionInfo()["string"]} driver={RS.GetCurrentRenderingDriverName()} adapter={RS.GetVideoAdapterName()} vendor={RS.GetVideoAdapterVendor()} api={RS.GetVideoAdapterApiVersion()} dotnet={System.Environment.Version} cpu={OS.GetProcessorName()} threads={OS.GetProcessorCount()} args={string.Join(' ', U.Args.Select(kv => kv.Key + '=' + kv.Value))}");
        _rig = new Rig(this);
        try
        {
            string mode = U.S("mode", "t1");
            await (mode switch
            {
                "t1" => TerrainModes.T1(_rig), "t2" => TerrainModes.T2(_rig), "t3" => TerrainModes.T3(_rig), "t4" => TerrainModes.T4(_rig),
                "t5" => TerrainModes.T5(_rig), "t6" => TerrainModes.T6(_rig), "t9" => TerrainModes.T9(_rig),
                "i1" => InstanceModes.I1(_rig), "i2" => InstanceModes.I2(_rig), "i3" => InstanceModes.I3(_rig), "i4" => InstanceModes.I4(_rig),
                "i5" => InstanceModes.I5(_rig), "i6" => InstanceModes.I6(_rig), "i7" => InstanceModes.I7(_rig), "i8" => InstanceModes.I8(_rig), "i9" => InstanceModes.I9(_rig),
                "l1" => LightModes.L1(_rig), "l3" => LightModes.L3(_rig), "l5" => LightModes.L5(_rig), "l6" => LightModes.L6(_rig), "l7" => LightModes.L7(_rig),
                "full" => FullFrame.Run(_rig), "probe" => FullFrame.Probe(_rig), "l9" => FullFrame.L9(_rig),
                _ => throw new ArgumentException("unknown mode " + mode),
            });
        }
        catch (Exception e) { U.Log("ERROR " + e); }
        U.Log("# done");
        U.Close();
        GetTree().Quit();
    }

    public override void _Process(double delta) => _rig?.RunTicks(delta);
}
