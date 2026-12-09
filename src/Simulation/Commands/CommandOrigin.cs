namespace TheGrass.Simulation.Commands;

/// <summary>Who sends a command. The values are the order between origins (ADR-0003 D4).</summary>
public enum CommandOrigin : byte
{
    Player = 0,
    System = 1,
    Mod = 2,
}

/// <summary>
/// When a command applies within its step: terrain changes go before all the rest and births after all the rest
/// (ADR-0003 D4).
/// </summary>
public enum ApplyStage : byte
{
    Terrain = 0,
    General = 1,
    Births = 2,
}

/// <summary>One emitter of its origin: the index of its text id in ordinal order. The player is index 0.</summary>
public readonly record struct EmitterId(int OrderIndex);

/// <summary>Stable id of a rejection reason, declared by the owner; the presentation holds the text.</summary>
public readonly record struct ReasonCode(int Id)
{
    /// <summary>No reason, which is also the default value.</summary>
    public static ReasonCode None => default;
}
