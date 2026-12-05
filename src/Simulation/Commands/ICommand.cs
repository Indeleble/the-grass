namespace TheGrass.Simulation.Commands;

/// <summary>
/// Marker of a command: immutable data owned by exactly one system, <typeparamref name="TOwner"/>
/// (ADR-0003 D1). The logic that validates and applies it belongs to the owner.
/// </summary>
#pragma warning disable CA1040 // ADR-0003 contract: the marker names the owner in the type.
public interface ICommand<TOwner>;
#pragma warning restore CA1040
