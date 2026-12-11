namespace TheGrass.Simulation.Resources;

/// <summary>A group that keeps an amount for itself (rule 7): an order, a batch or a group of paths.</summary>
public readonly record struct CommitGroupId(long Value);
