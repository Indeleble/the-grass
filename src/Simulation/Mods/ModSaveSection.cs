using System;

namespace TheGrass.Simulation.Mods;

/// <summary>A mod could not write its state, so the save that was asked for is cancelled (ADR-0021 D8).</summary>
public sealed class ModSaveFailedException(string modId, Exception inner)
    : InvalidOperationException($"Mod '{modId}' could not save its state: {inner?.Message}", inner)
{
    public string ModId { get; } = modId;
}
