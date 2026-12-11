using System;

namespace TheGrass.Simulation.Tests.Entities;

/// <summary>
/// A synthetic load for the scale tests of story entidades 010: plants and colonists that are born and die. It is
/// not content of the game, and its figures are of the tests, not balance values.
/// </summary>
internal sealed class SyntheticWorld : IDisposable
{
    public SyntheticWorld(int plants, int colonists, int threads) => throw new NotImplementedException();

    public int Plants => throw new NotImplementedException();

    public int Colonists => throw new NotImplementedException();

    /// <summary>The id the next plant will take: it tells how many have been born.</summary>
    public long NextPlantId => throw new NotImplementedException();

    public long NextColonistId => throw new NotImplementedException();

    /// <summary>How long the daily process of the last closed day took.</summary>
    public TimeSpan LastCloseDuration => throw new NotImplementedException();

    public void RunDays(int days) => throw new NotImplementedException();

    public ulong Hash() => throw new NotImplementedException();

    public void Dispose()
    {
    }
}
