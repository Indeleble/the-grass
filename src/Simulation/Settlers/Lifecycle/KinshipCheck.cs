using System;

namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>Which relatives may not pair (ciclo-de-vida, rule 13).</summary>
public static class KinshipCheck
{
    public static bool ForbidsPairing(SettlerTable settlers, in SettlerRecord first, in SettlerRecord second) =>
        throw new NotImplementedException();
}
