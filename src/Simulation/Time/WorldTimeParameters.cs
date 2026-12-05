using System;
using TheGrass.Simulation.Content;

namespace TheGrass.Simulation.Time;

/// <summary>The parameters of world time that the simulation reads (partida/tiempo, parameters).</summary>
/// <param name="WorldStepSeconds">World seconds of one step; it is saved with the game (ADR-0002 D1).</param>
/// <param name="MaxStepsPerSecond">Most steps that one real second may ask for (ADR-0002 D1).</param>
/// <param name="DaysPerSeason">Days of the game in each of the four seasons.</param>
/// <param name="StartSecondOfDay">World time of day at which a game starts.</param>
public sealed record WorldTimeParameters(
    int WorldStepSeconds, int MaxStepsPerSecond, int DaysPerSeason, int StartSecondOfDay) : IContentRecord
{
    public void WriteCanonical(ContentHashWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteInteger(WorldStepSeconds);
        writer.WriteInteger(MaxStepsPerSecond);
        writer.WriteInteger(DaysPerSeason);
        writer.WriteInteger(StartSecondOfDay);
    }
}
