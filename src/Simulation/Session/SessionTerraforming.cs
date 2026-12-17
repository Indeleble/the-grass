using System;
using TheGrass.Simulation.World.Terraforming;

namespace TheGrass.Simulation.Session;

/// <summary>Terraforming of one game, as the root mounts it (story montaje-020b).</summary>
internal sealed class SessionTerraforming
{
    public WorkOrders Orders => throw new NotImplementedException();

    public Stockpiles Stockpiles => throw new NotImplementedException();

    public LiveOutcrops Outcrops => throw new NotImplementedException();

    public IRoadWorkOrders RoadWorkOrders => throw new NotImplementedException();
}
