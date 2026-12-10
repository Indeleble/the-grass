namespace TheGrass.Simulation.Loop;

/// <summary>
/// What climate does in phase 5 of the step that closes a day, once the clock has advanced (ADR-0002 D2). It is
/// the only system that changes in that phase, and it has no per step process (partida/tiempo, rule 12).
/// </summary>
public interface IClockAndClimatePhase
{
    /// <summary>Moves on to the new day; <see cref="StepContext.Date"/> is already its 00:00.</summary>
    void StartNewDay(in StepContext context);
}
