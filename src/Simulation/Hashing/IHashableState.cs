namespace TheGrass.Simulation.Hashing;

/// <summary>A system with state that enters the hash (ADR-0002 D11).</summary>
public interface IHashableState
{
    /// <summary>Stable text id; systems are combined in its ordinal order.</summary>
    string SystemId { get; }

    /// <summary>Writes everything that affects the future: fixed field order, entities by id.</summary>
    void WriteState(ICanonicalWriter writer);
}
