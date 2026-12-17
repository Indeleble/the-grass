using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Water;

public readonly record struct SoilSubstep(int ElapsedSteps, int NaturalDaysQ16);

public sealed class SoilSubstepPlanner
{
    private readonly int _substepsPerDay;

    public SoilSubstepPlanner(WorldTimeParameters time, HydrologyMoistureParameters moisture)
    {
        _substepsPerDay = 0;
    }

    public int SubstepsPerDay => _substepsPerDay;

    public SoilSubstep? Plan(long step) => _substepsPerDay > 0 ? new SoilSubstep() : null;
}
