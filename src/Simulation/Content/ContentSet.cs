using System.Collections.Generic;

namespace TheGrass.Simulation.Content;

/// <summary>Typed content of one load, built outside Simulation (ADR-0007).</summary>
public sealed record ContentSet(IReadOnlyDictionary<string, object> Tables, string Hash);
