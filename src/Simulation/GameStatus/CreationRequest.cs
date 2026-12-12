using System;

namespace TheGrass.Simulation.Session;

/// <summary>
/// What the player chooses to create a game (partida/inicio-y-fin, rule 1). The seed text arrives already trimmed and
/// normalised by the entry layer (ADR-0009 D7) and is kept as it is.
/// </summary>
public sealed record CreationRequest
{
    public CreationRequest(string seed, int mapSizeM) => throw new NotImplementedException();

    public string Seed { get; } = string.Empty;

    public int MapSizeM { get; }
}
