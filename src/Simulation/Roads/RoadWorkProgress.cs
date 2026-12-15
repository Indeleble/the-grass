using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.World.Terraforming;

namespace TheGrass.Simulation.Roads;

/// <summary>How the roads clear the plants of a surface; vegetation owns them.</summary>
public interface IRoadPlants
{
    /// <summary>Removes the plants on the surface of the section that its earthworks do not already take, each
    /// leaving its product (roads rule 6); the double of the validation mode leaves none.</summary>
    /// <returns>How many it removed.</returns>
    int RemoveUnder(RoadSectionId section);
}

/// <summary>
/// The works of the sections in the validation mode (map of systems, cycle 7), where nobody works: a section is
/// built the moment its terraforming order is over (roads rule 6: first the order, then the surface).
/// </summary>
public sealed class RoadWorkProgress(
    RoadNetwork network, IRoadWorkOrderReader orders, IRoadPlants plants, RoadWorkRates rates)
{
    /// <summary>Takes the section as far as its order lets it.</summary>
    /// <returns>The work of the plants removed; none if the surface was not laid now.</returns>
    public Duration Advance(RoadSectionId id)
    {
        var state = network.Section(id).Condition.State;
        if (state is not (RoadSectionState.ConfirmedNotStarted or RoadSectionState.UnderConstruction))
        {
            return default;
        }

        var order = network.WorkOrderOf(id);
        var isOrderOver = true;
        if (order is { } ordered)
        {
            isOrderOver = orders.TryGetState(ordered, out var orderState) && orderState == WorkOrderState.Finished;
            if (!isOrderOver && orderState == WorkOrderState.Started && state == RoadSectionState.ConfirmedNotStarted)
            {
                network.Transition(id, RoadSectionState.UnderConstruction);
            }
        }

        return isOrderOver ? LaySurface(id) : default;
    }

    private Duration LaySurface(RoadSectionId id)
    {
        if (network.Section(id).Condition.State == RoadSectionState.ConfirmedNotStarted)
        {
            network.Transition(id, RoadSectionState.UnderConstruction);
        }

        var work = RoadWorkCost.PlantRemoval(plants.RemoveUnder(id), rates).Work;
        network.Transition(id, RoadSectionState.Built);

        return work;
    }
}
