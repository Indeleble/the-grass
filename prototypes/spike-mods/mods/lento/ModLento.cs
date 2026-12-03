// SPIKE — NO PARA PRODUCCIÓN / Pregunta: carga de mods con Godot 4.7.2 mono (SP-10) / Fecha: 2026-12-03
using TheGrass.ModApi;

namespace ModLento;

// Slow mod: a fixed amount of work per call, part of it through the API (countable), part pure CPU (not countable).
public sealed class ModLento : IMod
{
    // Fixed work per call; the spike's point is that the same work always costs the same API operations.
    const int ApiReads = 2000;
    const int CpuSpinPerRead = 400;

    public void Initialize(IModContext context)
    {
        context.OnPhase4(day =>
        {
            long acc = 0;
            for (var i = 0; i < ApiReads; i++)
            {
                acc += context.World.ReadCounter("poblacion");
                for (var j = 0; j < CpuSpinPerRead; j++) acc = acc * 31 + j;
            }
            context.Commands.Emit(new ModCommand("lento_hecho", new Dictionary<string, long> { ["acc"] = acc & 0xFFFF }));
        });
    }
}

// Never returns and never calls the API: only a thread-level cut could stop it.
public sealed class ModBucle : IMod
{
    static volatile int sink;

    public void Initialize(IModContext context)
    {
        context.OnPhase4(_ =>
        {
            while (true) sink++;
        });
    }
}
