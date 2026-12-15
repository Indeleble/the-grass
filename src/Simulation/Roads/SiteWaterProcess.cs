using System;
using TheGrass.Simulation.Loop;

namespace TheGrass.Simulation.Roads;

/// <summary>
/// `roads.site_water` (ADR-0010 P8, ADR-0014 D3): every `cadence` steps it reads the water of the sites and moves
/// those that cross a band; a site is blocked above `max_wadeable_depth_m` and reopens at that depth less the
/// hysteresis or below. The cost is that of the sites that are blocked or deep, never the whole map.
/// </summary>
/// <param name="hysteresisMm">`water_hysteresis_m`.</param>
/// <param name="cadenceSteps">`cadencia_lamina_caminos_pasos`, owned by hydrology.</param>
public sealed class SiteWaterProcess(
    SiteWaterState state, IWaterDepthPort water, RoadWadingRule rule, int hysteresisMm, int cadenceSteps)
    : IStepProcess
{
    public ProcessDescriptor Descriptor { get; } = new(
        "roads.site_water", StepPhase.PerStep, Cadence.EveryStep, ["water.publish"], ["roads.route_grid"]);

    public void Run(in StepContext context)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(cadenceSteps);
        state.BeginStep();
        if (context.Step % cadenceSteps != 0)
        {
            return;
        }

        foreach (var cell in state.Impassable())
        {
            if (water.DepthMm(cell) <= rule.MaxWadeableDepthMm - hysteresisMm)
            {
                state.Reopen(cell);
            }
        }

        foreach (var deep in water.CellsDeeperThan(rule.MaxWadeableDepthMm))
        {
            state.Block(deep.Cell);
        }
    }
}
