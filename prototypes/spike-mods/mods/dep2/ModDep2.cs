// SPIKE — NO PARA PRODUCCIÓN / Pregunta: carga de mods con Godot 4.7.2 mono (SP-10) / Fecha: 2026-12-03
using TheGrass.ModApi;

namespace ModDep2;

// Reports which SharedDep it got bound to; OnlyInV2 fails if bound to the host's 1.0.0.
public sealed class ModDep2 : IMod
{
    public void Initialize(IModContext context)
    {
        context.OnPhase4(_ =>
            context.Commands.Emit(new ModCommand($"dep_v{SharedDep.Info.Version()}_{SharedDep.Info.OnlyInV2()}",
                new Dictionary<string, long>())));
    }
}
