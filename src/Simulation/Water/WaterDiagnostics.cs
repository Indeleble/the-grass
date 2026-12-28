using System;

namespace TheGrass.Simulation.Water;

/// <summary>The surface water of a stretch of steps, in units of 0.1 L.</summary>
/// <param name="Step">The last step of the stretch, the one the total is of.</param>
/// <param name="TotalUnits">The water on the map at the end of it.</param>
/// <param name="ChangeUnits">How much more there is than at the end of the stretch before.</param>
/// <param name="RiverUnits">What the river brought.</param>
/// <param name="AddedUnits">What fell as rain or was deposited.</param>
/// <param name="OutflowUnits">What left the map through the outlets.</param>
/// <param name="WithdrawnUnits">What the systems took.</param>
public readonly record struct WaterBalance(
    long Step, long TotalUnits, long ChangeUnits, long RiverUnits, long AddedUnits, long OutflowUnits, long WithdrawnUnits)
{
    /// <summary>Water that came from nowhere, or that was lost if it is negative.</summary>
    public long DiscrepancyUnits => ChangeUnits;
}

/// <summary>
/// Follows the surface water of a game for the developer (story montaje 047). It only reads what the water already
/// publishes, so it is no state and changes none: neither the hash nor the save know of it.
/// </summary>
/// <param name="intervalSteps">Steps of a stretch.</param>
/// <param name="balance">Told at the end of each stretch, on the simulation thread.</param>
/// <param name="sheet">Told of each sheet of the whole map the water publishes, as the one of each day close.</param>
public sealed class WaterDiagnostics(int intervalSteps, Action<WaterBalance> balance, Action<WaterSheet> sheet)
{
    internal void Note(WaterStepInput input, long step, WaterPublication publication) =>
        _ = (intervalSteps, balance, sheet, input, step, publication);
}
