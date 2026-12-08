namespace TheGrass.Simulation.Commands;

/// <summary>
/// Marker of a narrow interface through which the owner of an operation writes the state of another owner, as a
/// <c>Can…</c>/<c>Apply…</c> pair: the first does not mutate and the second, called only after it, cannot fail.
/// Only command handlers are given one (ADR-0003 D6).
/// </summary>
public interface IOwnerWriteAccess;
