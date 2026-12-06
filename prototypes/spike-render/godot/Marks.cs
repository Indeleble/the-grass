// SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿caben terreno, instancias y luz en la tabla D11 de ADR-0017? (SP-8) / Fecha: 2026-12-06
using Godot;

namespace SpikeGodot;

public static partial class Marks
{
    /// <summary>Material of every world mark (ADR-0019 D7): unshaded, no fog, transparent pipeline with high priority so it draws after water and rain.</summary>
    public static StandardMaterial3D Unshaded(Color c, bool depthTest, int priority = 10) => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = c, DisableFog = true,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha, NoDepthTest = !depthTest, RenderPriority = priority,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled, DisableReceiveShadows = true,
    };
}
