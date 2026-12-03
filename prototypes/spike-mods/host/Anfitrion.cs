// SPIKE — NO PARA PRODUCCIÓN / Pregunta: carga de mods con Godot 4.7.2 mono (SP-10) / Fecha: 2026-12-03
// Parts 2 and 4: phase-4 hook, commands retained per call (ADR-0003 D10), exception and budget isolation.
using System.Diagnostics;
using TheGrass.ModApi;

namespace SpikeModHost;

public sealed record Llamada(string Mod, double Microsegundos, string? Fallo);

public sealed class Anfitrion
{
    public List<(string Emisor, ModCommand Comando)> Cola { get; } = [];
    public List<string> Avisos { get; } = [];
    public long PresupuestoOperaciones { get; set; } = long.MaxValue;
    public double PresupuestoMs { get; set; } = double.PositiveInfinity;
    internal int Dia { get; private set; }
    internal Dictionary<string, long> Contadores { get; } = new() { ["poblacion"] = 12 };

    readonly List<ContextoMod> mods = [];

    public void Registrar(string id, IMod mod)
    {
        var contexto = new ContextoMod(id, this);
        mod.Initialize(contexto);
        mods.Add(contexto);
    }

    // Subscribers run in ordinal order of mod id, never load order (TR-tiempo-013).
    public List<Llamada> Fase4(int dia)
    {
        Dia = dia;
        var llamadas = new List<Llamada>();
        foreach (var c in mods.OrderBy(m => m.ModId, StringComparer.Ordinal))
        {
            c.EmpezarLlamada();
            string? fallo = null;
            var reloj = Stopwatch.StartNew();
            try
            {
                foreach (var h in c.Manejadores) h(dia);
            }
            catch (Exception e)
            {
                fallo = Informe.Breve(e);
            }
            reloj.Stop();
            // A mod may swallow the budget exception; the call is still failed.
            if (fallo is null && c.Excedido) fallo = "presupuesto_operaciones (excepción tragada por el mod)";
            if (fallo is null && reloj.Elapsed.TotalMilliseconds > PresupuestoMs) fallo = "tiempo_excedido";
            if (fallo is null) Cola.AddRange(c.Retenidos.Select(x => ("mod:" + c.ModId, x)));
            else Avisos.Add($"fallo_de_mod({c.ModId},{dia}): {fallo}");
            llamadas.Add(new Llamada(c.ModId, reloj.Elapsed.TotalMicroseconds, fallo));
        }
        return llamadas;
    }

    sealed class ContextoMod(string id, Anfitrion anfitrion) : IModContext, IWorldReader, ICommandSink
    {
        public string ModId => id;
        public IWorldReader World => this;
        public ICommandSink Commands => this;
        public int Day => anfitrion.Dia;
        public List<Action<int>> Manejadores { get; } = [];
        public List<ModCommand> Retenidos { get; } = [];
        public bool Excedido { get; private set; }
        long operaciones;

        public void OnPhase4(Action<int> handler) => Manejadores.Add(handler);

        public void EmpezarLlamada()
        {
            Retenidos.Clear();
            operaciones = 0;
            Excedido = false;
        }

        public long ReadCounter(string counterId)
        {
            Contar();
            return anfitrion.Contadores.GetValueOrDefault(counterId);
        }

        public void Emit(ModCommand command)
        {
            Contar();
            Retenidos.Add(command);
        }

        void Contar()
        {
            if (++operaciones <= anfitrion.PresupuestoOperaciones && !Excedido) return;
            Excedido = true;
            throw new ModBudgetExceededException($"{id}: más de {anfitrion.PresupuestoOperaciones} operaciones en una llamada");
        }
    }
}
