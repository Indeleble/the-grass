namespace TheGrass.Simulation.Commands;

/// <summary>
/// Marker of a command: immutable data owned by exactly one system, <typeparamref name="TOwner"/>
/// (ADR-0003 D1). The logic that validates and applies it belongs to the owner.
/// </summary>
public interface ICommand<TOwner>;
