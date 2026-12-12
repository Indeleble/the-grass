using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Settlers.Needs;

namespace TheGrass.Simulation.Session;

/// <summary>
/// The ports of the game whose systems have no code yet: neutral by default, replaced one by one (ADR-0029 D7).
/// </summary>
public sealed record SessionPorts
{
    public INeedSources Sources { get; init; } = AbsentNeedSources.Instance;

    public IWaterSource Water { get; init; } = AbsentWaterSource.Instance;

    public IHomeCellSource HomeCells { get; init; } = AbsentHomeCellSource.Instance;

    public INeedReservations Reservations { get; init; } = AbsentNeedReservations.Instance;

    public ISettlerMovement Movement { get; init; } = AbsentSettlerMovement.Instance;

    public IHousingPlaces HousingPlaces { get; init; } = AbsentHousingPlaces.Instance;

    public IHomeCapacity HomeCapacity { get; init; } = AbsentHomeCapacity.Instance;

    public INeedSupply Supply { get; init; } = AbsentNeedSupply.Instance;

    public IExtraDeathRisk ExtraDeathRisk { get; init; } = AbsentExtraDeathRisk.Instance;

    /// <summary>
    /// The systems a neutral stands for, in ordinal order, so that two runs can be compared knowing what world
    /// each one was. Attributes and work have no port: their neutrals are processes; settlement, campsite and
    /// founders have none either: theirs are creation steps.
    /// </summary>
    public IReadOnlyList<string> AbsentSystems =>
        new (string System, bool IsAbsent)[]
        {
            ("attributes", true),
            ("buildings",
                HomeCells is AbsentHomeCellSource
                || HousingPlaces is AbsentHousingPlaces
                || HomeCapacity is AbsentHomeCapacity),
            ("campsite", true),
            ("founders", true),
            ("health", ExtraDeathRisk is AbsentExtraDeathRisk),
            ("needs_resources_bridge", Reservations is AbsentNeedReservations || Supply is AbsentNeedSupply),
            ("settlement", true),
            ("settler_transport", Movement is AbsentSettlerMovement),
            ("storage", Sources is AbsentNeedSources),
            ("water", Water is AbsentWaterSource),
            ("work", true),
        }
        .Where(entry => entry.IsAbsent)
        .Select(entry => entry.System)
        .ToArray();
}
