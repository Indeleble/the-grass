// SPIKE — NO PARA PRODUCCIÓN / Pregunta: carga de mods con Godot 4.7.2 mono (SP-10) / Fecha: 2026-12-03
using TheGrass.ModApi;

namespace ModFalla;

// Emits a command and then throws: the retained command must never reach the queue.
public sealed class ModFalla : IMod
{
    public void Initialize(IModContext context)
    {
        context.OnPhase4(day =>
        {
            context.Commands.Emit(new ModCommand("colocar_edificio", new Dictionary<string, long> { ["x"] = -day }));
            throw new InvalidOperationException($"fallo provocado el día {day}");
        });
    }
}
