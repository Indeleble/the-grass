// SPIKE — NO PARA PRODUCCIÓN / Pregunta: carga de mods con Godot 4.7.2 mono (SP-10) / Fecha: 2026-12-03
// Minimal public surface: a mod reads published state and emits commands as data in the phase-4 hook.
namespace TheGrass.ModApi;

public interface IMod
{
    void Initialize(IModContext context);
}

public interface IModContext
{
    string ModId { get; }
    IWorldReader World { get; }
    ICommandSink Commands { get; }
    void OnPhase4(Action<int> handler);
}

public interface IWorldReader
{
    int Day { get; }
    long ReadCounter(string id);
}

public interface ICommandSink
{
    void Emit(ModCommand command);
}

// A command is plain data: a type id and integer arguments keyed by text ids.
public sealed record ModCommand(string Type, IReadOnlyDictionary<string, long> Args);

// Thrown by the host inside API calls once a call has spent its operation budget.
public sealed class ModBudgetExceededException(string message) : Exception(message);
