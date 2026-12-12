using System.Collections.Generic;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Settlers.Needs;

namespace TheGrass.Simulation.Session;

public sealed record SessionPorts
{
    public INeedSources Sources { get; init; } = AbsentNeedSources.Instance;

    public IWaterSource Water { get; init; } = AbsentWaterSource.Instance;

    public IHomeCellSource HomeCells { get; init; } = AbsentHomeCellSource.Instance;

    public INeedReservations Reservations { get; init; } = AbsentNeedReservations.Instance;

    public ISettlerMovement Movement { get; init; } = AbsentSettlerMovement.Instance;

    public IHousingPlaces HousingPlaces { get; init; } = AbsentHousingPlaces.Instance;

    public IHomeCapacity HomeCapacity { get; init; } = AbsentHomeCapacity.Instance;

    public IReadOnlyList<string> AbsentSystems => throw new System.NotImplementedException();
}
