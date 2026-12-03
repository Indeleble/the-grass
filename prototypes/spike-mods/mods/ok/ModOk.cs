// SPIKE — NO PARA PRODUCCIÓN / Pregunta: carga de mods con Godot 4.7.2 mono (SP-10) / Fecha: 2026-12-03
using TheGrass.ModApi;

namespace ModOk;

// Well-behaved mod: one command per phase-4 call, built from what it reads.
public sealed class ModOk : IMod
{
    public void Initialize(IModContext context)
    {
        context.OnPhase4(day =>
        {
            var population = context.World.ReadCounter("poblacion");
            context.Commands.Emit(new ModCommand("colocar_edificio",
                new Dictionary<string, long> { ["x"] = day, ["y"] = population }));
        });
    }
}
